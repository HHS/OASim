using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using System.Linq;

namespace MatchRunTests
{
    public class OrSplitterTests
    {
        private readonly ITestOutputHelper output;

        public OrSplitterTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void ExpressionWithOnlyAndsTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' && b == '2' && c == '3'");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            //HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
            //string saved_string = "";
            //MRBooleanExpression.temp_OrSplitter(expression, ref expressions, ref saved_string);

            Assert.True(expressions.Count == 1 && expressions.ElementAt(0).Equals(expression));
        }

        [Fact]
        public void ExpressionWithOnlyOrsTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' || b == '2' || c == '3'");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            //HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
            //string saved_string = "";
            //MRBooleanExpression.temp_OrSplitter(expression, ref expressions, ref saved_string);

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a == '1'")
                , new MRBooleanExpression("b == '2'")
                , new MRBooleanExpression("c == '3'")
            };

            //Assert.True(expressions.SetEquals(expressions_shouldequal));
            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact]
        public void LongExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("(a == '1' || b == '2') && c == '3' || d == '4' || e == '5' && f == '6' && (g == '7' || h == '8' || i == '9') || j == '10'");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            //HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
            //string saved_string = "";
            //MRBooleanExpression.temp_OrSplitter(expression, ref expressions, ref saved_string);

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a == '1' && c == '3'")
                , new MRBooleanExpression("b == '2' && c == '3'")
                , new MRBooleanExpression("d == '4'")
                , new MRBooleanExpression("e == '5' && f == '6' && g == '7'")
                , new MRBooleanExpression("e == '5' && f == '6' && h == '8'")
                , new MRBooleanExpression("e == '5' && f == '6' && i == '9'")
                , new MRBooleanExpression("j == '10'")
            };

            //Assert.True(expressions.SetEquals(expressions_shouldequal));
            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact]
        public void LongAndNestedExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' || b == '2' || (c == '3' || d == '4') && e == '5' && (f == '6' || g == '7' || h == '8' && i == '9' || j == '10' && (k == '11' || l == '12'))");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            //HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
            //string saved_string = "";
            //MRBooleanExpression.temp_OrSplitter(expression, ref expressions, ref saved_string);

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a == '1'")
                , new MRBooleanExpression("b == '2'")
                , new MRBooleanExpression("c == '3' && e == '5' && f == '6'")
                , new MRBooleanExpression("c == '3' && e == '5' && g == '7'")
                , new MRBooleanExpression("c == '3' && e == '5' && h == '8' && i == '9'")
                , new MRBooleanExpression("c == '3' && e == '5' && j == '10' && k == '11'")
                , new MRBooleanExpression("c == '3' && e == '5' && j == '10' && l == '12'")
                , new MRBooleanExpression("d == '4' && e == '5' && f == '6'")
                , new MRBooleanExpression("d == '4' && e == '5' && g == '7'")
                , new MRBooleanExpression("d == '4' && e == '5' && h == '8' && i == '9'")
                , new MRBooleanExpression("d == '4' && e == '5' && j == '10' && k == '11'")
                , new MRBooleanExpression("d == '4' && e == '5' && j == '10' && l == '12'")
            };

            //Assert.True(expressions.SetEquals(expressions_shouldequal));
            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact]
        public void LongerAndMoreNestedExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' && (b == '2' || c == '3' || d == '4' && (e == '5' || f == '6' && (g == '7' || h == '8')) && i == '9' || j == '10' || (k == '11' || l == '12') && m == '13') || n == '14' || o == '15' && (p == '16' || q == '17' && (r == '18' || s == '19' && (t == '20' || u == '21' || v == '22' && (w == '23' || x == '24' || y == '25' && z == '26'))))");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            List<string> strings = new List<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

            //HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
            //string saved_string = "";
            //MRBooleanExpression.temp_OrSplitter(expression, ref expressions, ref saved_string);

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a == '1' && b == '2'")
                , new MRBooleanExpression("a == '1' && c == '3'")
                , new MRBooleanExpression("a == '1' && d == '4' && e == '5' && i == '9'")
                , new MRBooleanExpression("a == '1' && d == '4' && f == '6' && g == '7' && i == '9'")
                , new MRBooleanExpression("a == '1' && d == '4' && f == '6' && h == '8' && i == '9'")
                , new MRBooleanExpression("a == '1' && j == '10'")
                , new MRBooleanExpression("a == '1' && k == '11' && m == '13'")
                , new MRBooleanExpression("a == '1' && l == '12' && m == '13'")
                , new MRBooleanExpression("n == '14'")
                , new MRBooleanExpression("o == '15' && p == '16'")
                , new MRBooleanExpression("o == '15' && q == '17' && r == '18'")
                , new MRBooleanExpression("o == '15' && q == '17' && s == '19' && t == '20'")
                , new MRBooleanExpression("o == '15' && q == '17' && s == '19' && u == '21'")
                , new MRBooleanExpression("o == '15' && q == '17' && s == '19' && v == '22' && w == '23'")
                , new MRBooleanExpression("o == '15' && q == '17' && s == '19' && v == '22' && x == '24'")
                , new MRBooleanExpression("o == '15' && q == '17' && s == '19' && v == '22' && y == '25' && z == '26'")
            };

            //Assert.True(expressions.SetEquals(expressions_shouldequal));
            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact] 
        public void Test1()
        {
            MRBooleanExpression expression1 = new MRBooleanExpression("param1");
            MRBooleanExpression expression2 = new MRBooleanExpression("if (bool1, num1, num2)");
            MRBooleanExpression expression3 = new MRBooleanExpression("a || b");

            HashSet<MRBooleanExpression> expressions1 = expression1.GetExpressionsSplitByOrs();
            HashSet<MRBooleanExpression> expressions2 = expression2.GetExpressionsSplitByOrs();
            HashSet<MRBooleanExpression> expressions3 = expression3.GetExpressionsSplitByOrs();

            HashSet<MRBooleanExpression> expressions1_shouldequal = new HashSet<MRBooleanExpression> { new MRBooleanExpression("param1") };
            HashSet<MRBooleanExpression> expressions2_shouldequal = new HashSet<MRBooleanExpression> { new MRBooleanExpression("if (bool1, num1, num2)") };
            HashSet<MRBooleanExpression> expressions3_shouldequal = new HashSet<MRBooleanExpression> { new MRBooleanExpression("a"), new MRBooleanExpression("b") };

            Assert.True(CountAndContentEquals(expressions1, expressions1_shouldequal) && CountAndContentEquals(expressions2, expressions2_shouldequal) && CountAndContentEquals(expressions3, expressions3_shouldequal));
        }

        [Fact]
        public void Test2()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a && (b || c)");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression> { new MRBooleanExpression("a && b"), new MRBooleanExpression("a && c") };

            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact] 
        public void Test3()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a && (b || c) && d");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression> { new MRBooleanExpression("a && b && d"), new MRBooleanExpression("a && c && d") };

            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact]
        public void Test4()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a && b && (c || d)");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            List<string> strings = new List<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a && b && c")
                , new MRBooleanExpression("a && b && d")
            };

            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }

        [Fact]
        public void Test5()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a && (b || c) && (d || e)");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            List<string> strings = new List<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a && b && d")
                , new MRBooleanExpression("a && b && e")
                , new MRBooleanExpression("a && c && d")
                , new MRBooleanExpression("a && c && e")
            };

            Assert.True(CountAndContentEquals(expressions, expressions_shouldequal));
        }


        public bool CountAndContentEquals(HashSet<MRBooleanExpression> exps1, HashSet<MRBooleanExpression> exps2)
        {
            if (exps1.Count != exps2.Count) return false;

            foreach (MRBooleanExpression exp1 in exps1)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp2 in exps2)
                {
                    if (exp1.Equals(exp2))
                    {
                        hasmatch = true;
                    }
                }
                if (!hasmatch) return false;
            }

            return true;
        }
    }
}
