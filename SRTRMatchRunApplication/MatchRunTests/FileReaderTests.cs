using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using System.IO;
using FluentAssertions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.Policy;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.TableCache;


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
                Policy Policy = DeseralizePolicy(policy_file);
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
                var PolicySystem = new PolicySystem(policy_file, screened_file);
                PolicySystem.Policy.RuleList.Count.Should().Be(2);
                PolicySystem.Screens.Count.Should().Be(4);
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
                var PolicySystem = new PolicySystem(policy_file, screened_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = new RequiredFieldHelper().GetRequiredFields(PolicySystem, derived_list, tables_list, OutputType.reqfields);
                RequiredFieldsList.Count.Should().Be(28);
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
                var PolicySystem = new PolicySystem(policy_file, screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var cand_table = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
                var don_table = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
                var cand_headers = GetHeaders(cand_table);
                var don_headers = GetHeaders(don_table);
                var FieldDescriptors = CreateFieldDescriptors(derived_file, cand_headers, don_headers);
                var RequiredFieldsList = new RequiredFieldHelper().GetRequiredFields(PolicySystem, FieldDescriptors, tables_list, OutputType.reqfields);
                var valid_field_check = ValidateFields(RequiredFieldsList, FieldDescriptors);

                valid_field_check.valid.Should().Be(true);
                valid_field_check.missingfields.Count.Should().Be(0);

                var bad_candtable = new DataSourceTable("bad_cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", bad_cand_file)));
                var bad_candheader = GetHeaders(bad_candtable);
                var bad_descriptors = CreateFieldDescriptors(derived_file, bad_candheader, don_headers);
                var bad_field_check = ValidateFields(RequiredFieldsList, bad_descriptors);

                bad_field_check.valid.Should().Be(false);
                bad_field_check.missingfields.Count.Should().Be(12);
                bad_field_check.missingfields[0].Should().Be("cand_age");
            }
        }

        [Fact]
        public void ValidateCreateFields()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var PolicySystem = new PolicySystem(policy_file, screened_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var cand_table = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
                var don_table = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
                var cand_headers = GetHeaders(cand_table);
                var don_headers = GetHeaders(don_table);
                var field_descriptors = CreateFieldDescriptors(derived_file, cand_headers, don_headers);
                var RequiredFieldsList = new RequiredFieldHelper().GetRequiredFields(PolicySystem, field_descriptors, tables_list, OutputType.reqfields);
                var FieldList = CreateFields(RequiredFieldsList, field_descriptors, tables_list);

                FieldList.Count.Should().Be(28);
                FieldList.Should().ContainKey("cand_age");
            }
        }

        [Fact]
        public void ValidateParsePatients()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var PolicySystem = new PolicySystem(policy_file, screened_file);
                var derived_list = DeseralizeDerivedInput(derived_file);
                var tables_list = DeseralizeTableInput(tables_file);
                var RequiredFieldsList = new RequiredFieldHelper().GetRequiredFields(PolicySystem, derived_list, tables_list, OutputType.reqfields);

                var cand_table = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
                var don_table = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
                var candidates = ParseCandidateTable(cand_table, RequiredFieldsList);
                var donors = ParseDonorTable(don_table, RequiredFieldsList);

                candidates.Count.Should().Be(1498);
                candidates[456].Dictionaries.CategoricalValues.Count.Should().Be(2);
                candidates[762].Dictionaries.NumericValues.Count.Should().Be(7);
                donors.Count.Should().Be(265);
                donors[102].Dictionaries.CategoricalValues.Count.Should().Be(1);
                donors[30].Dictionaries.NumericValues.Count.Should().Be(3);
            }
        }
    }
}
