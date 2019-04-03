using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using MatchRunConsole;
using System.IO;
using System.Collections.Generic;
using FluentAssertions;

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
        public void ValidateHeaderCheck()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
                bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<string> missingfields);

                header_check.Should().BeTrue();
                missingfields.Count.Should().Be(0);
            }

        }

        [Fact]
        public void ValidateHeaderFail()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_bad.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
                bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<string> missingfields);

                header_check.Should().BeFalse();
                missingfields.Count.Should().Be(1);
                missingfields[0].Should().Be("numeric_field_3");
            }

        }

        [Fact]
        public void ValidateCandidateAndDonorValues()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";

                List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)FileReader.ParsePatientFile(candidate_file
                                                                                                                            ,RequiredFieldsList
                                                                                                                            ,FieldClasses.DataSource_EnumValues.candidate);
                List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)FileReader.ParsePatientFile(donor_file
                                                                                                                ,RequiredFieldsList
                                                                                                                ,FieldClasses.DataSource_EnumValues.donor);
                candidates.Count.Should().Be(100);
                donors.Count.Should().Be(50);

                candidates[10].id.Should().Be("C811");
                candidates[10].NumericValues.Count.Should().Be(3);

            }

        }
    }
}
