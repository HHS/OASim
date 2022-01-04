using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Linq;
using FluentAssertions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.Policy;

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

            Policy ManualPolicy = null;
            List<Rule> PolicyRules = new List<Rule>();
            List<Tier> TierList = new List<Tier>();
            List<Sort> Fields = new List<Sort>();

            string PolicyName = "Test Policy, that uses this name";

            string RuleName1 = "Older Donors";
            string DonorFilter1 = "([numeric_field_1_modified]) > 1000";
            string RuleName2 = "Younger Donors";
            string DonorFilter2 = "([numeric_field_1_modified]) <= 1000";

            string CandidateFilter11 = "(([cand_bloodtype]) = 'A') and (([numeric_field_1]) > 25)";
            string CandidateFilter12 = "(([cand_bloodtype]) = 'A') and (([numeric_field_1]) <= 25)";
            string CandidateFilter13 = "([cand_bloodtype]) = 'B'";
            string CandidateFilter14 = "([cand_bloodtype]) = 'AB'";
            string CandidateFilter15 = "([cand_bloodtype]) = 'O'";

            string CandidateFilter21 = "(([cand_bloodtype]) = 'B') and (([abo_compat]) = 'X')";
            string CandidateFilter22 = "(([cand_bloodtype]) = 'B') and (([abo_compat]) != 'X')";
            string CandidateFilter23 = "(([cand_bloodtype]) = 'A') and (([other_category]) = 'Z')";
            string CandidateFilter24 = "(([cand_bloodtype]) = 'A') and (([other_category]) != 'Z')";
            string CandidateFilter25 = "(([cand_bloodtype]) = 'AB') and (([don_cand_num_1_difference]) < 1000)";
            string CandidateFilter26 = "(([cand_bloodtype]) = 'AB') and (([don_cand_num_1_difference]) >= 1000)";
            string CandidateFilter27 = "([cand_bloodtype]) = 'O'";

            string SortNumber1 = "[numeric_field_2]";
            string SortNumber2 = "[numeric_field_3]";

            ManualPolicy = new Policy(PolicyName,PolicyRules);

            ManualPolicy.RuleList.Add(new Rule(RuleName1, DonorFilter1, TierList));
            ManualPolicy.RuleList.Add(new Rule(RuleName2, DonorFilter2, TierList));

            ManualPolicy.RuleList[0].TierList.Add(new Tier(CandidateFilter11, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new Tier(CandidateFilter12, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new Tier(CandidateFilter13, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new Tier(CandidateFilter14, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new Tier(CandidateFilter15, Fields));

            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter21, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter22, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter23, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter24, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter25, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter26, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new Tier(CandidateFilter27, Fields));

            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new Sort(SortNumber1));
            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new Sort(SortNumber1));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[0].TierList[2].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[0].TierList[3].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[0].TierList[4].SortFields.Add(new Sort(SortNumber2));

            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new Sort(SortNumber1));
            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new Sort(SortNumber1));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[2].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[3].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[4].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[5].SortFields.Add(new Sort(SortNumber2));
            ManualPolicy.RuleList[1].TierList[6].SortFields.Add(new Sort(SortNumber2));

            Policy DeserializedPolicy = DeseralizePolicy(FilePath);

            DeserializedPolicy.RuleList[0].Should().BeEquivalentTo(ManualPolicy.RuleList[0]);
            DeserializedPolicy.RuleList[1].Should().BeEquivalentTo(ManualPolicy.RuleList[1]);

            DeserializedPolicy.Should().BeEquivalentTo(ManualPolicy);
        }
    }
}
