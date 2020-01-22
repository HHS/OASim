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
            MRFunction.CandDonValues.Clear();

            var Fields = new Dictionary<string, IField>();
            Fields.Add("param1", new InputField("param1", InputSource.donor, DataType.categorical));
            Fields.Add("param2", new InputField("param2", InputSource.donor, DataType.numeric));
            Fields.Add("param3", new InputField("param3", InputSource.candidate, DataType.categorical));
            Fields.Add("param4", new InputField("param4", InputSource.candidate, DataType.numeric));

            Dictionary<string, string> don_cat_dictionary = new Dictionary<string, string> { { "param1", "A" } };
            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?> { { "param2", 10 } };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organ", don_num_dictionary, don_cat_dictionary, null);

            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "param3", "B" } };
            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "param4", 4 } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, cand_num_dictionary, cand_cat_dictionary, null);

            MRBooleanExpression BoolExp = new MRBooleanExpression("param2 > 15 && param1 == 'A' && param4 < 100 && param3 == 'B'");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            bool result = BoolExp.Evaluate(Donor, Candidate, Fields, null, ref cands_with_nulls);

            Assert.False(result);
        }

        [Fact]
        public void EvaluateMethodCategoricalTest()
        {
            MRFunction.CandDonValues.Clear();

            var Fields = new Dictionary<string, IField>
            { 
                { "age", new InputField("age", InputSource.candidate, DataType.categorical) }
            };

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?>
            {
                { "age" , 1 }
            };

            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, cand_num_dictionary, null, null);

            MRCategoricalExpression exp = new MRCategoricalExpression("if (age < 10, 'P', 'A'");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            string result = exp.Evaluate(null, Candidate, Fields, null, ref cands_with_nulls);

            Assert.Equal("'P'", result);
        }

        [Fact]
        public void EvaluateMethodNumericTest()
        {
            MRFunction.CandDonValues.Clear();

            var Fields = new Dictionary<string, IField>();
            Fields.Add("param1", new InputField("param1", InputSource.donor, DataType.numeric));
            Fields.Add("param2", new InputField("param2", InputSource.donor, DataType.numeric));
            Fields.Add("param3", new InputField("param3", InputSource.candidate, DataType.numeric));
            Fields.Add("param4", new InputField("param4", InputSource.candidate, DataType.numeric));

            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?>
            {
                { "param1" , 10 }
                , { "param2" , 20 }
            };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organType", don_num_dictionary, null, null);

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?>
            {
                { "param3" , 1 }
                , { "param4" , 2 }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, cand_num_dictionary, null, null);

            MRNumericExpression NumExp = new MRNumericExpression("param1 + 15 - param2 * 1 + param3 / 1 - param4 + 1");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            double result = NumExp.Evaluate(Donor, Candidate, Fields, null, ref cands_with_nulls);

            Assert.Equal(5,result);
        }

        [Fact]
        public void FieldRefsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "(age + weight)/3 * h + 2 > 5 + c && height < 12 && height > 2 && abo == 'A'";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Dictionary<string, DataType> Parameters = new Dictionary<string, DataType>
            {
                { "age", DataType.numeric }
                , { "weight", DataType.numeric }
                , { "height", DataType.numeric }
                , { "c", DataType.numeric }
                , { "h", DataType.numeric }
                , { "abo", DataType.categorical }
            };

            Parameters.Should().BeEquivalentTo(Expression.FieldRefs);
        }

        [Fact]
        public void CategoricalPairsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "blood_type == 'A' && name == 'Todd' && zero_mismatch && age > 18 && abo != 'B'";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            HashSet<string> Levels1 = new HashSet<string> { "'A'" };
            HashSet<string> Levels2 = new HashSet<string> { "'Todd'" };
            HashSet<string> Levels3 = new HashSet<string> { "'B'" };

            Dictionary<string, (bool, HashSet<string>)> CategoricalPairs = new Dictionary<string, (bool, HashSet<string>)>
            {
                { "blood_type", (true, Levels1) }
                , { "name", (true, Levels2) }
                , { "abo", (false, Levels3)}
            };

            CategoricalPairs.Should().BeEquivalentTo(Expression.CategoricalPairs);
        }

        [Fact]
        public void NumericPairsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "age > 5 && height < 12 && height >= 2 && bloodtype = 'A' && zero_mismatch";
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

        [Fact]
        public void BooleanPairsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "zero_mismatch && bloodtype == 'A' && age < 18 && !incompat && prior_donor && distance >= 250";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Dictionary<string, MRExpression.NegationEnum> BooleanPairs = new Dictionary<string, MRExpression.NegationEnum>
            {
                { "zero_mismatch", MRExpression.NegationEnum.not_negated }
                , { "incompat", MRExpression.NegationEnum.negated }
                , { "prior_donor", MRExpression.NegationEnum.not_negated }
            };

            BooleanPairs.Should().BeEquivalentTo(Expression.BooleanPairs);
        }

        [Fact]
        public void Test()
        {
            
        }
    }
}
