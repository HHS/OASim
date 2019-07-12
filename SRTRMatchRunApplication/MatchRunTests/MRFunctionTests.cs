using FluentAssertions;
using MatchRunConsole;
using MatchRunEngine;
using MatchRunReader;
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

        string policy_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml";
        string derived_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv";
        string screened_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.csv";
        string cand_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv";
        string don_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv";

        [Fact]
        public void MRCandidateTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                var teststring = "1,1,a,b,c,\"d\",\"5.1\"";
                var candstring = new MRFunction.MRCandidate(0, "a", "b", "c", "d", new List<double>() { 5.1 }).ConvertToString(0);
                candstring.Should().BeEquivalentTo(teststring);
            }

        }

        [Fact]
        public void MatchRunTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                PolicyClass Policy = FileReader.ReadPolicyFile(policy_file);
                Dictionary<string, string> derived_list = FileReader.ParseCreatedFields(derived_file);
                Dictionary<string, string> screened_list = FileReader.ParseCreatedFields(screened_file);
                List<(string, HashSet<string>)> RequiredFieldsList = FileReader.GetRequiredFields(Policy, derived_list, screened_list);
                List<string> cand_headers = FileReader.ReturnHeaders(cand_data);
                List<string> don_headers = FileReader.ReturnHeaders(don_data);
                HashSet<Field> FieldList = FileReader.CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list);
                List<DataClasses.CandidateClass> candidates = FileReader.ParseCandidateFile(cand_data, RequiredFieldsList);
                List<DataClasses.DonorClass> donors = FileReader.ParseDonorFile(don_data, RequiredFieldsList);
                List<MRCandidate> sorted_candidates = RunMRFunction(Policy, candidates, donors[0], FieldList, screened_list, out HashSet<string> null_cand_ids);

                sorted_candidates.FindAll(x => x.tier == 0).Count.Should().Be(286);
                sorted_candidates.FindAll(x => x.tier == 1).Count.Should().Be(269);
                sorted_candidates.FindAll(x => x.tier == -2).Count.Should().Be(785);
                sorted_candidates[0].cand_id.Should().Be("1179289");
            }

        }
    }
}
