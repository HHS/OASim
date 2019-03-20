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
                List<FieldClasses.Field> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
                bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<(string, string)> missingfields);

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
                List<FieldClasses.Field> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_bad.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
                bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<(string, string)> missingfields);

                header_check.Should().BeFalse();
                missingfields.Count.Should().Be(1);
                missingfields[0].Item1.Should().Be("numeric_field_3");
                missingfields[0].Item2.Should().Be("candidate");
            }

        }
    }
}
