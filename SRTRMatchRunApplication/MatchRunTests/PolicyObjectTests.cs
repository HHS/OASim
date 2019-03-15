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
            List<FieldClasses.NumericField> Fields = new List<FieldClasses.NumericField>();

            string PolicyName = "Test Policy, that uses this name";

            string RuleName1 = "Older Donors";
            string DonorFilter1 = "donor_numeric_1 > 1000";
            string RuleName2 = "Younger Donors";
            string DonorFilter2 = "donor_numeric_1 <= 1000";

            string CandidateFilter11 = "category_field_1 == 'A' & numeric_field_1 > 25";
            string CandidateFilter12 = "category_field_1 == 'A' & numeric_field_1 <= 25";
            string CandidateFilter13 = "category_field_1 == 'B'";

            string CandidateFilter21 = "category_field_1 == 'B' & numeric_field_1 > 25";
            string CandidateFilter22 = "category_field_1 == 'B' & numeric_field_1 <= 25";
            string CandidateFilter23 = "category_field_1 == 'A'";

            string SortNumber1 = "numeric_field_2";
            string SortNumber2 = "numeric_field_3";

            FieldClasses.DataSource_EnumValues Source = FieldClasses.DataSource_EnumValues.candidate;

            ManualPolicy = new PolicyClass(PolicyName,PolicyRules);

            ManualPolicy.RuleList.Add(new RuleClass(RuleName1, DonorFilter1, TierList));
            ManualPolicy.RuleList.Add(new RuleClass(RuleName2, DonorFilter2, TierList));

            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter11, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter12, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter13, Fields));

            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter21, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter22, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter23, Fields));

            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, Source));
            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, Source));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));
            ManualPolicy.RuleList[0].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));

            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, Source));
            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, Source));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));
            ManualPolicy.RuleList[1].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, Source));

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
