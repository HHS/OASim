using FluentAssertions;
using MatchRunConsole;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.MRFunction;

namespace MatchRunTests
{
    public class MRFunctionTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public MRFunctionTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void MatchRunTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
                string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";

                List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)FileReader.ParsePatientFile(candidate_file
                                                                                                                            , RequiredFieldsList
                                                                                                                            , FieldClasses.DataSource_EnumValues.candidate);
                List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)FileReader.ParsePatientFile(donor_file
                                                                                                                , RequiredFieldsList
                                                                                                                , FieldClasses.DataSource_EnumValues.donor);
                MRFunction matchrun = new MRFunction();
                List<MRCandidate> sorted_candidates = matchrun.RunMRFunction(Policy, candidates, donors[0]);

                sorted_candidates.FindAll(x => x.tier == 0).Count.Should().Be(22);
                sorted_candidates.FindAll(x => x.tier == 1).Count.Should().Be(21);
                sorted_candidates.FindAll(x => x.tier == 2).Count.Should().Be(57);
                sorted_candidates[0].cand_id.Should().Be("C882");
            }

        }
    }
}
