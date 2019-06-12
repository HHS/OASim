using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    public class Interval
    {
        public enum EndTypeEnum { open, closed };

        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public EndTypeEnum LeftType { get; set; }
        public EndTypeEnum RightType { get; set; }
        public List<Interval> SubIntervals { get; set; }

        // an empty interval is indicated as (0, 0), which are the default values (with SubIntervals = null)

        // emptry constructor
        public Interval() { }

        // constructor with properties directly specified as arguments
        public Interval(double min
                        , double max
                        , EndTypeEnum left_type
                        , EndTypeEnum right_type
                        , List<Interval> sub_intervals = null)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;
            SubIntervals = sub_intervals;
        }

        // constructor that creates the whole interval from the subintervals
        public Interval(List<Interval> sub_intervals)
        {
            Interval interval = Union(sub_intervals);

            Minimum = interval.Minimum;
            Maximum = interval.Maximum;
            LeftType = interval.LeftType;
            RightType = interval.RightType;
            SubIntervals = interval.SubIntervals;
        }

        // constructor that takes a string interval, like "(1, 2)", as the argument
        public Interval(string interval_string)
        {
            // define the end types (open/closed)
            if (interval_string.Contains('('))
            {
                LeftType = EndTypeEnum.open;
            }
            else if (interval_string.Contains('['))
            {
                LeftType = EndTypeEnum.closed;
            }
            else
            {
                throw new ArgumentException("user did not specify if the left end of the interval is open or closed");
            }
            if (interval_string.Contains(')'))
            {
                RightType = EndTypeEnum.open;
            }
            else if (interval_string.Contains(']'))
            {
                RightType = EndTypeEnum.closed;
            }
            else
            {
                throw new ArgumentException("user did not specify if the right end of the interval is open or closed");
            }

            // parse the numbers from the string
            MatchCollection numbers = Regex.Matches(interval_string, @"-?\d+(?:\.\d+)?");
            if (numbers.Count != 2 && !interval_string.ToLower().Contains("inf"))
            {
                throw new ArgumentException("user needs to enter exactly two values for the interval");
            }

            double min;
            double max;

            // find if either of the endpoints are +/- infinity
            int first_inf_index = interval_string.ToLower().IndexOf("inf");
            int last_inf_index = interval_string.ToLower().LastIndexOf("inf");

            // checks if the infinities are positive or negative and if they're the lower or upper bound
            if (first_inf_index != -1 || last_inf_index != -1)
            {
                int first_minus_index = interval_string.IndexOf("-");
                int last_minus_index = interval_string.LastIndexOf("-");

                if (first_inf_index == last_inf_index)
                {
                    if (numbers.Count == 1)
                    {
                        int number_index = interval_string.IndexOf(numbers[0].Value);
                        if (number_index < first_inf_index)
                        {
                            if (double.TryParse(numbers[0].Value, out min))
                            {
                                Minimum = min;
                            }
                            else
                            {
                                throw new ArgumentException("unparsable left endpoint");
                            }

                            if (number_index < last_minus_index && last_minus_index < first_inf_index)
                            {
                                Maximum = double.NegativeInfinity;
                                RightType = EndTypeEnum.open;
                            }
                            else
                            {
                                Maximum = double.PositiveInfinity;
                                RightType = EndTypeEnum.open;
                            }
                        }
                        else // number_index > first_inf_index
                        {
                            if (double.TryParse(numbers[0].Value, out max))
                            {
                                Maximum = max;
                            }
                            else
                            {
                                throw new ArgumentException("unparsable right endpoint");
                            }

                            if (first_minus_index != -1 && first_minus_index < first_inf_index)
                            {
                                Minimum = double.NegativeInfinity;
                                LeftType = EndTypeEnum.open;
                            }
                            else
                            {
                                Minimum = double.PositiveInfinity;
                                LeftType = EndTypeEnum.open;
                            }
                        }
                    }
                    else
                    {
                        throw new ArgumentException("user did not enter parsable left and right endpoints");
                    }
                }
                else // first_inf_index != last_inf_index => both endpoints are infinity, 
                     // like (-inf, inf), (-inf, -inf), (inf, inf), (inf, -inf) 
                     // (the last one obviously being bad but could possibly be entered accidentally and will be caught at the end of the constructor)
                {
                    if (numbers.Count == 0)
                    {
                        if (first_minus_index == -1 && last_minus_index == -1)
                        {
                            Minimum = double.PositiveInfinity;
                            Maximum = double.PositiveInfinity;
                            LeftType = EndTypeEnum.open;
                            RightType = EndTypeEnum.open;
                        }
                        else
                        {
                            if (first_minus_index == last_minus_index)
                            {
                                if (first_minus_index < first_inf_index)
                                {
                                    Minimum = double.NegativeInfinity;
                                    Maximum = double.PositiveInfinity;
                                    LeftType = EndTypeEnum.open;
                                    RightType = EndTypeEnum.open;
                                }
                                else if (first_inf_index < first_minus_index && first_minus_index < last_inf_index)
                                {
                                    Minimum = double.PositiveInfinity;
                                    Maximum = double.NegativeInfinity;
                                    LeftType = EndTypeEnum.open;
                                    RightType = EndTypeEnum.open;
                                }
                            }
                            else // first_minus_index != last_minus_index
                            {
                                Minimum = double.NegativeInfinity;
                                Maximum = double.NegativeInfinity;
                                LeftType = EndTypeEnum.open;
                                RightType = EndTypeEnum.open;
                            }
                        }
                    }
                    else
                    {
                        throw new ArgumentException("too many parameters given in string - should only be two endpoints");
                    }
                }
            }
            // if there are no infinities, just parse the numeric values
            else if (double.TryParse(numbers[0].Value, out min) && double.TryParse(numbers[1].Value, out max))
            {
                Minimum = min;
                Maximum = max;
            }
            else
            {
                throw new ArgumentException("unparsable values given for the minimum and/or maximum values");
            }

            if (Minimum > Maximum)
            {
                throw new ArgumentException("the first value in the interval must be smaller than the second");
            }

            // check if it's an empty interval, like (5, 5)
            if (Minimum == Maximum && LeftType == EndTypeEnum.open && RightType == EndTypeEnum.open)
            {
                Minimum = 0;
                Maximum = 0;
                LeftType = EndTypeEnum.open;
                RightType = EndTypeEnum.open;
            }
        }

        // checks if an interval contains a specific number
        public bool Contains(double x)
        {
            if (SubIntervals == null)
            {
                if (x > Minimum && x < Maximum)
                {
                    return true;
                }
                else if (x == Minimum && LeftType == EndTypeEnum.closed)
                {
                    return true;
                }
                else if (x == Maximum && RightType == EndTypeEnum.closed)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                foreach (Interval subinterval in SubIntervals)
                {
                    if (subinterval.Contains(x))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // checks if two intervals equal each other - that is, all their properties equal one another
        public bool Equals(Interval interval)
        {
            if (!(Minimum == interval.Minimum && Maximum == interval.Maximum && LeftType == interval.LeftType && RightType == interval.RightType))
            {
                return false;
            }
            else
            {
                if (SubIntervals == null && interval.SubIntervals == null)
                {
                    return true;
                }
                else if ((SubIntervals == null && interval.SubIntervals != null) || (SubIntervals != null && interval.SubIntervals == null))
                {
                    return false;
                }
                else if (SubIntervals.Count != interval.SubIntervals.Count)
                {
                    return false;
                }
                else
                {
                    // check that each subinterval of one interval equals exactly one subinterval from the other interval
                    for (int i = 0; i < SubIntervals.Count; i++)
                    {
                        List<bool> equals = new List<bool>();
                        for (int j = 0; j < interval.SubIntervals.Count; j++)
                        {
                            if (SubIntervals[i].Equals(interval.SubIntervals[j]))
                            {
                                equals.Add(true);
                            }
                            else
                            {
                                equals.Add(false);
                            }
                        }
                        if (!equals.Contains(true))
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        // checks if two intervals are disjoint
        public bool IsDisjoint(Interval interval)
        {
            double min_maximum = Math.Min(Maximum, interval.Maximum);
            double max_minimum = Math.Max(Minimum, interval.Minimum);
            bool first_is_min_max = false;

            if (min_maximum == Maximum)
            {
                first_is_min_max = true;
            }

            if (min_maximum < max_minimum || (min_maximum == max_minimum && ((first_is_min_max && (RightType == EndTypeEnum.open || interval.LeftType == EndTypeEnum.open)) || (!first_is_min_max && (LeftType == EndTypeEnum.open || interval.RightType == EndTypeEnum.open)))))
            {
                return true;
            }

            return false;
        }

        // checks if an interval is complete 
        // (would likely be used to check if a union or intersection is complete)
        public static bool IsComplete(Interval interval)
        {
            return interval.Maximum == double.PositiveInfinity && interval.Minimum == double.NegativeInfinity && interval.SubIntervals == null;
        }

        // finds the union of a list of intervals
        public static Interval Union(List<Interval> intervals)
        {
            Interval new_interval = new Interval();

            Interval first_interval = null;
            Interval second_interval = null;

            List<Interval> all_intervals = new List<Interval>();

            // create a flat list of all the intervals (both main intervals and subintervals)
            foreach (Interval interval in intervals)
            {
                if (interval.SubIntervals == null)
                {
                    all_intervals.Add(interval);
                }
                else
                {
                    foreach (Interval subinterval in interval.SubIntervals)
                    {
                        all_intervals.Add(subinterval);
                    }
                }
            }

            List<Interval> condensed_list = new List<Interval>();
            List<int> overlapping_indices = new List<int>();

            // check every interval against every other interval to see if they're overlapping/connected
            for (int i = 0; i < all_intervals.Count; i++)
            {
                if (overlapping_indices.Contains(i))
                {
                    continue;
                }

                first_interval = all_intervals[i];
                for (int j = i + 1; j < all_intervals.Count; j++)
                {
                    second_interval = all_intervals[j];
                    if (Is_Connected(first_interval, second_interval))
                    {
                        overlapping_indices.Add(j);
                        first_interval = Union_Two_Intervals();
                    }
                }
                condensed_list.Add(first_interval);
            }

            if (condensed_list.Count == 1)
            {
                new_interval = condensed_list[0];
            }
            else
            {
                new_interval.SubIntervals = condensed_list;

                condensed_list = condensed_list.OrderBy(x => x.Minimum).ToList();
                new_interval.Minimum = condensed_list[0].Minimum;
                new_interval.LeftType = condensed_list[0].LeftType;

                condensed_list = condensed_list.OrderByDescending(x => x.Maximum).ToList();
                new_interval.Maximum = condensed_list[0].Maximum;
                new_interval.RightType = condensed_list[0].RightType;
            }

            return new_interval;

            // checks if two intervals are "connected", meaning that they can be joined together but may not necessarily be not disjoint
            // like, (-inf, 0) U [0, inf) is "connected" but also disjoint
            bool Is_Connected(Interval interval1
                              , Interval interval2)
            {
                double min_maximum = Math.Min(interval1.Maximum, interval2.Maximum);
                double max_minimum = Math.Max(interval1.Minimum, interval2.Minimum);
                bool first_is_min_max = false;

                if (min_maximum == interval1.Maximum)
                {
                    first_is_min_max = true;
                }

                if (!interval1.IsDisjoint(interval2))
                {
                    return true;
                }
                else if (min_maximum == max_minimum && ((first_is_min_max && (interval1.RightType == EndTypeEnum.closed || interval2.LeftType == EndTypeEnum.closed)) || (!first_is_min_max && (interval1.LeftType == EndTypeEnum.closed || interval2.RightType == EndTypeEnum.closed))))
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }

            // finds the union of two of the intervals
            Interval Union_Two_Intervals()
            {
                Interval my_interval = new Interval();

                if (first_interval.Minimum < second_interval.Minimum)
                {
                    my_interval.Minimum = first_interval.Minimum;
                    my_interval.LeftType = first_interval.LeftType;
                }
                else
                {
                    my_interval.Minimum = second_interval.Minimum;
                    my_interval.LeftType = second_interval.LeftType;
                }

                if (first_interval.Maximum > second_interval.Maximum)
                {
                    my_interval.Maximum = first_interval.Maximum;
                    my_interval.RightType = first_interval.RightType;
                }
                else
                {
                    my_interval.Maximum = second_interval.Maximum;
                    my_interval.RightType = second_interval.RightType;
                }

                return my_interval;
            }
        }

        // finds the intersection of a list of intervals
        public static Interval Intersect(List<Interval> intervals)
        {
            Interval first_interval = null;
            Interval second_interval = null;

            List<Interval> all_intervals = new List<Interval>();

            // create a flat list of all the intervals (both main intervals and subintervals)
            foreach (Interval interval in intervals)
            {
                if (interval.SubIntervals == null)
                {
                    all_intervals.Add(interval);
                }
                else
                {
                    foreach (Interval subinterval in interval.SubIntervals)
                    {
                        all_intervals.Add(subinterval);
                    }
                }
            }

            first_interval = all_intervals[0];
            for (int i = 0; i < all_intervals.Count; i++)
            {
                for (int j = i + 1; j < all_intervals.Count; j++)
                {
                    second_interval = all_intervals[j];
                    // if it's disjoint, then the intersection is empty
                    if (first_interval.IsDisjoint(second_interval))
                    {
                        first_interval.Minimum = 0;
                        first_interval.Maximum = 0;
                        first_interval.LeftType = EndTypeEnum.open;
                        first_interval.RightType = EndTypeEnum.open;
                        return first_interval;
                    }
                    first_interval = Intersect_Two_Intervals();
                }
            }

            return first_interval;

            // finds the intersection of two of the intervals
            Interval Intersect_Two_Intervals()
            {
                Interval my_interval = new Interval();

                double min_maximum = Math.Min(first_interval.Maximum, second_interval.Maximum);
                double max_minimum = Math.Max(first_interval.Minimum, second_interval.Minimum);
                my_interval.Minimum = max_minimum;
                my_interval.Maximum = min_maximum;

                if (first_interval.Contains(my_interval.Minimum) && second_interval.Contains(my_interval.Minimum))
                {
                    my_interval.LeftType = EndTypeEnum.closed;
                }
                else
                {
                    my_interval.LeftType = EndTypeEnum.open;
                }

                if (first_interval.Contains(my_interval.Maximum) && second_interval.Contains(my_interval.Maximum))
                {
                    my_interval.RightType = EndTypeEnum.closed;
                }
                else
                {
                    my_interval.RightType = EndTypeEnum.open;
                }

                return my_interval;
            }
        }
    }
}
