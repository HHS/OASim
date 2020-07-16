using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using System.IO;
using FluentAssertions;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.Table;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.DataClasses;

namespace MatchRunTests
{
    public class FileReaderTests : IDisposable
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public FileReaderTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        public void Dispose()
        {
            loaded_tables.Clear();
        }

        string policy_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml";
        string derived_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.yml";
        string screened_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.yml";
        string tables_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\tables.yml";
        string cand_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv";
        string don_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv";

        string bad_cand_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_bad.csv";

        [Fact]
        public void ValidatePolicyReader()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = DeseralizePolicy(policy_file);
                Policy.RuleList.Count.Should().Be(2);
                Policy.RuleList[0].TierList.Count.Should().Be(36);
            }
        }

        [Fact]
        public void ValidatePolicySystem()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var PolicySystem = new PolicySystem(Policy, screened_list);
                PolicySystem.Policy.RuleList.Count.Should().Be(2);
                PolicySystem.Screens.Count.Should().Be(4);
            }
        }

        [Fact]
        public void ValidatePolicySystemRequiredFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var PolicySystem = new PolicySystem(Policy, screened_list);
                PolicySystem.SetRequiredFields(derived_list, tables_list, MRFunction.OutputType.reqfields);
                PolicySystem.Policy.RuleList.Count.Should().Be(2);
                PolicySystem.Screens.Count.Should().Be(4);
                PolicySystem.requiredfields.Count.Should().Be(30);
                var levels = PolicySystem.requiredfields["abo_compat"];
                levels.Levels.Should().BeEquivalentTo(new string[] { "I", "C", "X" });
            }
        }

        [Fact]
        public void ValidateCreatedFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                derived_list.Count.Should().Be(15);
                screened_list.Count.Should().Be(4);
                tables_list.Count.Should().Be(1);
                derived_list[2].Name.Should().Be("numeric_field_1_modified");
            }
        }

        [Fact]
        public void ValidateRequiredFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = GetRequiredFields(Policy, derived_list, CreateScreenedFields(screened_list), tables_list, MRFunction.OutputType.reqfields);
                RequiredFieldsList.Count.Should().Be(30);
                var levels = RequiredFieldsList["abo_compat"];
                levels.Levels.Should().BeEquivalentTo(new string[] { "I", "C", "X" });
            }
        }

        [Fact]
        public void ValidateValidateFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = GetRequiredFields(Policy, derived_list, CreateScreenedFields(screened_list), tables_list, MRFunction.OutputType.reqfields);
                var cand_table = BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data));
                var don_table = BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data));
                var cand_headers = ReturnTableColumns(cand_table);
                var don_headers = ReturnTableColumns(don_table);
                var valid_field_check = ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list);

                valid_field_check.valid.Should().Be(true);
                valid_field_check.missingfields.Count.Should().Be(0);

                var bad_candtable = BuildTableFromDescriptor(ReturnTableDescriptor("candidate", bad_cand_file));
                var bad_candheader = ReturnTableColumns(bad_candtable);
                var bad_field_check = ValidateFields(bad_candheader, don_headers, RequiredFieldsList, derived_list);

                bad_field_check.valid.Should().Be(false);
                bad_field_check.missingfields.Count.Should().Be(13);
                bad_field_check.missingfields[0].Should().Be("cand_age");
            }
        }

        [Fact]
        public void ValidateCreateFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = GetRequiredFields(Policy, derived_list, CreateScreenedFields(screened_list), tables_list, MRFunction.OutputType.reqfields);
                var cand_table = BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data));
                var don_table = BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data));
                var cand_headers = ReturnTableColumns(cand_table);
                var don_headers = ReturnTableColumns(don_table);
                var FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list, tables_list);

                FieldList.Count.Should().Be(30);
                FieldList.Should().ContainKey("cand_age");
            }
        }

        [Fact]
        public void ValidateParsePatients()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var Policy = DeseralizePolicy(policy_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var screened_list = DeseralizeScreenedInput(screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = GetRequiredFields(Policy, derived_list, CreateScreenedFields(screened_list), tables_list, MRFunction.OutputType.reqfields);

                var cand_table = BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data));
                var don_table = BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data));
                var candidates = ParseCandidateTable(cand_table, RequiredFieldsList);
                var donors = ParseDonorTable(don_table, RequiredFieldsList);

                candidates.Count.Should().Be(1498);
                candidates[456].CategoricalValues.Count.Should().Be(3);
                candidates[762].NumericValues.Count.Should().Be(9);
                donors.Count.Should().Be(265);
                donors[102].CategoricalValues.Count.Should().Be(2);
                donors[30].NumericValues.Count.Should().Be(3);
            }
        }
    }
}
