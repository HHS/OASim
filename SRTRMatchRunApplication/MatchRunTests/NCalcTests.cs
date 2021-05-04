using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using FluentAssertions;
using NCalc;

namespace MatchRunTests
{
    // Test and document the functionality of CoreCLR-NCalc
    public class NCalcTests
    {
        #region Test syntax rules for parameter identifiers

        // Verify valid parameter identifiers
        [Theory]
        [InlineData("test")]
        [InlineData("test1")]
        [InlineData("test1test")]
        [InlineData("test_")]
        [InlineData("test_test")]
        [InlineData("_test")]
        public void ParameterValidIDTest(string id)
        {
            Expression e = new Expression(id);
            e.Invoking(y => y.Evaluate())
                .Should().Throw<ArgumentException>()
                .WithMessage($"Parameter was not defined (Parameter '{id}')");
            
        }

        // Verify invalid parameter identifiers
        [Theory]
        [InlineData("1test")]
        [InlineData("test 1")]
        [InlineData("test:test")]
        [InlineData("test.test")]
        public void ParameterInvalidIDTest(string id)
        {
            Expression e = new Expression(id);
            e.Invoking(y => y.Evaluate())
                .Should().Throw<EvaluationException>();
            
        }

        // Verify that parameter subsitution is case sensitive
        [Fact]
        public void ParameterIDCaseTest()
        {
            Expression e = new Expression("test + Test + TEST");
            e.Parameters["test"] = 1;
            e.Invoking(y => y.Evaluate())
                .Should().Throw<ArgumentException>()
                .WithMessage("Parameter was not defined (Parameter 'Test')");
        }

        // Verify that identifiers can share names with built-in functions
        [Fact]
        public void ParameterIDFunctionTest()
        {
            Expression e = new Expression("Abs + 5");
            e.Parameters["Abs"] = 4;
            e.Evaluate().Should().Be(4 + 5);
        }

        // Verify that identifiers cannot share names with operators and Boolean values
        [Theory]
        [InlineData("and")]
        [InlineData("or")]
        [InlineData("not")]
        public void ParameterIDOperatorTest(string id)
        {
            Expression e = new Expression(id);
            e.Parameters[id] = 5;
            e.Invoking(y => y.Evaluate())
                .Should().Throw<EvaluationException>();
        }

        [Theory]
        [InlineData("true")]
        [InlineData("false")]
        public void ParameterIDBooleanTest(string id)
        {
            Expression e = new Expression($"{id} + 4");
            e.Parameters[id] = 5;
            e.Invoking(y => y.Evaluate())
                .Should().Throw<InvalidOperationException>()
                .WithMessage("Operator '+' can't be applied to operands of types 'bool' and 'byte'");
        }
        #endregion

