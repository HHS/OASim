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

            List<Interval> intervals = new List<Interval> { interval3, interval1, interval4, interval2 };
            intervals.Sort();

            Assert.True(intervals[0].IsEqual(interval1) && intervals[1].IsEqual(interval2) && intervals[2].IsEqual(interval3) && intervals[3].IsEqual(interval4));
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

            Assert.True(interval1.IsDisjoint(interval2) && !interval1.IsDisjoint(interval3) && !interval2.IsDisjoint(interval3));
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

            Assert.True(Interval.IsEqual(Interval.Union(intervals), should_equal_intervals));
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
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 3, 3, Interval.EndTypeEnum.open)
            };

            List<Interval> intervals2 = new List<Interval>
            {
                new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, 10, Interval.EndTypeEnum.closed)
                , new Interval(Interval.EndTypeEnum.closed, 11, 13, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.open, 13, 250, Interval.EndTypeEnum.open)
                , new Interval(Interval.EndTypeEnum.closed, 200, 260, Interval.EndTypeEnum.open)
            };

            Assert.True(Interval.Intersect(intervals1)[0].IsEmpty() && Interval.Intersect(intervals2)[0].IsEmpty());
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
    }
}
