using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using FluentAssertions;
using static MatchRunEngine.MRExpression;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using System.Data;

namespace MatchRunTests
{
    public class MRExpressionTests
    {
        private readonly ITestOutputHelper output;

        private readonly MRFunction MRFunction = new MRFunction();

        public MRExpressionTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void NullDatetimeInputBoolExpTest()
        {
            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "input_date", new InputField("input_date", InputSource.candidate, DataType.datetime) }
            };

            Dictionary<string, DateTime?> cand_dt_dictionary = new Dictionary<string, DateTime?> { { "input_date", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(null, cand_dt_dictionary, null, null, null));

            MRBooleanExpression expression = new MRBooleanExpression("datetime(2001, 1, 1) >= datetime(input_date)");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            bool result = expression.Evaluate(null, Candidate, null, Fields);

            Assert.False(result);
        }

        [Fact]
        public void ReturnTypeTest()
        {
            string string1 = "a";
            string string2 = "a < b";
            string string3 = "a + b";
            string string4 = "'a'";
            string string5 = "datetime(a)";
            string string6 = "if (a < b, datetime(c), datetime(d))";
            string string7 = "if (a < b, c < d, e < f)";
            string string8 = "if (a < b, c, d)";
            string string9 = "if (a < b, c < d, e)";
            string string10 = "Asin(a)";
            string string11 = "if (a, if (b, c, d), e + f)";

            DataType? type1 = ReturnType(string1);
            DataType? type2 = ReturnType(string2);
            DataType? type3 = ReturnType(string3);
            DataType? type4 = ReturnType(string4);
            DataType? type5 = ReturnType(string5);
            DataType? type6 = ReturnType(string6);
            DataType? type7 = ReturnType(string7);
            DataType? type8 = ReturnType(string8);
            DataType? type9 = ReturnType(string9);
            DataType? type10 = ReturnType(string10);
            DataType? type11 = ReturnType(string11);

            Assert.True(type1 == null &&
                type2 == DataType.boolean &&
                type3 == DataType.numeric &&
                type4 == DataType.categorical &&
                type5 == DataType.datetime &&
                type6 == DataType.datetime &&
                type7 == DataType.boolean &&
                type8 == null &&
                type9 == DataType.boolean &&
                type10 == DataType.numeric &&
                type11 == DataType.numeric);
        }