        #region Test general functionality of NCalc built-in math functions
        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void AbsTest(double input)
        {
            Expression e = new Expression("Abs(input)");
            e.Parameters["input"] = input;
            e.Evaluate().Should().Be(Math.Abs(input));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void AcosTest(double input1)
        {
            Expression e = new Expression("Acos(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Acos(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void AsinTest(double input1)
        {
            Expression e = new Expression("Asin(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Asin(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void AtanTest(double input1)
        {
            Expression e = new Expression("Atan(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Atan(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5.5)]
        [InlineData(0.1)]
        public void CeilingTest(double input1)
        {
            Expression e = new Expression("Ceiling(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Ceiling(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void CosTest(double input1)
        {
            Expression e = new Expression("Cos(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Cos(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void ExpTest(double input1)
        {
            Expression e = new Expression("Exp(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Exp(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5.1)]
        [InlineData(0.1)]
        public void FloorTest(double input1)
        {
            Expression e = new Expression("Floor(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Floor(input1));
        }

        [Theory]
        [InlineData(5,2)]
        [InlineData(0,2)]
        [InlineData(2,0)]
        public void IEEERemainderTest(double input1, double input2)
        {
            Expression e = new Expression("IEEERemainder(input1, input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.IEEERemainder(input1, input2));
        }

        [Theory]
        [InlineData(5,10)]
        [InlineData(5,5)]
        [InlineData(-5,10)]
        [InlineData(0,10)]
        [InlineData(4,Math.E)]
        public void LogTest(double input1, double input2)
        {
            Expression e = new Expression("Log(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Log(input1, input2));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(0)]
        [InlineData(-1)]
        public void Log10Test(double input1)
        {
            Expression e = new Expression("Log10(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Log10(input1));
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.1,5)]
        [InlineData(5,5.1)]
        [InlineData(0,0)]
        public void MaxTest(double input1, double input2)
        {
            Expression e = new Expression("Max(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Max(input1,input2));
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(4.9,5)]
        [InlineData(5,4.9)]
        [InlineData(0,0)]
        public void MinTest(double input1, double input2)
        {
            Expression e = new Expression("Min(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Min(input1, input2));
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5,0)]
        [InlineData(0,4)]
        [InlineData(0,-1)]
        public void PowTest(double input1, double input2)
        {
            Expression e = new Expression("Pow(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Pow(input1, input2));
        }

        [Theory]
        [InlineData(5.159,2)]
        [InlineData(5.159,1)]
        [InlineData(-5.159,1)]
        [InlineData(-5.5,0)]
        [InlineData(5.5,0)]
        public void RoundTest(double input1, int input2)
        {
            Expression e = new Expression("Round(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Round(input1,input2));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void SignTest(double input1)
        {
            Expression e = new Expression("Sign(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Sign(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void SinTest(double input1)
        {
            Expression e = new Expression("Sin(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Sin(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void SqrtTest(double input1)
        {
            Expression e = new Expression("Sqrt(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Sqrt(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(-5)]
        [InlineData(0)]
        public void TanTest(double input1)
        {
            Expression e = new Expression("Tan(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Tan(input1));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(5.5)]
        [InlineData(5.9)]
        [InlineData(0)]
        [InlineData(-1.1)]
        [InlineData(-1.9)]
        public void TruncateTest(double input1)
        {
            Expression e = new Expression("Truncate(input1)");
            e.Parameters["input1"] = input1;
            e.Evaluate().Should().Be(Math.Truncate(input1));
        }
        #endregion

        #region Test general functionality of NCalc built-in logical functions
        [Fact]
        public void IfTest()
        {
            Expression e = new Expression("if(true,'value is true','value is false')");
            e.Evaluate().Should().Be("value is true");
        }

        [Fact]
        public void InTest()
        {
            Expression e1 = new Expression("in('a', 'a', 'b', 'c')");
            Expression e2 = new Expression("in('a', 'b', 'c', 'd')");

            Assert.True(Convert.ToBoolean(e1.Evaluate()) && !Convert.ToBoolean(e2.Evaluate()));
        }
        #endregion

        #region Test general functionality of NCalc math operators
        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void AdditionTest(double input1, double input2)
        {
            Expression e = new Expression("input1 + input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 + input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void SubtractionTest(double input1, double input2)
        {
            Expression e = new Expression("input1 - input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 - input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void MultiplicationTest(double input1, double input2)
        {
            Expression e = new Expression("input1 * input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 * input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void DivisionTest(double input1, double input2)
        {
            Expression e = new Expression("input1 / input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 / input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void ModuloTest(double input1, double input2)
        {
            Expression e = new Expression("input1 % input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 % input2);
        }

        [Theory]
        [InlineData(5,4,3)]
        public void GroupingTest(double input1, double input2, double input3)
        {
            Expression e = new Expression("input1 * (input2 + input3)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Parameters["input3"] = input3;
            e.Evaluate().Should().Be(input1 * (input2 + input3));
        }
        #endregion

        #region Test general functionality of NCalc comparison operators
        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void EqualsSingleTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 = input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 == input2);
        }

        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void EqualsDoubleTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 == input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 == input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void LessThanTest(double input1, double input2)
        {
            Expression e = new Expression("input1 < input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 < input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void LessThanEqualTest(double input1, double input2)
        {
            Expression e = new Expression("input1 <= input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 <= input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void GreaterThanTest(double input1, double input2)
        {
            Expression e = new Expression("input1 > input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 > input2);
        }

        [Theory]
        [InlineData(5,4)]
        [InlineData(5.5,4.4)]
        [InlineData(5.5,4)]
        [InlineData(4,5.5)]
        [InlineData(0,0)]
        [InlineData(10,-11)]
        public void GreaterThanEqualTest(double input1, double input2)
        {
            Expression e = new Expression("input1 >= input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 >= input2);
        }

        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void AndKeywordTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 and input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 && input2);
        }

        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void AndOperatorTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 && input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 && input2);
        }

        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void OrKeywordTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 or input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 || input2);
        }

        [Theory]
        [InlineData(true,true)]
        [InlineData(true,false)]
        [InlineData(false,true)]
        [InlineData(false,false)]
        public void OrOperatorTest(bool input1, bool input2)
        {
            Expression e = new Expression("input1 || input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(input1 || input2);
        }
        #endregion

        #region Test general functionality of NCalc logical negation operators
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void NegationKeywordTest(bool input)
        {
            Expression e = new Expression("not input");
            e.Parameters["input"] = input;
            e.Evaluate().Should().Be(!input);
        }
        
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void NegationOperatorTest(bool input)
        {
            Expression e = new Expression("!input");
            e.Parameters["input"] = input;
            e.Evaluate().Should().Be(!input);
        }
        #endregion
        #region Test specific bugs and behaviors
        // Test ability of Min() to handle mixed integer and floating point types
        // fails on CoreCLR-NCalc 2.2.51 because of a truncation bug (first noticed in #66)
        // bug should be fixed by https://github.com/sklose/NCalc2/pull/32
        [Theory]
        [InlineData(5,4.9)]
        [InlineData(5,5.1)]
        public void MinTruncateTest(int input1, double input2)
        {
            Expression e = new Expression("Min(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Min(input1, input2));
        }

        // Test ability of Max() to handle mixed integer and floating point types
        // fails on CoreCLR-NCalc 2.2.51 as above
        [Theory]
        [InlineData(5,4.9)]
        [InlineData(5,5.1)]
        public void MaxTruncateTest(int input1, double input2)
        {
            Expression e = new Expression("Max(input1,input2)");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            e.Evaluate().Should().Be(Math.Max(input1, input2));
        }

        // Confirm that default behavior of Round() is to round terminal 5s toward even
        [Theory]
        [InlineData(5.5,6)]
        [InlineData(4.5,4)]
        public void RoundDirectionTest(double input, double output)
        {
            Expression e = new Expression("Round(input,0)");
            e.Parameters["input"] = input;
            e.Evaluate().Should().Be(output);
        }

        // Confirm that % follows the convention sign of result should always match sign of first argument
        [Theory]
        [InlineData(5,4)]
        [InlineData(5,-4)]
        [InlineData(-5,4)]
        [InlineData(-5,-4)]
        public void ModuloSignTest(double input1, double input2)
        {
            Expression e = new Expression("input1 % input2");
            e.Parameters["input1"] = input1;
            e.Parameters["input2"] = input2;
            Math.Sign((double) e.Evaluate()).Should().Be(Math.Sign(input1));
        }
        #endregion

    }
}
