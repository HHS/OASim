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

            Assert.True(expressions.Count == 1 && expressions.ElementAt(0).Equals(expression));
        }

        [Fact]
        public void ExpressionWithOnlyOrsTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' || b == '2' || c == '3'");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("a == '1'")
                , new MRBooleanExpression("b == '2'")
                , new MRBooleanExpression("c == '3'")
            };

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }

        [Fact]
        public void LongExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("(a == '1' || b == '2') && c == '3' || d == '4' || e == '5' && f == '6' && (g == '7' || h == '8' || i == '9') || j == '10'");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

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

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }

        [Fact]
        public void LongAndNestedExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' || b == '2' || (c == '3' || d == '4') && e == '5' && (f == '6' || g == '7' || h == '8' && i == '9' || j == '10' && (k == '11' || l == '12'))");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();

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

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }

        [Fact]
        public void LongerAndMoreNestedExpressionTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("a == '1' && (b == '2' || c == '3' || d == '4' && (e == '5' || f == '6' && (g == '7' || h == '8')) && i == '9' || j == '10' || (k == '11' || l == '12') && m == '13') || n == '14' || o == '15' && (p == '16' || q == '17' && (r == '18' || s == '19' && (t == '20' || u == '21' || v == '22' && (w == '23' || x == '24' || y == '25' && z == '26'))))");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            List<string> strings = new List<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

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

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }

        [Fact]
        public void ExpressionWithComplicatedBoolsTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("not (bool1 || bool2)");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            List<string> strings = new List<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("not bool1")
                , new MRBooleanExpression("not bool2")
            };

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }

        [Fact]
        public void ExpressionWithFunctionsTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("if (a > 1, b, c) && d > 2 || Asin(e) > 3");

            HashSet<MRBooleanExpression> expressions = expression.GetExpressionsSplitByOrs();
            HashSet<string> strings = new HashSet<string>(expressions.Select(x => x.ParserExpression.ParsedExpression.ToString()));

            HashSet<MRBooleanExpression> expressions_shouldequal = new HashSet<MRBooleanExpression>
            {
                new MRBooleanExpression("Asin(e) > 3")
                , new MRBooleanExpression("if (a > 1, b, c) && d > 2")
            };

            bool countequals = expressions.Count == expressions_shouldequal.Count;
            bool contentequals = true;

            foreach (MRBooleanExpression exp in expressions)
            {
                bool hasmatch = false;
                foreach (MRBooleanExpression exp_shouldequals in expressions_shouldequal)
                {
                    if (exp.Equals(exp_shouldequals))
                        hasmatch = true;
                }
                if (!hasmatch)
                {
                    contentequals = false;
                    break;
                }
            }

            Assert.True(countequals && contentequals);
        }
    }
}
