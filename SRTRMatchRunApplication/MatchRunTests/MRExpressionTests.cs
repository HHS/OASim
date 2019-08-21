using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using FluentAssertions;

namespace MatchRunTests
{
    public class MRExpressionTests
    {
        private readonly ITestOutputHelper output;

        public MRExpressionTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void EvaluateMethodBoolTest()
        {
            var Fields = new Dictionary<string, IField>();
            Fields.Add("param1", new InputField("param1", InputField.InputType.don_categorical));
            Fields.Add("param2", new InputField("param2", InputField.InputType.don_numeric));
            Fields.Add("param3", new InputField("param3", InputField.InputType.cand_categorical));
            Fields.Add("param4", new InputField("param4", InputField.InputType.cand_numeric));

            Dictionary<string, string> don_cat_dictionary = new Dictionary<string, string>
            {
                { "param1", "A" }
            };
            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?>
            {
                { "param2", 10 }
            };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organ", don_num_dictionary, don_cat_dictionary);

            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string>
            {
                { "param3", "B" }
            };
            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?>
            {
                { "param4", 4 }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, cand_num_dictionary, cand_cat_dictionary);

            MRBooleanExpression BoolExp = new MRBooleanExpression("param2 > 15 && param1 == 'A' && param4 < 100 && param3 == 'B'");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            bool result = BoolExp.Evaluate(Donor, Candidate, Fields, ref cands_with_nulls);

            Assert.False(result);
        }

        [Fact]
        public void EvaluateMethodNumericTest()
        {
            var Fields = new Dictionary<string, IField>();
            Fields.Add("param1", new InputField("param1", InputField.InputType.don_numeric));
            Fields.Add("param2", new InputField("param2", InputField.InputType.don_numeric));
            Fields.Add("param3", new InputField("param3", InputField.InputType.cand_numeric));
            Fields.Add("param4", new InputField("param4", InputField.InputType.cand_numeric));

            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?>
            {
                { "param1" , 10 }
                , { "param2" , 20 }
            };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organType", don_num_dictionary, null);

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?>
            {
                { "param3" , 1 }
                , { "param4" , 2 }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, cand_num_dictionary, null);

            MRNumericExpression BoolExp = new MRNumericExpression("param1 + 15 - param2 * 1 + param3 / 1 - param4 + 1");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            double result = BoolExp.Evaluate(Donor, Candidate, Fields, ref cands_with_nulls);

            Assert.Equal(5,result);
        }

        [Fact]
        public void FieldNameTest()
        {
            string ExpressionString = "(age + weight) > 5 && height < 12 && height > 2";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            HashSet<string> Parameters = new HashSet<string>
            {
                "age"
                , "weight"
                , "height"
            };

            Assert.Equal(Parameters, Expression.FieldNames);
        }

        [Fact]
        public void CategoricalPairsTest()
        {
            string ExpressionString = "blood_type == 'A' && name == 'Todd'";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            HashSet<string> Levels1 = new HashSet<string> { "'A'" };
            HashSet<string> Levels2 = new HashSet<string> { "'Todd'" };

            Dictionary<string, HashSet<string>> CategoricalPairs = new Dictionary<string, HashSet<string>>
            {
                { "blood_type", Levels1 }
                , { "name", Levels2 }
            };

            CategoricalPairs.Should().BeEquivalentTo(Expression.CategoricalPairs);
        }

        [Fact]
        public void NumericPairsTest()
        {
            string ExpressionString = "age > 5 && height < 12 && height >= 2";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Interval age_interval = new Interval(Interval.EndTypeEnum.open, 5, double.PositiveInfinity, Interval.EndTypeEnum.open);
            Interval hgt_interval = new Interval(Interval.EndTypeEnum.closed, 2, 12, Interval.EndTypeEnum.open);

            Dictionary<string, Interval> NumericPairs = new Dictionary<string, Interval>
            {
                { "age", age_interval }
                , { "height", hgt_interval}
            };

            NumericPairs.Should().BeEquivalentTo(Expression.NumericPairs);
        }
    }
}
