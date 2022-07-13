using MatchRunEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.RequiredFieldHelper;
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.DataSourceTable;


namespace SimulationEngine
{
    /// <summary>
    /// The system that sets up the simulation and creates iterations
    /// </summary>
    public class SimulationSystem
    {
        /// <summary>
        /// The inputs used for setting up and running the simulation
        /// </summary>
        public SimulationInputs Inputs { get; set; }
        /// <summary>
        /// The type of output requested which determines the fields that get added and written out
        /// </summary>
        public OutputType OutputType { get; set; }
        /// <summary>
        /// The token used to cancel the simulation early
        /// </summary>
        public readonly CancellationToken _cancellationToken;
        /// <summary>
        /// The starting random seed, if input is not provided it is generated from the tick count
        /// </summary>
        public int RandomSeed { get; set; }
        /// <summary>
        /// The date to parse the events by 
        /// </summary>
        public DateTime? CutoffDate { get; set; }
        /// <summary>
        /// The list of field descriptors created from the input
        /// </summary>
        public List<IFieldDescriptor> FieldDescriptors { get; set; }
        /// <summary>
        /// List of derived field descriptors created from the input
        /// </summary>
        public List<IFieldDescriptor> DerivedFieldDescriptors { get; set; }
        /// <summary>
        /// The list of lookup table descriptors created from the input
        /// </summary>
        public List<ITableDescriptor> LookUpTableDescriptors { get; set; }
        /// <summary>
        /// The dictionary of RequiredFields created from parsing the input
        /// </summary>
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        /// <summary>
        /// The dictionary of Policy Systems used to validate the policy and create required fields
        /// </summary>
        public Dictionary<string, PolicySystem> PolicySystems { get; set; }
        /// <summary>
        /// The dictionary of placement models to use to place the allocated organs
        /// </summary>
        public Dictionary<string, IPlacementModel> PlacementModels { get; set; }
        /// <summary>
        /// The list of iterations created from the IterationInputs in SimulationInputs
        /// </summary>
        public List<AllocationSystem> Iterations { get; set; } = new List<AllocationSystem>();
        /// <summary>
        /// The deserialized metapolicy 
        /// </summary>
        public MetapolicyDescriptor MetaPolicy { get; set; }

        /// <summary>
        /// Empty constructor for the SimulationSystem
        /// </summary>
        public SimulationSystem()
        {

        }

        /// <summary>
        /// The constructor for the SimulationSystem that takes in inputs
        /// </summary>
        /// <param name="inputs">The inputs to use for creating the system</param>
        /// <param name="outputType">The type of output requested</param>
        /// <param name="token">The cancellation token used to stop the run early</param>
        public SimulationSystem(SimulationInputs inputs, OutputType outputType, CancellationToken token = default)
        {
            Inputs = inputs;
            OutputType = outputType;
            RandomSeed = inputs.Random_Seed is null ? Environment.TickCount : (int)inputs.Random_Seed;
            CutoffDate = inputs.Cutoff_Date is null ? null : inputs.Cutoff_Date;
            _cancellationToken = token;

            MetaPolicy = MetapolicyDescriptor.DeserializeMetapolicy(inputs.Metapolicy_File);
            // create dictionary of policy systems
            PolicySystems = new Dictionary<string, PolicySystem>();
            foreach (var policy in MetaPolicy.Policies)
            {
                PolicySystems.Add(policy.Name, new PolicySystem(policy.Allocation, policy.Screened));
            }
            // create dictionary of placement models
            PlacementModels = new Dictionary<string, IPlacementModel>();
            foreach (var model in MetaPolicy.PlacementModels)
            {
                IPlacementModel placement_model = model.Type switch
                {
                    Model_Type.fixed_offer => new FixedOfferModel(model.Location),
                    Model_Type.offer_acceptance => new OfferAcceptanceModel(model.Location),
                    Model_Type.offer_only => new OfferOnlyModel(model.Location),
                    _ => throw new NotImplementedException(),
                };
                PlacementModels.Add(model.Name, placement_model);
            }
        }

        /// <summary>
        /// Validate the Policy System
        /// </summary>
        /// <returns>The validation results</returns>
        public List<(string, Validation_Results_Output)> ValidatePolicy()
        {
            var all_results = new List<(string, Validation_Results_Output)>();
            foreach (var policy in PolicySystems)
            {
                var screenedfile = MetaPolicy.Policies.Where(x => x.Name == policy.Key).First().Screened;
                policy.Value.ValidatePolicy(screenedfile);
                all_results.Add((policy.Key, policy.Value.Validation_results));
            }
            return all_results;
        }

