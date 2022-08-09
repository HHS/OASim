using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using MatchRunEngine;
using System.Linq;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.TableDescriptor;
using System.Data;


namespace MatchRunBenchmarks
{
    [ShortRunJob]
    public class SegmentFilterBenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes", "multiorgan");

        private readonly MRBooleanExpression LastOfferNumberExpression = new MRBooleanExpression("MatchRunProp('OfferNumber') > MatchRunProp('LastOfferNumber')");
        private readonly MRBooleanExpression OfferedExpression = new MRBooleanExpression("not MatchRunProp('Offered')");
        private readonly MRBooleanExpression InputFieldExpression = new MRBooleanExpression("not cand_is_active");

        private Donor Donor;
        private List<Candidate> Candidates;
        private Dictionary<string, IField> Fields;

        [GlobalSetup]
        public void GlobalSetup()
        {
            string policy_file = Path.Combine(input_root, "KidneyAllocationPolicy.yml");
            string derived_file = Path.Combine(input_root, "KidneyDerivedFields.yml");
            string screened_file = Path.Combine(input_root, "KidneyScreenedFields.yml");
            string tables_file = Path.Combine(input_root, "Kidney 2019-09-05_table.yml");
            string cand_data = Path.Combine(input_root, "data_multi", "cand", "KidneyCandDataSynthetic.csv");
            string don_data = Path.Combine(input_root, "data_multi", "don", "KidneyDonDataSynthetic.csv");

            var PolicySystem = new PolicySystem(policy_file, screened_file);
            var Tables = DeseralizeTableInput(tables_file);
            var CandData = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
            var DonData = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
            var CandHeaders = DataSourceTable.GetHeaders(CandData);
            var DonHeaders = DataSourceTable.GetHeaders(DonData);
            var FieldDescriptors = CreateFieldDescriptors(derived_file, CandHeaders, DonHeaders);
            var RequiredFields = new RequiredFieldHelper().GetRequiredFields(PolicySystem, FieldDescriptors, Tables, OutputType.reqfields);
            var FieldList = CreateFields(RequiredFields, FieldDescriptors, Tables);
            var Cands = ParseCandidateTable(CandData, RequiredFields);
            var Dons = ParseDonorTable(DonData, RequiredFields);
            RequiredFields.Clear();

            Dons[0].Id = "don_id";
            Donor = Dons[0];
            Fields = FieldList;

            double Count = Cands.Count();

            for (int i = 0; i < Count; i++)
            {
                Cands[i].MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
                (Cands[i].MatchRunResults["don_id"] as PotentialRecipient).Rank = i;
                (Cands[i].MatchRunResults["don_id"] as PotentialRecipient).Offered = i < (Count / 4) * 3;
            }

            Candidates = Cands;

            // checking that everything looks right
            Console.WriteLine($"Loaded {Candidates.Count()} candidates.");
            Console.WriteLine($"Potential recipients count is {Candidates.Where(x => x.MatchRunResults["don_id"] is PotentialRecipient).Count()}");
            Console.WriteLine($"Offered count is {Candidates.Where(x => x.MatchRunResults["don_id"] is PotentialRecipient && (x.MatchRunResults["don_id"] as PotentialRecipient).Offered).Count()}");
            Console.WriteLine($"Donor id is {Donor.Id}");
            Console.WriteLine($"Field count is {Fields.Count}");
        }

        [Benchmark]
        public void LastOfferNumberEval()
        {
            LastOfferNumberExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void OfferedEval()
        {
            OfferedExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void InputFieldEval()
        {
            InputFieldExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }
    }
}
