using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using static MatchRunReader.FileReader;
using System.IO;
using FluentAssertions;
using System.Linq;

namespace MatchRunTests
{
    public class OutputComparisonTests : IDisposable
    {
        static readonly string policy_implementation_path = Path.Combine("..", "..", "..", "..", "..", "..", "Policy_Implementation");
        static readonly string output_path = Path.Combine(policy_implementation_path, "Output");

        public void Dispose()
        {
            //loaded_tables.Clear();
        }

        [Theory]
        [InlineData("Heart","1115116")]
        [InlineData("Intestine","1111590")]
        [InlineData("Liver","1111923","_Reduced")]
        [InlineData("Lung","1152752")]
        public void PolicyComparisonTest(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<MatchRunEngine.MRFunction.MRCandidate> SortedCands;

            var Policy = MatchRunEngine.PolicyClass.DeseralizePolicy(policy_file);

            var DerivedFields = new List<MatchRunEngine.IDerivedFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeDerivedInput(derived_file));
            var ScreenedFields = new List<MatchRunEngine.ExpressionFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeScreenedInput(screened_file));
            var Tables = new List<MatchRunEngine.ITableDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeTableInput(tables_file));
            var RequiredFields = MatchRunReader.FileReader.GetRequiredFields(Policy, DerivedFields, ScreenedFields, Tables);
            var CandData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("candidate", cand_data));
            var DonData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("donor", don_data));
            var CandHeaders = MatchRunEngine.Table.ReturnTableColumns(CandData);
            var DonHeaders = MatchRunEngine.Table.ReturnTableColumns(DonData);
            var FieldList = MatchRunReader.FileReader.CreateFields(RequiredFields, CandHeaders, DonHeaders, DerivedFields, Tables);
            var ScreenList = MatchRunReader.FileReader.CreateScreenedFields(ScreenedFields);
            var Cands = MatchRunReader.FileReader.ParseCandidateTable(CandData, RequiredFields);
            var Dons = MatchRunReader.FileReader.ParseDonorTable(DonData, RequiredFields);
            (SortedCands, _) = MatchRunEngine.MRFunction.RunMRFunction(Policy, Cands, Dons[0], FieldList, ScreenList);
            RequiredFields.Clear();

            string temp_output_path = Path.Combine(output_path, $"{organ}_temp_output.csv");
            string file_to_compare = Path.Combine(output_path, $"{organ}Matchrun{mr_id}.csv");

            MatchRunEngine.MRFunction.WriteCandidatesToFile(SortedCands, temp_output_path);

            var new_output = File.ReadLines(temp_output_path);
            var standard_output = File.ReadLines(file_to_compare);

            new_output.Should().BeEquivalentTo(standard_output);

            File.Delete(temp_output_path);
            loaded_tables.Clear();
        }
    }
}