        [Fact]
        public void EvaluateMethodBooleanTest()
        {
            MRFunction.CandDonValues.Clear();

            var Fields = new Dictionary<string, IField>();
            Fields.Add("param1", new InputField("param1", InputSource.donor, DataType.categorical));
            Fields.Add("param2", new InputField("param2", InputSource.donor, DataType.numeric));
            Fields.Add("param3", new InputField("param3", InputSource.candidate, DataType.categorical));
            Fields.Add("param4", new InputField("param4", InputSource.candidate, DataType.numeric));

            Dictionary<string, string> don_cat_dictionary = new Dictionary<string, string> { { "param1", "A" } };
            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?> { { "param2", 10 } };
            Donor Donor = new Donor("id", new List<string> { "organ" }, new ValueDictionary(don_num_dictionary, null, don_cat_dictionary, null, null));

            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "param3", "B" } };
            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "param4", 4 } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, cand_cat_dictionary, null, null));

            MRBooleanExpression BoolExp = new MRBooleanExpression("param2 > 15 && param1 == 'A' && param4 < 100 && param3 == 'B'");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            bool result = BoolExp.Evaluate(Donor, Candidate, null, Fields);

            Assert.False(result);
        }

        [Fact]
        public void EvaluateMethodCategoricalTest()
        {
            MRFunction.CandDonValues.Clear();

            var Fields = new Dictionary<string, IField> { { "age", new InputField("age", InputSource.candidate, DataType.numeric) } };

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "age" , 1 } };

            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, null, null, null));

            MRCategoricalExpression exp = new MRCategoricalExpression("if (age < 10, 'P', 'A')");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            string result = exp.Evaluate(null, Candidate, null, Fields);

            Assert.Equal("P", result);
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
            Donor Donor = new Donor("id", new List<string> { "organType" }, new ValueDictionary(don_num_dictionary, null, null, null, null));

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?>
            {
                { "param3" , 1 }
                , { "param4" , 2 }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, null, null, null));

            MRNumericExpression NumExp = new MRNumericExpression("param1 + 15 - param2 * 1 + param3 / 1 - param4 + 1");

            HashSet<string> cands_with_nulls = new HashSet<string>();
            double result = NumExp.Evaluate(Donor, Candidate, null, Fields);

            Assert.Equal(5,result);
        }

        [Fact]
        public void inlistFieldRefsTest()
        {
            MRFunction.CandDonValues.Clear();

            MRBooleanExpression expression = new MRBooleanExpression("inlist(a, b)");

            Dictionary<string, DataType> Parameters = new Dictionary<string, DataType>
            {
                { "a", DataType.categorical }
                , { "b", DataType.collection }
            };

            Parameters.Should().BeEquivalentTo(expression.FieldRefs);
        }

        [Fact]
        public void BoolExpFieldRefsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "(age + weight)/3 * Floor(distance) + 2 > kdpi + if (bool1, num1, num2 + num3) && height < 12 && height > 2 && abo == 'A' || is_active && if (a < 1, b, c) && num4 > num5 && 1 < 2";
            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Dictionary<string, DataType> Parameters = new Dictionary<string, DataType>
            {
                { "age", DataType.numeric }
                , { "weight", DataType.numeric }
                , { "height", DataType.numeric }
                , { "kdpi", DataType.numeric }
                , { "bool1", DataType.boolean }
                , { "num1", DataType.numeric }
                , { "num2", DataType.numeric }
                , { "num3", DataType.numeric }
                , { "distance", DataType.numeric }
                , { "abo", DataType.categorical }
                , { "is_active", DataType.boolean }
                , { "a", DataType.numeric }
                , { "b", DataType.boolean }
                , { "c", DataType.boolean }
                , { "num4", DataType.numeric }
                , { "num5", DataType.numeric }
            };

            Parameters.Should().BeEquivalentTo(Expression.FieldRefs);
        }

        [Fact]
        public void CatExpFieldRefsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "if (a < 1, b, c)";
            MRCategoricalExpression Expression = new MRCategoricalExpression(ExpressionString);

            Dictionary<string, DataType> Parameters = new Dictionary<string, DataType>
            {
                { "a", DataType.numeric }
                , { "b", DataType.categorical }
                , { "c", DataType.categorical }
            };

            Parameters.Should().BeEquivalentTo(Expression.FieldRefs);
        }

        [Fact]
        public void NumExpFieldRefsTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "a + b/c * if (cat == 'A', d, e)";
            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, DataType> Parameters = new Dictionary<string, DataType>
            {
                { "a", DataType.numeric }
                , { "b", DataType.numeric }
                , { "c", DataType.numeric }
                , { "cat", DataType.categorical }
                , { "d", DataType.numeric }
                , { "e", DataType.numeric }
            };

            Parameters.Should().BeEquivalentTo(Expression.FieldRefs);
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
        public void BoolExpNullHandlingTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString1 = "age < 10";
            string ExpressionString2 = "bloodtype != 'A'";
            string ExpressionString3 = "group == 'ped'";
            string ExpressionString5 = "distance < 10 || abo_compat == 'I'";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);
            MRBooleanExpression Expression4 = new MRBooleanExpression(ExpressionString5);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();
            Fields.Add("age", new InputField("age", InputSource.donor, DataType.numeric));
            Fields.Add("bloodtype", new InputField("bloodtype", InputSource.donor, DataType.categorical));
            Fields.Add("group", new InputField("group", InputSource.candidate, DataType.categorical));
            Fields.Add("is_active", new InputField("is_active", InputSource.candidate, DataType.boolean));
            Fields.Add("distance", new InputField("distance", InputSource.candidate, DataType.numeric));
            Fields.Add("abo_compat", new InputField("abo_compat", InputSource.candidate, DataType.categorical));

            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?> { { "age" , null } };
            Dictionary<string, string> don_cat_dictionary = new Dictionary<string, string> { { "bloodtype", null } };
            Donor Donor = new Donor("id", new List<string> { "organType" }, new ValueDictionary(don_num_dictionary, null, don_cat_dictionary, null, null));

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "distance" , null } };
            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "group", null }, { "abo_compat", "I" } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, cand_cat_dictionary, null, null));

            HashSet<string> null_cands = new HashSet<string>();
            bool result1 = Expression1.Evaluate(Donor, Candidate, null, Fields);
            bool result2 = Expression2.Evaluate(Donor, Candidate, null, Fields);
            bool result3 = Expression3.Evaluate(Donor, Candidate, null, Fields);
            bool result4 = Expression4.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result1 == false && result2 == true && result3 == false && result4 == true);
        }

        [Fact]
        public void CatExpNullHandlingTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString1 = "bloodtype";
            string ExpressionString2 = "if (num < 10, a, b)";

            MRCategoricalExpression Expression1 = new MRCategoricalExpression(ExpressionString1);
            MRCategoricalExpression Expression2 = new MRCategoricalExpression(ExpressionString2);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();
            Fields.Add("bloodtype", new InputField("bloodtype", InputSource.candidate, DataType.categorical));
            Fields.Add("num", new InputField("num", InputSource.candidate, DataType.numeric));
            Fields.Add("a", new InputField("a", InputSource.candidate, DataType.categorical));
            Fields.Add("b", new InputField("b", InputSource.candidate, DataType.categorical));

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "num", 11 } };
            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "bloodtype", null }, { "a", "'ped'" }, { "b", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, cand_cat_dictionary, null, null));

            HashSet<string> null_cands = new HashSet<string>();
            string result1 = Expression1.Evaluate(null, Candidate, null, Fields);
            string result2 = Expression2.Evaluate(null, Candidate, null, Fields);

            Assert.True(result1 == "" && result2 == "");
        }

        [Fact]
        public void NumExpNullHandlingTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString1 = "age";
            string ExpressionString2 = "wait_time_seconds + inactive_seconds";
            string ExpressionString3 = "length/width";
            string ExpressionString4 = "if (cat == 'A', a, b)";

            MRNumericExpression Expression1 = new MRNumericExpression(ExpressionString1);
            MRNumericExpression Expression2 = new MRNumericExpression(ExpressionString2);
            MRNumericExpression Expression3 = new MRNumericExpression(ExpressionString3);
            MRNumericExpression Expression4 = new MRNumericExpression(ExpressionString4);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();
            Fields.Add("age", new InputField("age", InputSource.donor, DataType.numeric));
            Fields.Add("wait_time_seconds", new InputField("wait_time_seconds", InputSource.candidate, DataType.numeric));
            Fields.Add("inactive_seconds", new InputField("inactive_seconds", InputSource.candidate, DataType.numeric));
            Fields.Add("length", new InputField("length", InputSource.candidate, DataType.numeric));
            Fields.Add("width", new InputField("width", InputSource.candidate, DataType.numeric));
            Fields.Add("cat", new InputField("cat", InputSource.donor, DataType.categorical));
            Fields.Add("a", new InputField("a", InputSource.donor, DataType.numeric));
            Fields.Add("b", new InputField("b", InputSource.donor, DataType.numeric));

            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?> { { "age", null }, { "a", null }, { "b", 1 } };
            Dictionary<string, string> don_cat_dictionary = new Dictionary<string, string> { { "cat", null } };
            Donor Donor = new Donor("id", new List<string> { "organType" }, new ValueDictionary(don_num_dictionary, null, don_cat_dictionary, null, null));

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "wait_time_seconds", null }, { "inactive_seconds", null }, { "length", 1 }, { "width", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, null, null, null));

            HashSet<string> null_cands = new HashSet<string>();
            double result1 = Expression1.Evaluate(Donor, Candidate, null, Fields);
            double result2 = Expression2.Evaluate(Donor, Candidate, null, Fields);
            double result3 = Expression3.Evaluate(Donor, Candidate, null, Fields);
            double result4 = Expression4.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result1.Equals(double.NaN) && result2.Equals(double.NaN) && result3.Equals(double.NaN) && result4 == 1);
        }

        [Fact]
        public void NullHandlingOverlappingFieldNamesTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "age < 10 || don_age < 10";

            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();
            Fields.Add("age", new InputField("age", InputSource.candidate, DataType.numeric));
            Fields.Add("don_age", new InputField("don_age", InputSource.donor, DataType.numeric));

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "age", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, null, null, null));

            Dictionary<string, double?> don_num_dictionary = new Dictionary<string, double?> { { "don_age", 2 } };
            Donor Donor = new Donor("id", new List<string> { "organ" }, new ValueDictionary(don_num_dictionary, null, null, null, null));

            HashSet<string> null_cands = new HashSet<string>();
            bool result = Expression.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result == true);
        }

        [Fact]
        public void ValidationFlagNotEqualsTest()
        {
            string ExpressionString1 = "num > 10";
            string ExpressionString2 = "cat == 'A'";
            string ExpressionString3 = "cat != 'A'";
            string ExpressionString4 = "cat1 == 'A' && num1 <= 10 && cat2 != 'B'";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);
            MRBooleanExpression Expression4 = new MRBooleanExpression(ExpressionString4);

            bool bool1 = Expression1.ValidationFlag == (true, null);
            bool bool2 = Expression2.ValidationFlag == (true, null);
            bool bool3 = Expression3.ValidationFlag == (false, MRExpression.ValidationError.not_equals);
            bool bool4 = Expression4.ValidationFlag == (false, MRExpression.ValidationError.not_equals);

            Assert.True(bool1 && bool2 && bool3 && bool4);
        }

        [Fact]
        public void ValidationFlagComplicatedNumericComparisonTest()
        {
            string ExpressionString1 = "Asin(num1) > 1";
            string ExpressionString2 = "num1 + num2 > num3";
            string ExpressionString3 = "if (bool1, num1, num2) <= num3/num4";
            string ExpressionString4 = "num1 <= 3";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);
            MRBooleanExpression Expression4 = new MRBooleanExpression(ExpressionString4);

            bool bool1 = Expression1.ValidationFlag == (false, ValidationError.complicated_numeric_comparison);
            bool bool2 = Expression2.ValidationFlag == (false, ValidationError.complicated_numeric_comparison);
            bool bool3 = Expression3.ValidationFlag == (false, ValidationError.complicated_numeric_comparison);
            bool bool4 = Expression4.ValidationFlag == (true, null);

            Assert.True(bool1 && bool2 && bool3 && bool4);
        }

        [Fact]
        public void ValidationFlagNestedBoolTest()
        {
            string ExpressionString1 = "(bool1 || bool2)";
            string ExpressionString2 = "not (bool1 || bool2)";
            string ExpressionString3 = "not (cat1 == 'A')";
            string ExpressionString4 = "not bool1 || bool2 && not (bool3 || bool4 && bool5)";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);
            MRBooleanExpression Expression4 = new MRBooleanExpression(ExpressionString4);

            bool bool1 = Expression1.ValidationFlag == (true, null);
            bool bool2 = Expression2.ValidationFlag == (false, MRExpression.ValidationError.nested_bool);
            bool bool3 = Expression3.ValidationFlag == (false, MRExpression.ValidationError.nested_bool);
            bool bool4 = Expression4.ValidationFlag == (false, MRExpression.ValidationError.nested_bool);

            Assert.True(bool1 && bool2 && bool3 && bool4);
        }

        [Fact]
        public void ValidationFlagFunctionTest()
        {
            string ExpressionString1 = "bool1 && if (bool2, bool3, bool4)";
            string ExpressionString2 = "if (num1 > 1, bool1, bool2)";
            string ExpressionString3 = "bool1 || bool2";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);

            bool bool1 = Expression1.ValidationFlag == (false, MRExpression.ValidationError.function);
            bool bool2 = Expression2.ValidationFlag == (false, MRExpression.ValidationError.function);
            bool bool3 = Expression3.ValidationFlag == (true, null);

            Assert.True(bool1 && bool2 && bool3);
        }

        [Fact]
        public void ValidationFlagFunctionalRelationshipTest()
        {
            string ExpressionString1 = "num1 > 1";
            string ExpressionString2 = "num1 <= num2";
            string ExpressionString3 = "cat1 == 'A'";
            string ExpressionString4 = "cat1 == cat2";

            MRBooleanExpression Expression1 = new MRBooleanExpression(ExpressionString1);
            MRBooleanExpression Expression2 = new MRBooleanExpression(ExpressionString2);
            MRBooleanExpression Expression3 = new MRBooleanExpression(ExpressionString3);
            MRBooleanExpression Expression4 = new MRBooleanExpression(ExpressionString4);

            bool bool1 = Expression1.ValidationFlag == (true, null);
            bool bool2 = Expression2.ValidationFlag == (false, MRExpression.ValidationError.functional_relationship);
            bool bool3 = Expression3.ValidationFlag == (true, null);
            bool bool4 = Expression4.ValidationFlag == (false, MRExpression.ValidationError.functional_relationship);

            Assert.True(bool1 && bool2 && bool3 && bool4);
        }

        [Fact]
        public void TrueFalseKeywordTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "true && false";

            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            HashSet<string> null_cands = new HashSet<string>();
            bool result = Expression.Evaluate(null, null, null, null);

            Assert.True(result == false);
        }

        [Fact]
        public void NegatedExpressionTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "not (bool1 || bool2)";

            MRBooleanExpression Expression = new MRBooleanExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();
            Fields.Add("bool1", new InputField("bool1", InputSource.candidate, DataType.boolean));
            Fields.Add("bool2", new InputField("bool2", InputSource.donor, DataType.boolean));

            Dictionary<string, bool> cand_bool_dictionary = new Dictionary<string, bool> { { "bool1", false } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(null, null, null, cand_bool_dictionary, null));

            Dictionary<string, bool> don_bool_dictionary = new Dictionary<string, bool> { { "bool2", true } };
            Donor Donor = new Donor("id", new List<string> { "organType" }, new ValueDictionary(null, null, null, don_bool_dictionary, null));

            HashSet<string> null_cands = new HashSet<string>();
            bool result = Expression.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result == false);
        }

        [Fact]
        public void NegativeNumberIntervalsTest()
        {
            MRBooleanExpression expression1 = new MRBooleanExpression("param > -10");
            MRBooleanExpression expression2 = new MRBooleanExpression("-10 <= param");
            MRBooleanExpression expression3 = new MRBooleanExpression("-15 < param && param < -5");

            Interval interval1 = new Interval(Interval.EndTypeEnum.open, -10, double.PositiveInfinity, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.closed, -10, double.PositiveInfinity, Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, -15, -5, Interval.EndTypeEnum.open);

            bool equals1 = expression1.BooleanPairs.Count == 0 && expression1.NumericPairs.ContainsKey("param") && expression1.NumericPairs["param"].IsEqual(interval1);
            bool equals2 = expression2.BooleanPairs.Count == 0 && expression2.NumericPairs.ContainsKey("param") && expression2.NumericPairs["param"].IsEqual(interval2);
            bool equals3 = expression3.BooleanPairs.Count == 0 && expression3.NumericPairs.ContainsKey("param") && expression3.NumericPairs["param"].IsEqual(interval3);

            Assert.True(equals1 && equals2 && equals3);
        }

        // Test inequality parsing with negative primitives
        // issue described in #103
        [Theory]
        [InlineData("10 < 100")]
        [InlineData("10 < -100")]
        [InlineData("-10 < 100")]
        public void NumericInequalityTest(string expstring)
        {
            MRBooleanExpression e = new MRBooleanExpression(expstring);
            e.BooleanPairs.Should().BeEmpty();
        }

        [Fact]
        public void MatchRunPropTierTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('Tier')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            double result = Expression.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result == 4);
        }

        [Fact]
        public void MatchRunPropTierExceptionTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('Tier')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new Screened("fieldname", "fieldexpression");

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            Expression.Invoking(y => y.Evaluate(Donor, Candidate, null, Fields))
                .Should().Throw<ArgumentException>();
        }

        [Fact]
        public void MatchRunPropOfferNumberTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('OfferNumber')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate.MatchRunResults["don_id"] as PotentialRecipient).Rank = 8;

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            double result = Expression.Evaluate(Donor, Candidate, null, Fields);

            Assert.True(result == 8);
        }

        [Fact]
        public void MatchRunPropOfferNumberExceptionTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('OfferNumber')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new Null_Data();

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            Expression.Invoking(y => y.Evaluate(Donor, Candidate, null, Fields))
                .Should().Throw<ArgumentException>();
        }

        [Fact]
        public void MatchRunPropLastOfferNumberTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('LastOfferNumber')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate.MatchRunResults["don_id"] as PotentialRecipient).Rank = 8;
            (Candidate.MatchRunResults["don_id"] as PotentialRecipient).Offered = true;

            Candidate Candidate1 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate1.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate1.MatchRunResults["don_id"] as PotentialRecipient).Rank = 1;
            (Candidate1.MatchRunResults["don_id"] as PotentialRecipient).Offered = true;
            Candidate Candidate2 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate2.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate2.MatchRunResults["don_id"] as PotentialRecipient).Rank = 18;
            (Candidate2.MatchRunResults["don_id"] as PotentialRecipient).Offered = true;
            Candidate Candidate3 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate3.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate3.MatchRunResults["don_id"] as PotentialRecipient).Rank = 7;
            (Candidate3.MatchRunResults["don_id"] as PotentialRecipient).Offered = true;

            List<Candidate> Candidates = new List<Candidate>
            {
                Candidate
                , Candidate1
                , Candidate2
                , Candidate3
            };

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            double result = Expression.Evaluate(Donor, Candidate, Candidates, Fields);

            Assert.True(result == 18);
        }

        [Fact]
        public void MatchRunPropLastOfferNumberExceptionTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('LastOfferNumber')";

            MRNumericExpression Expression = new MRNumericExpression(ExpressionString);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>();

            string[] OrgansNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate.MatchRunResults["don_id"] = new Null_Data();

            Candidate Candidate1 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate1.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate1.MatchRunResults["don_id"] as PotentialRecipient).Rank = 1;
            (Candidate1.MatchRunResults["don_id"] as PotentialRecipient).Offered = false;
            Candidate Candidate2 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate2.MatchRunResults["don_id"] = new Screened("fieldname", "fieldexpression");
            Candidate Candidate3 = new Candidate("cand_id", OrgansNeeded, new ValueDictionary(null, null, null, null, null));
            Candidate3.MatchRunResults["don_id"] = new PotentialRecipient(4, "rulename", "tiername");
            (Candidate3.MatchRunResults["don_id"] as PotentialRecipient).Rank = 7;
            (Candidate3.MatchRunResults["don_id"] as PotentialRecipient).Offered = false;

            List<Candidate> Candidates = new List<Candidate>
            {
                Candidate
                , Candidate1
                , Candidate2
                , Candidate3
            };

            Donor Donor = new Donor("don_id", new List<string> { "organType" }, new ValueDictionary(null, null, null, null, null));

            Expression.Invoking(y => y.Evaluate(Donor, Candidate, Candidates, Fields))
                .Should().Throw<ArgumentException>();
        }

        [Fact]
        public void MatchRunPropWrongArgumentExceptionTest()
        {
            MRFunction.CandDonValues.Clear();

            string ExpressionString = "MatchRunProp('Number')";

            ExpressionString.Invoking(y => new MRNumericExpression(y))
                .Should().Throw<ArgumentException>();
        }
    }
}
