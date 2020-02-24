using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;

namespace MatchRunTests
{
    public class IntervalClassTests
    {
        private readonly ITestOutputHelper output;

        public IntervalClassTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void SortingTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, 1, 3, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, 1, 3, Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, 1, 4, Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.open, 1, 4, Interval.EndTypeEnum.open);
            Interval interval5 = new Interval(Interval.EndTypeEnum.closed, "x", "a", Interval.EndTypeEnum.closed);
            Interval interval6 = new Interval(Interval.EndTypeEnum.closed, "x", 1056, Interval.EndTypeEnum.closed);
            Interval interval7 = new Interval(Interval.EndTypeEnum.open, 8, "x", Interval.EndTypeEnum.open);
            Interval interval8 = new Interval(Interval.EndTypeEnum.open, 8, "X", Interval.EndTypeEnum.open);

            List<Interval> intervals = new List<Interval> { interval1, interval2, interval3, interval4, interval5, interval6, interval7, interval8 };
            intervals.Sort();

            Assert.True(intervals[0].IsEqual(interval2)
                && intervals[1].IsEqual(interval4)
                && intervals[2].IsEqual(interval3)
                && intervals[3].IsEqual(interval7)
                && intervals[4].IsEqual(interval8)
                && intervals[5].IsEqual(interval1)
                && intervals[6].IsEqual(interval6)
                && intervals[7].IsEqual(interval5));
        }

        [Fact]
        public void ContainsTest()
        {
            Interval interval = new Interval(Interval.EndTypeEnum.closed, 1, 3, Interval.EndTypeEnum.open);

            Assert.True(interval.Contains(1) && interval.Contains(2.5) && !interval.Contains(3));
        }

        [Fact]
        public void IsEqualSingleIntervalTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, 10, 15, Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.closed, 10, 15, Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.closed, 10, 15, Interval.EndTypeEnum.open);

            Assert.True(interval1.IsEqual(interval2) && !interval1.IsEqual(interval3));
        }

        [Fact]
        public void IsEqualTwoListsTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, 20, 22, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 300, 305, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 100, 150, Interval.EndTypeEnum.closed)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, 100, 150, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 300, 305, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 20, 22, Interval.EndTypeEnum.open)
            };

            Assert.True(Interval.IsEqual(intervals1, intervals2));
        }

        [Fact]
        public void IsEqualOneListTest()
        {
            List<Interval> intervals = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, 2, 2, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 2, 2, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 2, 2, Interval.EndTypeEnum.closed)
            };

            Assert.True(Interval.IsEqual(intervals));
        }

        [Fact]
        public void IsDisjointTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, -99, Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, -99, 100, Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.closed, -333, 333, Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.closed, -100, -100, Interval.EndTypeEnum.closed);

            Assert.True(interval1.IsDisjoint(interval2) && !interval1.IsDisjoint(interval3) && !interval1.IsDisjoint(interval4) && !interval2.IsDisjoint(interval3));
        }

        [Fact]
        public void AllAreDisjointTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, -1, 2, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 4, 5, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 9, double.PositiveInfinity, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, 1, 3, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 2, 4, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 10, 11, Interval.EndTypeEnum.closed)
            };

            Assert.True(Interval.AllAreDisjoint(intervals1) && !Interval.AllAreDisjoint(intervals2));
        }

        [Fact]
        public void AnyAreDisjointTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, -1, 2, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 4, 5, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 9, double.PositiveInfinity, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, 1, 3, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 2, 4, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 10, 11, Interval.EndTypeEnum.closed)
            };

            Assert.True(Interval.AnyAreDisjoint(intervals1) && Interval.AnyAreDisjoint(intervals2));
        }

        [Fact]
        public void UnionTest()
        {
            List<Interval> intervals = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open)
            };

            List<Interval> should_equal_intervals = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 260, Interval.EndTypeEnum.open)
            };

            List<Interval> union_intervals = Interval.Union(intervals);
            bool equals = Interval.IsEqual(union_intervals, should_equal_intervals);

            Assert.True(equals);
        }

        [Fact]
        public void UnionIsCommutativeTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {

                new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open)
            };

            Assert.True(Interval.IsEqual(Interval.Union(intervals1), Interval.Union(intervals2)));
        }

        [Fact]
        public void IsUnionCompleteTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, -222.2, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 20, 50, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 36.889595, double.PositiveInfinity, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, -30000, 20, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 11, double.PositiveInfinity, Interval.EndTypeEnum.open)
            };

            Assert.True(Interval.IsComplete(Interval.Union(intervals1)) && !Interval.IsComplete(Interval.Union(intervals2)));
        }

        [Fact]
        public void EmptyIntersectTest()
        {
            List<Interval> intervals1 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, -11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 2, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 3, 260, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
            };

            int count1 = Interval.Intersect(intervals1).Count;
            int count2 = Interval.Intersect(intervals2).Count;
            Interval interval1 = Interval.Intersect(intervals1)[0];
            Interval interval2 = Interval.Intersect(intervals2)[0];

            Assert.True(count1 == 1 && interval1.IsEmpty() && count2 == 1 && interval2.IsEmpty());
        }

        [Fact]
        public void NonEmptyIntersectTest()
        {
            List<Interval> intervals = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 100, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 10, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 12, 260, Interval.EndTypeEnum.open)
            };

            Interval should_equal_interval = new Interval(Interval.EndTypeEnum.closed, 12, 13, Interval.EndTypeEnum.open);

            Assert.True(Interval.Intersect(intervals)[0].IsEqual(should_equal_interval));
        }

        [Fact]
        public void IsEmptyTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", "x", Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "x", 3, Interval.EndTypeEnum.open);

            bool empty1 = interval1.IsEmpty();
            bool empty2 = interval2.IsEmpty();
            bool empty3 = interval3.IsEmpty();

            Assert.True(empty1 && empty2 && !empty3);
        }

        [Fact]
        public void ContainsStringTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, "x", 1, Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.closed, "x", double.PositiveInfinity, Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, 1, "x", Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.open, -1003, "x", Interval.EndTypeEnum.open);

            Assert.True(!interval1.Contains("x") && interval2.Contains("x") && interval3.Contains("x") && !interval4.Contains("x"));
        }

        [Fact]
        public void ContainsOnlyOneNumberTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, "x", "x", Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.closed, "x", "x", Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "x", "x", Interval.EndTypeEnum.open);
            Interval interval4 = new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.closed);
            Interval interval5 = new Interval(Interval.EndTypeEnum.open, 3, "x", Interval.EndTypeEnum.closed);

            Assert.True(interval1.ContainsOnlyOneNumber() && interval2.ContainsOnlyOneNumber() && !interval3.ContainsOnlyOneNumber() && interval4.ContainsOnlyOneNumber() && !interval5.ContainsOnlyOneNumber());
        }

        [Fact]
        public void IsEqualWithStringsTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "y", "x", Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval5 = new Interval(Interval.EndTypeEnum.closed, "x", 3, Interval.EndTypeEnum.open);
            Interval interval6 = new Interval(Interval.EndTypeEnum.closed, "x", 3, Interval.EndTypeEnum.open);
            Interval interval7 = new Interval(Interval.EndTypeEnum.closed, 3, "x", Interval.EndTypeEnum.open);

            bool equals12 = interval1.IsEqual(interval2);
            bool equals13 = interval1.IsEqual(interval3);
            bool equals14 = interval1.IsEqual(interval4);
            bool equals56 = interval5.IsEqual(interval6);
            bool equals57 = interval5.IsEqual(interval7);

            Assert.True(equals12 && !equals13 && !equals14 && equals56 && !equals57);
        }

        [Fact]
        public void IsDisjointWithStringsTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, "x", 3, Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, 3, 5, Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "x", 4, Interval.EndTypeEnum.open);
            Interval interval4 = new Interval(Interval.EndTypeEnum.closed, 1, "x", Interval.EndTypeEnum.closed);
            Interval interval5 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.open);
            Interval interval6 = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.open);
            Interval interval7 = new Interval(Interval.EndTypeEnum.closed, 3, 5, Interval.EndTypeEnum.closed);
            Interval interval8 = new Interval(Interval.EndTypeEnum.open, "x", 3, Interval.EndTypeEnum.open);
            Interval interval9 = new Interval(Interval.EndTypeEnum.closed, 4, "y", Interval.EndTypeEnum.open);
            Interval interval10 = new Interval(Interval.EndTypeEnum.open, "y", 3, Interval.EndTypeEnum.closed);

            bool disjoint12 = interval1.IsDisjoint(interval2);
            bool disjoint13 = interval1.IsDisjoint(interval3);
            bool disjoint17 = interval1.IsDisjoint(interval7);
            bool disjoint23 = interval2.IsDisjoint(interval3);
            bool disjoint34 = interval3.IsDisjoint(interval4);
            bool disjoint56 = interval5.IsDisjoint(interval6);
            bool disjoint89 = interval8.IsDisjoint(interval9);
            bool disjoint810 = interval8.IsDisjoint(interval10);

            Assert.True(disjoint12 && !disjoint13 && !disjoint17 && !disjoint23 && disjoint34 && !disjoint56 && disjoint89 && !disjoint810);
        }

        [Fact]
        public void IsCompleteWithStringsTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, "x", double.PositiveInfinity, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, "x", Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, double.PositiveInfinity, Interval.EndTypeEnum.open);

            Assert.True(!interval1.IsComplete() && !interval2.IsComplete() && !interval3.IsComplete() && interval4.IsComplete());
        }

        [Fact]
        public void UnionWithStringsExceptionTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, 1, "x", Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, 0, 10, Interval.EndTypeEnum.closed);

            List<Interval> intervals = new List<Interval> { interval1, interval2 };

            Action taking_union = () => Interval.Union(intervals);
            Exception ex = Record.Exception(taking_union);

            Assert.NotNull(ex);
        }

        [Fact]
        public void UnionWithTwoVariablesTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.closed, "x", 3, Interval.EndTypeEnum.open);
            Interval interval5 = new Interval(Interval.EndTypeEnum.closed, 3, "y", Interval.EndTypeEnum.closed);

            List<Interval> intervals1 = new List<Interval> { interval1, interval2, interval3 };
            List<Interval> intervals2 = new List<Interval> { interval4, interval5 };

            List<Interval> union_intervals1 = Interval.Union(intervals1);
            List<Interval> union_intervals2 = Interval.Union(intervals2);

            Interval should_equal_interval = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.closed);

            Assert.True(union_intervals1.Count == 1 && union_intervals1[0].IsEqual(should_equal_interval) && union_intervals2.Count == 1 && union_intervals2[0].IsEqual(should_equal_interval));
        }

        [Fact]
        public void UnionWithOneVariableTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.open, "x", 1, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", 3, Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.closed, -1, "x", Interval.EndTypeEnum.open);
            Interval interval4 = new Interval(Interval.EndTypeEnum.closed, "x", "x", Interval.EndTypeEnum.closed);

            List<Interval> intervals = new List<Interval> { interval1, interval2, interval3, interval4 };

            List<Interval> union_intervals = Interval.Union(intervals);

            Interval should_equal_interval = new Interval(Interval.EndTypeEnum.closed, -1, 3, Interval.EndTypeEnum.closed);

            Assert.True(union_intervals.Count == 1 && union_intervals[0].IsEqual(should_equal_interval));
        }

        [Fact]
        public void IntersectWithStringsExceptionTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, 1, "x", Interval.EndTypeEnum.closed);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.closed);

            List<Interval> intervals = new List<Interval> { interval1, interval2 };

            Action taking_intersection = () => Interval.Intersect(intervals);
            Exception ex = Record.Exception(taking_intersection);

            Assert.NotNull(ex);
        }

        [Fact]
        public void IntersectWithTwoVariablesTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, "x", "y", Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.open);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.closed);
            Interval interval4 = new Interval(Interval.EndTypeEnum.open, "x", 3, Interval.EndTypeEnum.closed);
            Interval interval5 = new Interval(Interval.EndTypeEnum.closed, 3, "y", Interval.EndTypeEnum.closed);

            List<Interval> intervals1 = new List<Interval> { interval1, interval2, interval3 };
            List<Interval> intervals2 = new List<Interval> { interval4, interval5 };

            List<Interval> intersection_intervals1 = Interval.Intersect(intervals1);
            List<Interval> intersection_intervals2 = Interval.Intersect(intervals2);

            Interval should_equal_interval1 = new Interval(Interval.EndTypeEnum.open, "x", "y", Interval.EndTypeEnum.open);
            Interval should_equal_interval2 = new Interval(Interval.EndTypeEnum.closed, 3, 3, Interval.EndTypeEnum.closed);

            Assert.True(intersection_intervals1[0].IsEqual(should_equal_interval1) && intersection_intervals2[0].IsEqual(should_equal_interval2));
        }

        [Fact]
        public void IntersectWithOneVariableTest()
        {
            Interval interval1 = new Interval(Interval.EndTypeEnum.closed, "x", 1, Interval.EndTypeEnum.open);
            Interval interval2 = new Interval(Interval.EndTypeEnum.closed, "x", 3, Interval.EndTypeEnum.closed);
            Interval interval3 = new Interval(Interval.EndTypeEnum.open, -1, "x", Interval.EndTypeEnum.closed);

            List<Interval> intervals = new List<Interval> { interval1, interval2, interval3 };

            List<Interval> intersection_intervals = Interval.Intersect(intervals);

            Interval should_equal_interval = new Interval(Interval.EndTypeEnum.closed, "x", "x", Interval.EndTypeEnum.closed);

            Assert.True(intersection_intervals[0].IsEqual(should_equal_interval));
        }
    }
}
