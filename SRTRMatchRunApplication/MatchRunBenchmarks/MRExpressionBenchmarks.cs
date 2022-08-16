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
    public class MRExpressionBenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "..", "Josh input set 20220804");
        //"..", "..", "..", "..", "Scratch_And_Prototypes", "multiorgan");

        private readonly MRBooleanExpression SimpleBooleanExpression = new("CAN_AGE_AT_LISTING > 18");
        private readonly MRCategoricalExpression SimpleCategoricalExpression = new("CAN_ABO");
        private readonly MRNumericExpression SimpleNumericExpression = new("CAN_AGE_AT_LISTING");
        private readonly MRNumericExpression IfNumericExpression = new("if (CAN_AGE_AT_LISTING > 18, 1, 0)");
        private readonly MRBooleanExpression CompoundBooleanExpression = new("CAN_AGE_AT_LISTING <= 10 && KDPI_AT_ALLOCATION/100");
        private readonly MRNumericExpression NCalcFunctionNumericExpression = new("Round(total_pts_unrounded, 6)");
        private readonly MRBooleanExpression SimpleTierExpression = new("cand_don_distance <= 250 && zero_mismatch && CANHX_CPRA < 0.995 && CANHX_CPRA >= 0.985 && (abo_compat == 'I' || abo_compat == 'P')");
        private readonly MRBooleanExpression SimpleTierExpressionPt1 = new("cand_don_distance <= 250");
        private readonly MRBooleanExpression SimpleTierExpressionPt2 = new("zero_mismatch");
        private readonly MRBooleanExpression SimpleTierExpressionPt3 = new("CANHX_CPRA < 0.995 && CANHX_CPRA >= 0.985");
        private readonly MRBooleanExpression TableLookupExpression = new("abo_compat == 'I' || abo_compat == 'P'");
        private readonly MRNumericExpression CPRAPtsExpression = new("CANHX_CPRA_pts");

        private PolicySystem PolicySystem;
        private Donor Donor;
        private List<Candidate> Candidates;
        private Dictionary<string, IField> Fields;

        [GlobalSetup]
        public void GlobalSetup()
        {
            string policy_file = Path.Combine(input_root, "KidneyAllocationPolicy.yml");
            string derived_file = Path.Combine(input_root, "KidneyDerivedFields.yml");
            string screened_file = Path.Combine(input_root, "KidneyScreenedFields.yml");
            string tables_file = Path.Combine(input_root, "KidneyTables.yml");
            string cand_data = Path.Combine(input_root, "Candidate_Data", "cleaned_static_candidate_data.csv");
            string don_data = Path.Combine(input_root, "Donor_Data", "cleaned_donor_data.csv");
            //string tables_file = Path.Combine(input_root, "Kidney 2019-09-05_table.yml");
            //string cand_data = Path.Combine(input_root, "data_multi", "cand", "KidneyCandDataSynthetic.csv");
            //string don_data = Path.Combine(input_root, "data_multi", "don", "KidneyDonDataSynthetic.csv");

            PolicySystem = new PolicySystem(policy_file, screened_file);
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

            Donor = Dons[0];
            Fields = FieldList;
            Candidates = Cands;

            // checking that everything looks right
            Console.WriteLine($"Loaded {Candidates.Count} candidates.");
            Console.WriteLine($"Donor id is {Donor.Id}");
            Console.WriteLine($"Field count is {Fields.Count}");
        }
        
        [Benchmark]
        public void SimpleBooleanExpressionEval()
        {
            SimpleBooleanExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleCategoricalExpressionEval()
        {
            SimpleCategoricalExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleNumericExpressionEval()
        {
            SimpleNumericExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void IfNumericExpressionEval()
        {
            IfNumericExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void CompoundBooleanExpressionEval()
        {
            CompoundBooleanExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void NCalcFunctionNumericExpressionEval()
        {
            NCalcFunctionNumericExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleTierExpressionEval()
        {
            SimpleTierExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleTierExpressionPt1Eval()
        {
            SimpleTierExpressionPt1.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleTierExpressionPt2Eval()
        {
            SimpleTierExpressionPt2.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void SimpleTierExpressionPt3Eval()
        {
            SimpleTierExpressionPt3.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void TableLookupExpressionEval()
        {
            TableLookupExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }

        [Benchmark]
        public void CPRAPtsExpressionEval()
        {
            CPRAPtsExpression.Evaluate(Donor, Candidates[0], Candidates, Fields);
        }
        
        [Benchmark]
        public void FullMatchRun()
        {
            new MRFunction().RunMRFunction(PolicySystem, Candidates, Donor, Fields);
        }
    }
}
