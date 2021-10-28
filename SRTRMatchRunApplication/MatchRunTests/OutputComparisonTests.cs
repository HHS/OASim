using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.RequiredFieldHelper;
using System.IO;
using FluentAssertions;
using MatchRunEngine;
using System.Linq;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;

[assembly: CollectionBehavior(CollectionBehavior.CollectionPerAssembly)]

namespace MatchRunTests
{
    public class OutputComparisonTests : IDisposable
    {
        static readonly string policy_implementation_path = Path.Combine("..", "..", "..", "..", "..", "..", "Policy_Implementation");
        static readonly string output_path = Path.Combine(policy_implementation_path, "Output");

        public void Dispose()
        {
            loaded_tables.Clear();
        }

        [Theory]
        [InlineData("Heart","1115116")]
        [InlineData("Intestine","1111590")]
        [InlineData("Liver","1111923","_Reduced")]
        [InlineData("Lung","1152752")]
        [InlineData("HL","1111617")]
        public void PolicyComparisonTest(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<Candidate> SortedCands;

            var Policy = MatchRunEngine.Policy.DeseralizePolicy(policy_file);

            var DerivedFields = FieldHelper.DeseralizeDerivedInput(derived_file);
            var ScreenedFields = FieldHelper.DeseralizeScreenedInput(screened_file);
            var Tables = TableHelper.DeseralizeTableInput(tables_file);
            var RequiredFields = new RequiredFieldHelper().GetRequiredFields(Policy, DerivedFields, CreateScreenedFields(ScreenedFields), Tables, OutputType.reqfields);
            var CandData = TableHelper.BuildTableFromDescriptor(TableHelper.ReturnTableDescriptor("candidate", cand_data));
            var DonData = TableHelper.BuildTableFromDescriptor(TableHelper.ReturnTableDescriptor("donor", don_data));
            var CandHeaders = TableHelper.ReturnTableColumns(CandData);
            var DonHeaders = TableHelper.ReturnTableColumns(DonData);
            var FieldList = CreateFields(RequiredFields, CandHeaders, DonHeaders, DerivedFields, Tables);
            var ScreenList = CreateScreenedFields(ScreenedFields);
            var Cands = ParseCandidateTable(CandData, RequiredFields);
            var Dons = ParseDonorTable(DonData, RequiredFields);
            SortedCands = new MRFunction().RunMRFunction(Policy, Cands, Dons[0], FieldList, ScreenList);
            RequiredFields.Clear();

            string temp_output_path = Path.Combine(output_path, $"{organ}_temp_output.csv");
            string file_to_compare = Path.Combine(output_path, $"{organ}Matchrun{mr_id}.csv");

            new MRFunction().WriteCandidatesToFile(SortedCands, Dons[0], FieldList, OutputType.standard, temp_output_path);

            var new_output = File.ReadLines(temp_output_path);
            var standard_output = File.ReadLines(file_to_compare);

            var new_ids = ReadSingleColumn(temp_output_path, 2);
            var standard_ids = ReadSingleColumn(file_to_compare, 2);

            new_ids.Should().BeEquivalentTo(standard_ids);
            new_output.Should().BeEquivalentTo(standard_output);

            File.Delete(temp_output_path);
        }

        public List<string> ReadSingleColumn(string file_path, int index)
        {
            List<string> column_vals = new List<string>();
            using (var reader = new StreamReader(file_path))
            {
                List<string> listA = new List<string>();
                List<string> listB = new List<string>();
                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();
                    List<string> values = line.Split(',').ToList();

                    column_vals.Add(values[index]);
                }
            }
            return column_vals;
        }

        [Theory]
        [InlineData("Heart", "1115116")]
        [InlineData("Intestine", "1111590")]
        [InlineData("Liver", "1111923", "_Reduced")]
        [InlineData("Lung", "1152752")]
        [InlineData("HL", "1111617")]
        public void PolicySystemComparisonTest(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<Candidate> SortedCands;

            var PolicySystem = new PolicySystem(policy_file, screened_file);

            var DerivedFields = FieldHelper.DeseralizeDerivedInput(derived_file);
            var Tables = TableHelper.DeseralizeTableInput(tables_file);
            PolicySystem.SetRequiredFields(DerivedFields, Tables, OutputType.reqfields);

            var CandData = TableHelper.BuildTableFromDescriptor(TableHelper.ReturnTableDescriptor("candidate", cand_data));
            var DonData = TableHelper.BuildTableFromDescriptor(TableHelper.ReturnTableDescriptor("donor", don_data));
            var CandHeaders = TableHelper.ReturnTableColumns(CandData);
            var DonHeaders = TableHelper.ReturnTableColumns(DonData);
            var Fields = CreateFields(PolicySystem.requiredfields, CandHeaders, DonHeaders, DerivedFields, Tables);

            var Cands = ParseCandidateTable(CandData, PolicySystem.requiredfields);
            var Dons = ParseDonorTable(DonData, PolicySystem.requiredfields);
            SortedCands = PolicySystem.RunMatchRun(Cands, Dons[0], Fields);
            //RequiredFields.Clear();

            string temp_output_path = Path.Combine(output_path, $"{organ}_temp_output.csv");
            string file_to_compare = Path.Combine(output_path, $"{organ}Matchrun{mr_id}.csv");

            PolicySystem.mrFunction.WriteCandidatesToFile(SortedCands, Dons[0], Fields, OutputType.standard, temp_output_path);

            var new_output = File.ReadLines(temp_output_path);
            var standard_output = File.ReadLines(file_to_compare);

            new_output.Should().BeEquivalentTo(standard_output);

            File.Delete(temp_output_path);
        }
    }
}
