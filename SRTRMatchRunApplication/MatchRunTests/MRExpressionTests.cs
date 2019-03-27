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
            string param1 = "param1";
            string param2 = "param2";
            string param3 = "param3";
            string param4 = "param4";
            
            FieldClasses.DataSource_EnumValues DonorSource = FieldClasses.DataSource_EnumValues.donor;
            FieldClasses.NumericField DonorNumField = new FieldClasses.NumericField(param1, DonorSource);
            FieldClasses.CategoricalField DonorCatField = new FieldClasses.CategoricalField(param2, DonorSource);

            FieldClasses.DataSource_EnumValues CandSource = FieldClasses.DataSource_EnumValues.candidate;
            FieldClasses.NumericField CandNumField = new FieldClasses.NumericField(param3, CandSource);
            FieldClasses.CategoricalField CandCatField = new FieldClasses.CategoricalField(param4, CandSource);

            Dictionary<FieldClasses.NumericField, double> DonorNumDictionary = new Dictionary<FieldClasses.NumericField, double>
            {
                { DonorNumField , 10 }
            };
            Dictionary<FieldClasses.CategoricalField, string> DonorCatDictionary = new Dictionary<FieldClasses.CategoricalField, string>
            {
                { DonorCatField, "A" }
            };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organType", DonorNumDictionary, DonorCatDictionary);

            Dictionary<FieldClasses.NumericField, double> CandNumDictionary = new Dictionary<FieldClasses.NumericField, double>
            {
                { CandNumField , 10 }
            };
            Dictionary<FieldClasses.CategoricalField, string> CandCatDictionary = new Dictionary<FieldClasses.CategoricalField, string>
            {
                { CandCatField, "A" }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, CandNumDictionary, CandCatDictionary);

            MRBooleanExpression BoolExp = new MRBooleanExpression("param1 > 15 && param2 == 'A' && param3 < 100 && param4 == 'B'");
            
            bool result = BoolExp.Evaluate(Donor, Candidate);

            Assert.False(result);
        }

        [Fact]
        public void EvaluateMethodNumericTest()
        {
            string param1 = "param1";
            string param2 = "param2";
            string param3 = "param3";
            string param4 = "param4";

            FieldClasses.DataSource_EnumValues DonorSource = FieldClasses.DataSource_EnumValues.donor;
            FieldClasses.NumericField DonorNumField1 = new FieldClasses.NumericField(param1, DonorSource);
            FieldClasses.NumericField DonorNumField2 = new FieldClasses.NumericField(param2, DonorSource);

            FieldClasses.DataSource_EnumValues CandSource = FieldClasses.DataSource_EnumValues.candidate;
            FieldClasses.NumericField CandNumField1 = new FieldClasses.NumericField(param3, CandSource);
            FieldClasses.NumericField CandNumField2 = new FieldClasses.NumericField(param4, CandSource);

            Dictionary<FieldClasses.NumericField, double> DonorNumDictionary = new Dictionary<FieldClasses.NumericField, double>
            {
                { DonorNumField1 , 10 }
                , { DonorNumField2, 20 }
            };
            DataClasses.DonorClass Donor = new DataClasses.DonorClass("id", "organType", DonorNumDictionary, null);

            Dictionary<FieldClasses.NumericField, double> CandNumDictionary = new Dictionary<FieldClasses.NumericField, double>
            {
                { CandNumField1 , 1 }
                , { CandNumField2, 2 }
            };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            DataClasses.CandidateClass Candidate = new DataClasses.CandidateClass("id", organsNeeded, CandNumDictionary, null);

            MRNumericExpression BoolExp = new MRNumericExpression("param1 + 15 - param2 * 1 + param3 / 1 - param4 + 1");

            double result = BoolExp.Evaluate(Donor, Candidate);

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

            Assert.Equal(Parameters, Expression.FieldNameList);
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

            Dictionary<string, string> NumericPairs = new Dictionary<string, string>
            {
                { "age", "( 5 , inf )" }
                , { "height", "[ 2 , 12 )"}
            };

            NumericPairs.Should().BeEquivalentTo(Expression.NumericPairs);
        }
    }
}
