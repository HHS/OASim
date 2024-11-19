using MatchRunEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.RequiredFieldHelper;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.DataFile;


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
        /// The dictionary of Required Fields used for creating data 
        /// </summary>
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        /// <summary>
        /// The list of iterations created from the IterationInputs in SimulationInputs
        /// </summary>
        public List<AllocationSystem> Iterations { get; set; } = new List<AllocationSystem>();
        /// <summary>
        /// The Metapolicy used in the simulation
        /// </summary>
        public Metapolicy Metapolicy { get; set; }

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
        /// <param name="token">The cancellation token used to stop the run early</param>
        public SimulationSystem(SimulationInputs inputs, CancellationToken token = default)
        {
            Inputs = inputs;
            RandomSeed = inputs.Random_Seed is null ? Environment.TickCount : (int)inputs.Random_Seed;
            CutoffDate = inputs.Cutoff_Date is null ? null : inputs.Cutoff_Date;
            _cancellationToken = token;

            Metapolicy = new Metapolicy(inputs.Metapolicy_File);
        }

        /// <summary>
        /// Validate the Policy System
        /// </summary>
        /// <returns>The validation results</returns>
        public List<(string, Validation_Results_Output)> ValidatePolicy()
        {
            var all_results = new List<(string, Validation_Results_Output)>();
            var deserialized_descriptor = MetapolicyDescriptor.DeserializeMetapolicy(Inputs.Metapolicy_File);
            foreach (var policy in Metapolicy.PolicySystems)
            {
                var screenedfile = deserialized_descriptor.Policies.Where(x => x.Name == policy.Key).First().Screened;
                policy.Value.ValidatePolicy(screenedfile);
                all_results.Add((policy.Key, policy.Value.Validation_results));
            }
            return all_results;
        }

        /// <summary>
        /// Sets the required fields by parsing the metapolicy
        /// </summary>
        public void SetRequiredFields()
        {
            RequiredFields = Metapolicy.GetRequiredFields(_cancellationToken);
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
                var iter_descriptors = CreateFieldDescriptors(Metapolicy.DerivedFieldDescriptors, cand_headers, don_headers);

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
            FieldDescriptors = CreateFieldDescriptors(Metapolicy.DerivedFieldDescriptors, cand_headers, don_headers);

            for (int i = 0; i < Inputs.Iterations.Count; i++)
            {
                var iter_metapolicy = new Metapolicy(Inputs.Metapolicy_File);
                var fields = CreateFields(RequiredFields, FieldDescriptors, iter_metapolicy.LookUpTableDescriptors);

                Iterations.Add(new AllocationSystem(i, Inputs.Iterations[i], iter_metapolicy, fields, RandomSeed, _cancellationToken));
            }
        }

        /// <summary>
        /// Writes the report of required fields and their levels to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteReqFieldReport(string outputLocation)
        {
            SetRequiredFields();
            // set FieldDescriptors using the first iterations headers
            var cand_headers = GetHeaders(Inputs.Iterations[0].Candidate_Folder);
            var don_headers = GetHeaders(Inputs.Iterations[0].Donor_Folder);
            FieldDescriptors = CreateFieldDescriptors(Metapolicy.DerivedFieldDescriptors, cand_headers, don_headers);

            var fieldsources = GetFieldSources(RequiredFields, FieldDescriptors);
            WriteRequiredFields(RequiredFields, fieldsources, outputLocation);
        }

        /// <summary>
        /// Writes the results of the simulation by combining all the iteration results
        /// </summary>
        /// <param name="output_file">The path of the output file</param>
        /// <param name="write_offers">If true, write out all offers in a separate file</param>
        /// <returns>the full output file path which can be in appdata if there is an error writing to output_file and offers path if write_offers is true</returns>
        public (string output_path, string offers_path, string preplacement_path) WriteSimulationResults(string output_file, bool write_offers)
        {
            var headers = $"iteration,{donid},{candid},rank,organ,model_name";
            var allocation_results = new List<Placement>();
            foreach (var iteration in Iterations)
            {
                allocation_results.AddRange(iteration.Placements);
            }
            var sorted_results = allocation_results.OrderBy(x => x.iteration).ThenBy(x => x.date);
            var alloc_strings = sorted_results.Select(y => string.Join(",", y.iteration, y.don_id, y.cand_id, y.rank, y.organ, y.model_name)).Prepend(headers);

            if (!write_offers)
            {
                try
                {
                    new FileInfo(output_file).Directory.Create();
                    File.WriteAllLines(output_file, alloc_strings);
                    return (Path.GetFullPath(output_file), "", "");
                }
                catch
                {
                    var newpath = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "SRTR", "OASim", "simulation-" + DateTime.Now.ToString("MM-dd-hh-mm-ss") + ".csv")).FullName;

                    new FileInfo(newpath).Directory.Create();
                    File.WriteAllLines(newpath, alloc_strings);
                    return (Path.GetFullPath(newpath), "", "");
                }
            }
            else
            {
                // create offer file
                var offer_headers = $"iteration,{donid},{candid},rank,segment,accepted,probability";
                var iteration_offers = new List<Offer>();
                foreach (var iteration in Iterations)
                {
                    iteration_offers.AddRange(iteration.Offers);
                }
                var offer_results = iteration_offers.OrderBy(x => x.iteration).ThenBy(x => x.date);
                var offer_strings = offer_results.Select(y => string.Join(",", y.iteration, y.don_id, y.cand_id, y.rank, y.segment, y.accepted, y.probability)).Prepend(offer_headers);

                var offer_name = Path.GetFileNameWithoutExtension(output_file) + "_output_offers" + Path.GetExtension(output_file);
                var offer_filename = Path.Combine(Path.GetDirectoryName(output_file), offer_name);

                // create preplacement file
                var preplacement_headers = $"iteration,{donid},{candid},model_name,outcome,probability";
                var iteration_preplacement = new List<Preplacement>();
                foreach (var iteration in Iterations)
                {
                    iteration_preplacement.AddRange(iteration.Preplacements);
                }
                var preplacement_results = iteration_preplacement.OrderBy(x => x.iteration).ThenBy(x => x.date);
                var preplacement_strings = preplacement_results.Select(y => string.Join(",", y.iteration, y.don_id, y.cand_id, y.model_name, y.outcome, y.probability)).Prepend(preplacement_headers);

                var preplacement_name = Path.GetFileNameWithoutExtension(output_file) + "_preplacements" + Path.GetExtension(output_file);
                var preplacement_filename = Path.Combine(Path.GetDirectoryName(output_file), preplacement_name);

                try
                {
                    new FileInfo(output_file).Directory.Create();
                    File.WriteAllLines(output_file, alloc_strings);
                    File.WriteAllLines(offer_filename, offer_strings);
                    File.WriteAllLines(preplacement_filename, preplacement_strings);
                    return (Path.GetFullPath(output_file), Path.GetFullPath(offer_filename), Path.GetFullPath(preplacement_filename));
                }
                catch
                {
                    var newpath = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "SRTR", "OASim", "simulation-" + DateTime.Now.ToString("MM-dd-hh-mm-ss") + ".csv")).FullName;

                    var newofferspath = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "SRTR", "OASim", "simulation_output_offers-" + DateTime.Now.ToString("MM-dd-hh-mm-ss") + ".csv")).FullName;

                    var newpreplacementpath = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "SRTR", "OASim", "simulation_preplacement-" + DateTime.Now.ToString("MM-dd-hh-mm-ss") + ".csv")).FullName;

                    new FileInfo(newpath).Directory.Create();
                    File.WriteAllLines(newpath, alloc_strings);
                    File.WriteAllLines(newofferspath, offer_strings);
                    File.WriteAllLines(newpreplacementpath, preplacement_strings);
                    return (Path.GetFullPath(newpath), Path.GetFullPath(newofferspath), Path.GetFullPath(newpreplacementpath));
                }
            }
        }
    }
}
