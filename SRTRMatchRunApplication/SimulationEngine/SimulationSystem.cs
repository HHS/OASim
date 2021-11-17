using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using System.IO;
using System.Linq;

namespace SimulationEngine
{
    public class SimulationSystem
    {
        public SimulationInputs Inputs { get; set; }

        public OutputType OutputType { get; set; }

        public readonly CancellationToken _cancellationToken;

        public int RandomSeed { get; set; }

        public DateTime? CutoffDateTime { get; set; }

        public List<IFieldDescriptor> FieldDescriptors { get; set; }
        public List<ITableDescriptor> TableDescriptors { get; set; }
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        public Dictionary<string, IField> Fields { get; set; }

        public PolicySystem PolicySystem { get; set; }
        public IPlacementModel PlacementModel { get; set; }

        public List<AllocationSystem> Iterations { get; set; } = new List<AllocationSystem>();

        public SimulationSystem()
        {

        }

        public SimulationSystem(SimulationInputs inputs, OutputType outputType, int? randomSeed, DateTime? cutoff_date, CancellationToken token = default)
        {
            Inputs = inputs;
            OutputType = outputType;
            RandomSeed = randomSeed is null ? Environment.TickCount : (int)randomSeed;
            CutoffDateTime = cutoff_date is null ? null : cutoff_date;
            _cancellationToken = token;

            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);

            IPlacementModel placement_model = Inputs.Model_Type switch
            {
                Model_Type.fixed_offer => new FixedOfferModel(Inputs.Model_File),
                Model_Type.offer_acceptance => new OfferAcceptanceModel(Inputs.Model_File),
                Model_Type.offer_only => new OfferOnlyModel(Inputs.Model_File),
                _ => throw new NotImplementedException(),
            };
            PlacementModel = placement_model;
        }

        public Validation_Results_Output ValidatePolicy()
        {
            PolicySystem.ValidatePolicy(Inputs.Screened_File);
            return PolicySystem.Validation_results;
        }

        public void SetRequiredFields()
        {
            // get headers from the first iteration - assumes all iterations share the same columns and field definitions
            var cand_headers = ReturnTableColumns(BuildTablesFromDirectory(Inputs.Iterations[0].Candidate_Folder));
            var don_headers = ReturnTableColumns(BuildTablesFromDirectory(Inputs.Iterations[0].Donor_Folder));

            FieldDescriptors = CreateFieldDescriptors(Inputs.Derived_File, cand_headers, don_headers);
            TableDescriptors = !string.IsNullOrWhiteSpace(Inputs.Tables_File) ? DeseralizeTableInput(Inputs.Tables_File) : new List<ITableDescriptor>();

            RequiredFields = new RequiredFieldHelper().GetRequiredFields(PolicySystem, FieldDescriptors, TableDescriptors, OutputType, _cancellationToken);
            PlacementModel.AddRequiredFields(RequiredFields);
        }

        public (bool valid, List<string> missingfields) ValidateFields()
        {
            return FieldHelper.ValidateFields(RequiredFields, FieldDescriptors);
        }

        public void SetUpSystem()
        {
            Fields = CreateFields(RequiredFields, FieldDescriptors, TableDescriptors);
            for (int i = 0; i < Inputs.Iterations.Count; i++)
            {
                Iterations.Add(new AllocationSystem(this, i));
            }
        }

        public void WriteSimulationResults(string output_file)
        {
            new FileInfo(output_file).Directory.Create();
            var allocation_results = new List<(DateTime, string, string, string)>();
            foreach (var iteration in Iterations)
            {
                allocation_results.AddRange(iteration.results);
            }
            var sorted_results = allocation_results.OrderBy(x => int.Parse(x.Item2)).ThenBy(x => x.Item1);
            var alloc_strings = sorted_results.Select(y => string.Join(",", y.Item2, y.Item3, y.Item4)).Prepend("iteration,don_id,cand_id");
            File.WriteAllLines(output_file, alloc_strings);
        }
    }
}
