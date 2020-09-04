using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.DataClasses;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;

namespace MatchRunBenchmarks
{
    [MemoryDiagnoser]
    public class MatchRunBenchmarks
    {
        static readonly string policy_implementation_path = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Policy_Implementation");

        [Benchmark]
        [Arguments("Heart", "1115116","")]
        [Arguments("Intestine", "1111590","")]
        [Arguments("Liver", "1111923", "_Reduced")]
        [Arguments("Lung", "1152752","")]
        [Arguments("HL", "1111617","")]
        public List<DataClasses.Candidate> MRFunctionBenchmark(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<DataClasses.Candidate> SortedCands;

            var Policy = PolicyClass.DeseralizePolicy(policy_file);

            var DerivedFields = DescriptorClass.DeseralizeDerivedInput(derived_file);
            var ScreenedFields = DescriptorClass.DeseralizeScreenedInput(screened_file);
            var Tables = DescriptorClass.DeseralizeTableInput(tables_file);
            var RequiredFields = GetRequiredFields(Policy, DerivedFields, CreateScreenedFields(ScreenedFields), Tables, OutputType.reqfields);
            var CandData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("candidate", cand_data));
            var DonData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("donor", don_data));
            var CandHeaders = Table.ReturnTableColumns(CandData);
            var DonHeaders = Table.ReturnTableColumns(DonData);
            var FieldList = CreateFields(RequiredFields, CandHeaders, DonHeaders, DerivedFields, Tables);
            var ScreenList = CreateScreenedFields(ScreenedFields);
            var Cands = ParseCandidateTable(CandData, RequiredFields);
            var Dons = ParseDonorTable(DonData, RequiredFields);
            (SortedCands, _) = new MRFunction().RunMRFunction(Policy, Cands, Dons[0], FieldList, ScreenList);
            RequiredFields.Clear();

            return SortedCands;
        }


    }
    class Program
    {
        static void Main(string[] args)
        {
            var summary = BenchmarkRunner.Run<MatchRunBenchmarks>();
        }
    }
}
