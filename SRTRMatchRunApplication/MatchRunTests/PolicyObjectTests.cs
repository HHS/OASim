using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunConsole;
using MatchRunEngine;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Linq;
using FluentAssertions;

namespace MatchRunTests
{
    public class PolicyObjectTests
    {
        private readonly ITestOutputHelper output;

        public PolicyObjectTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void ManualPolicyObjectComparisonTest()
        {
            string FilePath = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml";

            PolicyClass ManualPolicy = null;
            List<RuleClass> PolicyRules = new List<RuleClass>();
            List<TierClass> TierList = new List<TierClass>();
            List<SortClass> Fields = new List<SortClass>();

            string PolicyName = "Test Policy, that uses this name";

            string RuleName1 = "Older Donors";
            string DonorFilter1 = "numeric_field_1_modified > 1000";
            string RuleName2 = "Younger Donors";
            string DonorFilter2 = "numeric_field_1_modified <= 1000";

            string CandidateFilter11 = "cand_bloodtype == 'A' && numeric_field_1 > 25";
            string CandidateFilter12 = "cand_bloodtype == 'A' && numeric_field_1 <= 25";
            string CandidateFilter13 = "cand_bloodtype == 'B'";
            string CandidateFilter14 = "cand_bloodtype == 'AB'";
            string CandidateFilter15 = "cand_bloodtype == 'O'";

            string CandidateFilter21 = "cand_bloodtype == 'B' && abo_compat == 'X'";
            string CandidateFilter22 = "cand_bloodtype == 'B' && abo_compat != 'X'";
            string CandidateFilter23 = "cand_bloodtype == 'A' && other_category == 'Z'";
            string CandidateFilter24 = "cand_bloodtype == 'A' && other_category != 'Z'";
            string CandidateFilter25 = "cand_bloodtype == 'AB' && don_cand_num_1_difference < 1000";
            string CandidateFilter26 = "cand_bloodtype == 'AB' && don_cand_num_1_difference >= 1000";
            string CandidateFilter27 = "cand_bloodtype == 'O'";

            string SortNumber1 = "numeric_field_2";
            string SortNumber2 = "numeric_field_3";

            ManualPolicy = new PolicyClass(PolicyName,PolicyRules);

            ManualPolicy.RuleList.Add(new RuleClass(RuleName1, DonorFilter1, TierList));
            ManualPolicy.RuleList.Add(new RuleClass(RuleName2, DonorFilter2, TierList));

            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter11, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter12, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter13, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter14, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter15, Fields));

            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter21, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter22, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter23, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter24, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter25, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter26, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter27, Fields));

            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new SortClass(SortNumber1));
            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new SortClass(SortNumber1));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[0].TierList[2].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[0].TierList[3].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[0].TierList[4].SortFields.Add(new SortClass(SortNumber2));

            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new SortClass(SortNumber1));
            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new SortClass(SortNumber1));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[2].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[3].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[4].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[5].SortFields.Add(new SortClass(SortNumber2));
            ManualPolicy.RuleList[1].TierList[6].SortFields.Add(new SortClass(SortNumber2));

            PolicyClass DeserializedPolicy = FileReader.ReadYamlFile(FilePath);

            DeserializedPolicy.Should().BeEquivalentTo(ManualPolicy);
        }

        [Fact]
        public void YmlVsTxtPolicyObjectComparisonTest()
        {
            string YmlFile = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml";
            string TxtFile = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt";

            PolicyClass YmlPolicy = FileReader.ReadYamlFile(YmlFile);
            PolicyClass TxtPolicy = FileReader.ReadPolicyFile(TxtFile);

            YmlPolicy.Should().BeEquivalentTo(TxtPolicy);
        }
    }
}
