using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    public class Interval : IComparable<Interval>
    {
        public enum EndTypeEnum { closed, open };

        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public EndTypeEnum LeftType { get; set; }
        public EndTypeEnum RightType { get; set; }

        // an empty interval is indicated as (0, 0), which are the default values (with SubIntervals = null)

        // emptry constructor
        public Interval() { }

        // constructor with properties directly specified as arguments
        public Interval(EndTypeEnum left_type
                        , double min
                        , double max
                        , EndTypeEnum right_type)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;

            if (Minimum > Maximum)
            {
                throw new ArgumentException("cannot make Minimum property greater than Maximum property");
            }

            // if the interval is actually empty - i.e. (5, 5) - then set it to (0, 0)
            if (IsEmpty())
            {
                Minimum = 0;
                Maximum = 0;
            }
        }

        // constructor that takes a string interval, like "(1, 2)", as the argument
        // we should generally try to use the other constructor, not this one, since this one is so much code and so difficult to test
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
            if (IsEmpty())
            {
                Minimum = 0;
                Maximum = 0;
            }
        }

        // checks if an interval is empty
        public bool IsEmpty()
        {
            return (Minimum == Maximum && LeftType == EndTypeEnum.open && RightType == EndTypeEnum.open);
        }

        // sort by Minimum, LeftType, Maximum, RightType
        public int CompareTo(Interval other)
        {
            if (IsEmpty() && other.IsEmpty())
            {
                return 0;
            }
            int sorting_num = Minimum.CompareTo(other.Minimum);
            if (sorting_num == 0)
            {
                sorting_num = LeftType.CompareTo(other.LeftType);
                if (sorting_num == 0)
                {
                    sorting_num = Maximum.CompareTo(other.Maximum);
                    if (sorting_num == 0)
                    {
                        sorting_num = RightType.CompareTo(other.RightType);
                    }
                }
            }
            return sorting_num;
        }

        // checks if an interval contains a specific number
        public bool Contains(double x)
        {
            if (IsEmpty())
            {
                return false;
            }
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

        // checks equality of two lists of intervals 
        // (checks that both lists contain the same intervals - does not check that all the intervals are the same; that version is in the IsEqual method below this)
        // this could be used in a situation like bool is_equal = IsEqual(Union(list_of_some_intervals), Union(list_of_other_intervals))
        public static bool IsEqual(List<Interval> intervals1
                                  , List<Interval> intervals2)
        {
            if (intervals1.Count != intervals2.Count)
            {
                return false;
            }

            intervals1.Sort();
            intervals2.Sort();

            for (int i = 0; i < intervals1.Count; i++)
            {
                if (!intervals1[i].IsEqual(intervals2[i]))
                {
                    return false;
                }
            }

            return true;
        }

        // checks if all intervals in a list equal one another
        public static bool IsEqual(List<Interval> intervals)
        {
            // loop through all intervals to check if each one is equal
            // notice: if intervals.Count = 0 or 1, then it'll just return the default of true
            for (int i = 1; i < intervals.Count; i++)
            {
                if (!intervals[i - 1].IsEqual(intervals[i]))
                {
                    return false;
                }
            }

            return true;
        }

        // checks if two intervals equal each other - that is, all their properties equal one another
        public bool IsEqual(Interval interval)
        {
            return CompareTo(interval) == 0;
        }

        public bool Equals(Interval interval)
        {
            return IsEqual(interval);
        }

        public override bool Equals(object obj)
        {
            if (obj.GetType() != GetType())
            {
                return false;
            }

            return Equals(obj as Interval);
        }

        public override int GetHashCode()
        {
            return Minimum.GetHashCode() ^ Maximum.GetHashCode() ^ Tuple.Create((int)LeftType, (int)RightType).GetHashCode();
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

        // checks if all intervals in a list are disjoint from one another
        public static bool AllAreDisjoint(List<Interval> intervals)
        {
            Interval first_interval = null;
            Interval second_interval = null;

            // loop through all intervals to check if each one is disjoint with all the others
            // notice: if intervals.Count = 0 or 1, then it'll just return the default of true
            for (int i = 0; i < intervals.Count; i++)
            {
                first_interval = intervals[i];
                for (int j = i + 1; j < intervals.Count; j++)
                {
                    second_interval = intervals[j];
                    if (!first_interval.IsDisjoint(second_interval))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // checks if any interval in a list is disjoint from another
        public static bool AnyAreDisjoint(List<Interval> intervals)
        {
            Interval empty_interval = new Interval(EndTypeEnum.open, 0, 0, EndTypeEnum.open);
            return Intersect(intervals)[0].IsEqual(empty_interval);
        }

        // checks if an interval is complete 
        // (would likely be used to check if a union or intersection is complete)
        public bool IsComplete()
        {
            return Maximum == double.PositiveInfinity && Minimum == double.NegativeInfinity;
        }

        // checks if a list of intervals is complete,
        // which is only the case if the list is a single interval that is itself complete
        // this version of IsComplete allows one to check the completeness of a union directly by 
        // bool is_complete = IsComplete(Union(list_of_intervals))
        public static bool IsComplete(List<Interval> intervals)
        {
            if (intervals.Count == 1)
            {
                if (intervals[0].IsComplete())
                {
                    return true;
                }
            }
            return false;
        }

        // finds the union of a list of intervals
        public static List<Interval> Union(List<Interval> intervals)
        {
            // remove any empty intervals since they won't affect the union
            int n = 0;
            while (n < intervals.Count)
            {
                if (intervals[n].IsEmpty())
                {
                    intervals.Remove(intervals[n]);
                    n--;
                }
                n++;
            }

            Interval first_interval = null;
            Interval second_interval = null;

            List<Interval> condensed_list = intervals;

            int i = 0;
            while (i < condensed_list.Count)
            {
                first_interval = condensed_list[i];
                for (int j = i + 1; j < condensed_list.Count; j++)
                {
                    second_interval = condensed_list[j];
                    if (Is_Connected(first_interval, second_interval))
                    {
                        Interval union_interval = Union_Two_Intervals();
                        condensed_list.Remove(first_interval);
                        condensed_list.Remove(second_interval);
                        condensed_list.Add(union_interval);
                        i = -1;
                        break;
                    }
                }
                i++;
            }

            return condensed_list;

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
        public static List<Interval> Intersect(List<Interval> intervals)
        {
            // check if any of the intervals are empty, in which case the whole intersection is empty
            foreach (Interval interval in intervals)
            {
                if (interval.IsEmpty())
                {
                    return new List<Interval> { new Interval(EndTypeEnum.open, 0, 0, EndTypeEnum.open) };
                }
            }

            Interval first_interval = null;
            Interval second_interval = null;

            first_interval = intervals[0];
            for (int i = 0; i < intervals.Count; i++)
            {
                for (int j = i + 1; j < intervals.Count; j++)
                {
                    second_interval = intervals[j];
                    // if it's disjoint, then the intersection is empty
                    if (first_interval.IsDisjoint(second_interval))
                    {
                        return new List<Interval> { new Interval(EndTypeEnum.open, 0, 0, EndTypeEnum.open) };
                    }
                    first_interval = Intersect_Two_Intervals();
                }
            }

            return new List<Interval> { first_interval };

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