        /// <summary>
        /// Parses the inputs to set the required fields for this system
        /// </summary>
        public void SetRequiredFields()
        {
            // combine all the derived files
            DerivedFieldDescriptors = new List<IFieldDescriptor>();
            foreach (var policy in MetaPolicy.Policies)
            {
                if (!string.IsNullOrWhiteSpace(policy.Derived))
                {
                    DerivedFieldDescriptors.AddRange(DeseralizeDerivedInput(policy.Derived));
                }
            }
            // check that theyre all unique
            var derived_repeats = DerivedFieldDescriptors.GroupBy(x => x.Name).Where(g => g.Count() > 1);
            if (derived_repeats.Any())
            {
                throw new Exception($"Error: Derived Fields must be unique. The following fields are repeated: " + Environment.NewLine + string.Join(',', derived_repeats.Select(x => x.Key)));
            }

            // combine all the lookup files
            LookUpTableDescriptors = new List<ITableDescriptor>();
            foreach (var policy in MetaPolicy.Policies)
            {
                if (!string.IsNullOrWhiteSpace(policy.Tables))
                {
                    LookUpTableDescriptors.AddRange(DeseralizeTableInput(policy.Tables));
                }
            }
            // check that theyre all unique
            var lookup_repeats = LookUpTableDescriptors.GroupBy(x => x.Name).Where(g => g.Count() > 1);
            if (lookup_repeats.Any())
            {
                throw new Exception($"Error: Lookup Tables must be unique. The following tables are repeated: " + Environment.NewLine + string.Join(',', lookup_repeats.Select(x => x.Key)));
            }

            // set required fields for each policy system and placement model
            RequiredFields = new Dictionary<string, RequiredField>();
            foreach (var system in PolicySystems)
            {               
                var helper = new RequiredFieldHelper(RequiredFields);
                RequiredFields = helper.GetRequiredFields(system.Value, DerivedFieldDescriptors, LookUpTableDescriptors, OutputType, _cancellationToken);
            }
            foreach (var model in PlacementModels.Values)
            {
                model.AddRequiredFields(RequiredFields);
            }
            // set required fields for metapolicy segments
            MetaPolicy.AddRequiredFields(RequiredFields);
        }

        /// <summary>
        /// Validates that each iteration contains all the fields the system requires
        /// </summary>
        /// <returns>The results of the validation for each iteration</returns>
        public List<(int iteration, bool valid, List<string> missingfields)> ValidateIterations()
        {
            var results = new List<(int, bool, List<string>)>();
            for (int i = 0; i < Inputs.Iterations.Count; i++)
            {
                var cand_headers = GetHeaders(Inputs.Iterations[i].Candidate_Folder);
                var don_headers = GetHeaders(Inputs.Iterations[i].Donor_Folder);
                var iter_descriptors = CreateFieldDescriptors(DerivedFieldDescriptors, cand_headers, don_headers);

                var (valid, missingfields) = ValidateFields(RequiredFields, iter_descriptors);
                results.Add((i, valid, missingfields));
            }
            return results;
        }

        /// <summary>
        /// Initializes and sets up each iteratation 
        /// </summary>
        public void SetUpSystem()
        {
            // set FieldDescriptors using the first iterations headers
            var cand_headers = GetHeaders(Inputs.Iterations[0].Candidate_Folder);
            var don_headers = GetHeaders(Inputs.Iterations[0].Donor_Folder);
            FieldDescriptors = CreateFieldDescriptors(DerivedFieldDescriptors, cand_headers, don_headers);

            for (int i = 0; i < Inputs.Iterations.Count; i++)
            {
                // create systems with expressions for each iteraton to avoid concurrency errors
                var policysystems = new Dictionary<string, PolicySystem>();
                foreach (var policy in MetaPolicy.Policies)
                {
                    policysystems.Add(policy.Name, new PolicySystem(policy.Allocation, policy.Screened));
                }
                var placementmodels = new Dictionary<string, IPlacementModel>();
                foreach (var model in MetaPolicy.PlacementModels)
                {
                    IPlacementModel placement_model = model.Type switch
                    {
                        Model_Type.fixed_offer => new FixedOfferModel(model.Location),
                        Model_Type.offer_acceptance => new OfferAcceptanceModel(model.Location),
                        Model_Type.offer_only => new OfferOnlyModel(model.Location),
                        _ => throw new NotImplementedException(),
                    };
                    placementmodels.Add(model.Name, placement_model);
                }
                var metapolicy = MetapolicyDescriptor.DeserializeMetapolicy(Inputs.Metapolicy_File);
                var fields = CreateFields(RequiredFields, FieldDescriptors, LookUpTableDescriptors);


                Iterations.Add(new AllocationSystem(i, Inputs.Iterations[i], policysystems, placementmodels, metapolicy.OrganAllocations, fields, RandomSeed, _cancellationToken));
            }
        }

        /// <summary>
        /// Writes the report of required fields and their levels to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteReqFieldReport(string outputLocation)
        {
            // set FieldDescriptors using the first iterations headers
            var cand_headers = GetHeaders(Inputs.Iterations[0].Candidate_Folder);
            var don_headers = GetHeaders(Inputs.Iterations[0].Donor_Folder);
            FieldDescriptors = CreateFieldDescriptors(DerivedFieldDescriptors, cand_headers, don_headers);

            var fieldsources = GetFieldSources(RequiredFields, FieldDescriptors);
            WriteRequiredFields(RequiredFields, fieldsources, outputLocation);
        }

        /// <summary>
        /// Writes the results of the simulation by combining all the iteration results
        /// </summary>
        /// <param name="output_file">The path of the output file</param>
        public void WriteSimulationResults(string output_file)
        {
            new FileInfo(output_file).Directory.Create();
            var allocation_results = new List<(DateTime, string, string, string, string)>();
            foreach (var iteration in Iterations)
            {
                allocation_results.AddRange(iteration.results);
            }
            var sorted_results = allocation_results.OrderBy(x => int.Parse(x.Item2)).ThenBy(x => x.Item1);
            var alloc_strings = sorted_results.Select(y => string.Join(",", y.Item2, y.Item3, y.Item4, y.Item5)).Prepend("iteration,don_id,cand_id,organ");
            File.WriteAllLines(output_file, alloc_strings);
        }
    }
}
