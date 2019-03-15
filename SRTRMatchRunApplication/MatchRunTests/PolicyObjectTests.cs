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

            ManualPolicy = new PolicyClass(PolicyName,PolicyRules);

            ManualPolicy.RuleList.Add(new RuleClass(RuleName1, DonorFilter1, TierList));
            ManualPolicy.RuleList.Add(new RuleClass(RuleName2, DonorFilter2, TierList));

            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter11, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter12, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter13, Fields));

            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter21, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter22, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter23, Fields));

            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[0].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));

            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[1].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));

            PolicyClass DeserializedPolicy = FileReader.ReadYamlFile(FilePath);

            DeserializedPolicy.Should().BeEquivalentTo(ManualPolicy);
            //Assert.True(PublicInstancePropertiesEqual(ManualPolicy, DeserializedPolicy));
        }

        [Fact]
        public void YmlVsTxtPolicyObjectComparisonTest()
        {
            string YmlFile = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml";
            string TxtFile = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt";

            PolicyClass YmlPolicy = FileReader.ReadYamlFile(YmlFile);
            PolicyClass TxtPolicy = FileReader.ReadPolicyFile(TxtFile);

            YmlPolicy.RuleList[0].TierList[0].SortFields[0].FieldName.Should().BeEquivalentTo(TxtPolicy.RuleList[0].TierList[0].SortFields[0].FieldName);
            //Assert.True(PublicInstancePropertiesEqual(YmlPolicy, TxtPolicy));
        }
        
        // the following code taken from https://buildplease.com/pages/testing-deep-equalilty/
        public static bool PublicInstancePropertiesEqual<T>(T self, T to, params string[] ignore) where T : class
        {
            if (self != null && to != null)
            {
                var type = typeof(T);
                var ignoreList = new List<string>(ignore);
                var unequalProperties =
                    from pi in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    where !ignoreList.Contains(pi.Name)
                    let selfValue = type.GetProperty(pi.Name).GetValue(self, null)
                    let toValue = type.GetProperty(pi.Name).GetValue(to, null)
                    where selfValue != toValue && (selfValue == null || !selfValue.Equals(toValue))
                    select selfValue;
                return !unequalProperties.Any();
            }
            return self == to;
        }
    }
}
