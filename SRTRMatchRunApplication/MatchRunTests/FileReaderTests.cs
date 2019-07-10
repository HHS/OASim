using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using MatchRunConsole;
using System.IO;
using System.Collections.Generic;
using FluentAssertions;
using MatchRunReader;
using System.Linq;

namespace MatchRunTests
{
    public class FileReaderTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public FileReaderTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void ValidatePolicyReader()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml");
                Policy.RuleList.Count.Should().Be(2);
                Policy.RuleList[0].TierList.Count.Should().Be(36);
            }
        }

        [Fact]
        public void ValidateCreatedFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv");
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv");
                derived_list.Count.Should().Be(7);
                screened_list.Count.Should().Be(4);
                derived_list.GetValueOrDefault("numeric_field_1_modified").Should().Be(" don_age * 1.5");
            }
        }

        [Fact]
        public void ValidateRequiredFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml");
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv");
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv");
                List<(string, HashSet<string>)> RequiredFieldsList = FileReader.GetRequiredFields(Policy, derived_list, screened_list);
                RequiredFieldsList.Count.Should().Be(21);
                var abo_levels = RequiredFieldsList.Find(x => x.Item1 == "abo_compat");
                abo_levels.Item2.Should().BeEquivalentTo(new string[] { "I", "C", "X" });
            }
        }

        [Fact]
        public void ValidateValidateFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml");
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv");
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv");
                List<string> cand_headers = FileReader.ReturnHeaders("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv");
                List<string> don_headers = FileReader.ReturnHeaders("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv");
                List<(string, HashSet<string>)> RequiredFieldsList = FileReader.GetRequiredFields(Policy, derived_list, screened_list);
                bool valid_field_check = FileReader.ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list, out List<string> missingfields);

                valid_field_check.Should().Be(true);
                missingfields.Count.Should().Be(0);

                PolicyClass BadPolicy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy_grouping.yml");
                RequiredFieldsList = FileReader.GetRequiredFields(BadPolicy, derived_list, screened_list);
                bool bad_field_check = FileReader.ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list, out List<string> missingfields2);

                bad_field_check.Should().Be(false);
                missingfields2.Count.Should().Be(1);
                missingfields2[0].Should().Be("cand_group");
            }
        }

        [Fact]
        public void ValidateCreateFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml");
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv");
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv");
                List<string> cand_headers = FileReader.ReturnHeaders("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv");
                List<string> don_headers = FileReader.ReturnHeaders("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv");
                List<(string, HashSet<string>)> RequiredFieldsList = FileReader.GetRequiredFields(Policy, derived_list, screened_list);
                HashSet<Field> FieldList = FileReader.CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list);

                FieldList.Count.Should().Be(21);
                List<Field> testlist = FieldList.ToList();
                testlist[2].FieldName.Should().Be("cand_age");
            }
        }

        [Fact]
        public void ValidateParsePatients()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml");
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv");
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv");
                List<(string, HashSet<string>)> RequiredFieldsList = FileReader.GetRequiredFields(Policy, derived_list, screened_list);

                List<DataClasses.CandidateClass> candidates = FileReader.ParseCandidateFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv", RequiredFieldsList);
                List<DataClasses.DonorClass> donors = FileReader.ParseDonorFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv", RequiredFieldsList);

                candidates.Count.Should().Be(1498);
                candidates[456].CategoricalValues.Count.Should().Be(3);
                candidates[762].NumericValues.Count.Should().Be(9);
                donors.Count.Should().Be(265);
                donors[102].CategoricalValues.Count.Should().Be(1);
                donors[30].NumericValues.Count.Should().Be(3);
            }
        }
    }
}
