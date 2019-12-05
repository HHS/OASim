using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    public class Interval : IComparable<Interval>
    {
        public enum EndTypeEnum { open, closed };

        public object Minimum { get; set; }
        public object Maximum { get; set; }
        public EndTypeEnum LeftType { get; set; }
        public EndTypeEnum RightType { get; set; }

        // an empty interval is indicated as (0, 0), which are the default values 

        // emptry constructor
        public Interval()
        {
            Minimum = 0;
            Maximum = 0;
        }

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

            if (Convert.ToDouble(Minimum) > Convert.ToDouble(Maximum))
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

        public Interval(EndTypeEnum left_type
                        , string min
                        , double max
                        , EndTypeEnum right_type)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;
        }

        public Interval(EndTypeEnum left_type
                        , double min
                        , string max
                        , EndTypeEnum right_type)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;
        }

        public Interval(EndTypeEnum left_type
                        , string min
                        , string max
                        , EndTypeEnum right_type)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;
        }

        public Interval(EndTypeEnum left_type
                        , object min
                        , object max
                        , EndTypeEnum right_type)
        {
            Minimum = min;
            Maximum = max;
            LeftType = left_type;
            RightType = right_type;
        }

        // constructor that takes a string interval, like "(1, 2)", as the argument - can't take strings as endpoints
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

            if (Convert.ToDouble(Minimum) > Convert.ToDouble(Maximum))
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
        public override int GetHashCode()
        {
            int hash = 17;
            return hash * 31 + Minimum.GetHashCode() ^ Maximum.GetHashCode() ^ LeftType.GetHashCode() ^ RightType.GetHashCode();
        }

        public override string ToString()
        {
            string tostring = "";
            if (LeftType == EndTypeEnum.closed)
                tostring += "[";
            else
                tostring += "(";

            if (Minimum is string)
                tostring += Minimum as string;
            else
                tostring += (Convert.ToDouble(Minimum)).ToString();

            tostring += ", ";

            if (Maximum is string)
                tostring += Maximum as string;
            else
                tostring += (Convert.ToDouble(Maximum)).ToString();

            if (RightType == EndTypeEnum.closed)
                tostring += "]";
            else
                tostring += ")";

            return tostring;
        }

        public Interval(Interval interval)
        {
            Minimum = interval.Minimum;
            Maximum = interval.Maximum;
            LeftType = interval.LeftType;
            RightType = interval.RightType;
        }

        // checks if an interval is empty
        public bool IsEmpty()
        {
            return IsEqual(Minimum, Maximum) && LeftType == EndTypeEnum.open && RightType == EndTypeEnum.open;
        }

        // sort by LeftType, Minimum, Maximum, RightType
        // when comparing letters to numbers, i.e. one interval's Minimum is "a" and the other's is 2,
        // they will be sorted using the ToString() method, which will put numbers first, then lower-case letters, then upper-case letters
        public int CompareTo(Interval other)
        {
            if (IsEmpty() && other.IsEmpty())
                return 0; // they're equal

            int sorting_num = LeftType.CompareTo(other.LeftType);
            if (sorting_num == 0)
            {
                sorting_num = Minimum.ToString().CompareTo(other.Minimum.ToString());
                if (sorting_num == 0)
                {
                    sorting_num = Maximum.ToString().CompareTo(other.Maximum.ToString());
                    if (sorting_num == 0)
                        sorting_num = RightType.CompareTo(other.RightType);
                }
            }

            return sorting_num;
        }

        // checks if an interval contains a specific number
        public bool Contains(double x)
        {
            if (IsEmpty())
                return false;

            // if it has strings as endpoints, cannot determine if it contains a certain number
            if (Minimum is string || Maximum is string)
                throw new Exception("Contains() method cannot return a value for an interval with variables as endpoints: " + ToString());

            double min = Convert.ToDouble(Minimum);
            double max = Convert.ToDouble(Maximum);
            if (x > min && x < max)
                return true;
            else if (x == min && LeftType == EndTypeEnum.closed)
                return true;
            else if (x == max && RightType == EndTypeEnum.closed)
                return true;
            else
                return false;
        }

        // checks if an interval contains a parameter, which will only return true if the parameter is on a closed end, like [x, 1), [3, x], etc.
        public bool Contains(string x)
        {
            if (Convert.ToString(Minimum) == x)
                if (LeftType == EndTypeEnum.closed)
                    return true;
            if (Convert.ToString(Maximum) == x)
                if (RightType == EndTypeEnum.closed)
                    return true;
            return false;
        }

        public bool ContainsOnlyOneNumber()
        {
            return IsEqual(Minimum, Maximum) && (LeftType == EndTypeEnum.closed || RightType == EndTypeEnum.closed);
        }

        // checks equality between two objects - only to be used for Maximum/Minimum because it assumes the object is either a string or a double
        private static bool IsEqual(object object1
                                   , object object2)
        {
            if (object1.GetType() != object2.GetType())
                return false;

            if (object1 is string)
                return object1 as string == object2 as string;
            else
                return Convert.ToDouble(object1) == Convert.ToDouble(object2);
        }

        // checks if two intervals equal each other - that is, all their properties equal one another
        public bool IsEqual(Interval interval)
        {
            return CompareTo(interval) == 0;
        }

        // checks equality of two lists of intervals 
        // (checks that both lists contain the same intervals - does not check that all the intervals are the same; that version is in the IsEqual method below this)
        // this could be used in a situation like bool is_equal = IsEqual(Union(list_of_some_intervals), Union(list_of_other_intervals))
        public static bool IsEqual(List<Interval> intervals1
                                  , List<Interval> intervals2)
        {
            if (intervals1.Count != intervals2.Count)
                return false;

            intervals1.Sort();
            intervals2.Sort();

            for (int i = 0; i < intervals1.Count; i++)
            {
                if (!intervals1[i].IsEqual(intervals2[i]))
                    return false;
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
                    return false;
            }

            return true;
        }

        public HashSet<string> GetVariables()
        {
            HashSet<string> variables = new HashSet<string>();

            if (Minimum is string)
                variables.Add(Minimum as string);
            if (Maximum is string)
                variables.Add(Maximum as string);

            return variables;
        }

        // compares two intervals to find it one has one variable endpoint and the other has none
        // if that's the case, it checks if you can still tell whether or not the intervals are disjoint
        // i.e. (x, 3) and (4, 5) are disjoint because all the numbers are to the right of the variable and there is no overlapping
        // but (x, 3] and [3, 5) are not disjoint because all the numbers are to the right BUT the inner endpoints overlap
        // also, (x, 4) and (3, 5) are not disjoint because they're clearly overlapping
        // NOTE: this assumes the intervals are non-empty
        private (bool overlaps, bool all_on_one_side) OneUnequalVariableButDeterminate(Interval interval)
        {
            int num_variables_in_this = GetVariables().Count;
            int num_variables_in_interval = interval.GetVariables().Count;

            if (num_variables_in_this == 1 ^ num_variables_in_interval == 1)
            {
                // find if all the numbers are to the left or to the right of the variable, i.e. (x, 1) and (3, 5)
                // because we can know their relation even though there's a variable in one and not the other 
                // but we can't tell their relation if they're not all to the right or left, i.e. (3, x) and (4, 5)
                // ... if they're all to the left or right, we can then see if they overlap, i.e. (x, 1] and [1, 5)
                bool all_to_one_side = Minimum is string && !(Maximum is string) && !(interval.Minimum is string) && !(interval.Maximum is string) && Convert.ToDouble(Maximum) <= Convert.ToDouble(interval.Minimum);
                if (all_to_one_side)
                {
                    if (RightType == EndTypeEnum.closed && interval.Contains(Convert.ToDouble(Maximum)))
                        return (true, true);
                    else return (false, true);
                }
                else
                    all_to_one_side = interval.Minimum is string && !(interval.Maximum is string) && !(Minimum is string) && !(Maximum is string) && Convert.ToDouble(interval.Maximum) <= Convert.ToDouble(Minimum);
                if (all_to_one_side)
                {
                    if (Contains(Convert.ToDouble(interval.Maximum)) && interval.RightType == EndTypeEnum.closed)
                        return (true, true);
                    else return (false, true);
                }
                else
                    all_to_one_side = Maximum is string && !(Minimum is string) && !(interval.Maximum is string) && !(interval.Minimum is string) && Convert.ToDouble(Minimum) >= Convert.ToDouble(interval.Maximum);
                if (all_to_one_side)
                {
                    if (LeftType == EndTypeEnum.closed && interval.Contains(Convert.ToDouble(Minimum)))
                        return (true, true);
                    else return (false, true);
                }
                else
                    all_to_one_side = interval.Maximum is string && !(interval.Minimum is string) && !(Maximum is string) && !(Minimum is string) && Convert.ToDouble(interval.Minimum) >= Convert.ToDouble(Maximum);
                if (all_to_one_side)
                {
                    if (Contains(Convert.ToDouble(interval.Minimum)) && interval.LeftType == EndTypeEnum.closed)
                        return (true, true);
                    else return (false, true);
                }

                // we can also tell that they're not disjoint if the one with numbers as endpoints contains the one number that is an endpoint for the other
                // i.e. (x, 3) and (1, 5) are not disjoint
                if (Minimum is string && !(Maximum is string) && interval.Contains(Convert.ToDouble(Maximum)))
                    return (true, false);
                else if (Maximum is string && !(Minimum is string) && interval.Contains(Convert.ToDouble(Minimum)))
                    return (true, false);
                else if (interval.Minimum is string && !(interval.Maximum is string) && Contains(Convert.ToDouble(interval.Maximum)))
                    return (true, false);
                else if (interval.Maximum is string && !(interval.Minimum is string) && Contains(Convert.ToDouble(interval.Minimum)))
                    return (true, false);
            }

            return (false, false);
        }

        // compares two intervals to see if they each have one variable endpoint, and their variable endpoints do not equal each other
        // i.e. (x, 3) and (y, 3) - or (x, 3) and (4, y) - or (x, 2) and (1, y) - or (x, 3) and (y, 4)
        // you can still tell that the first pair is not disjoint, you can tell the second is disjoint, but you can't tell anything about the last two pairs
        // NOTE: this assumes the intervals are non-empty
        private (bool sandwiched, bool overlaps) TwoUnequalVariablesButDeterminate(Interval interval)
        {
            HashSet<string> variables_in_this = GetVariables();
            HashSet<string> variables_in_interval = interval.GetVariables();

            if (variables_in_this.Count == 1 && variables_in_interval.Count == 1 && !variables_in_this.SetEquals(variables_in_interval))
            {
                string variable_in_this = variables_in_this.ElementAt(0);
                string variable_in_interval = variables_in_interval.ElementAt(0);

                if (variable_in_this == Minimum as string && variable_in_interval == interval.Maximum as string)
                    if (double.TryParse(Maximum.ToString(), out double n) && double.TryParse(interval.Minimum.ToString(), out double m))
                    {
                        if (n == m && (RightType == EndTypeEnum.closed || interval.LeftType == EndTypeEnum.closed)) return (true, true);
                        else if (n < m) return (true, false);
                        else return (false, false);
                    }
                if (variable_in_interval == interval.Minimum as string && variable_in_this == Maximum as string)
                    if (double.TryParse(interval.Maximum.ToString(), out double n) && double.TryParse(Minimum.ToString(), out double m))
                    {
                        if (n == m && (interval.RightType == EndTypeEnum.closed || LeftType == EndTypeEnum.closed)) return (true, true);
                        else if (n <= m) return (true, false);
                        else return (false, false);
                    }

                if (variable_in_this == Minimum as string && variable_in_interval == interval.Minimum as string)
                    if (double.TryParse(Maximum.ToString(), out double n) && double.TryParse(interval.Maximum.ToString(), out double m))
                        if (n == m) return (false, true);

                if (variable_in_this == Maximum as string && variable_in_interval == interval.Maximum as string)
                    if (double.TryParse(Minimum.ToString(), out double n) && double.TryParse(interval.Minimum.ToString(), out double m))
                        if (n == m) return (false, true);
            }

            return (false, false);
        }

        // checks if two intervals are disjoint
        public bool IsDisjoint(Interval interval)
        {
            if (IsEmpty() || interval.IsEmpty())
                return true;

            // get hashsets of strings as endpoints in the intervals
            HashSet<string> variables_in_this = GetVariables();
            HashSet<string> variables_in_interval = interval.GetVariables();

            (bool overlaps1, bool all_on_one_side) = OneUnequalVariableButDeterminate(interval);
            (bool sandwiched, bool overlaps2) = TwoUnequalVariablesButDeterminate(interval);

            if (overlaps1 || overlaps2)
                return false; // they're not disjoint if they overlap

            if (all_on_one_side || sandwiched)
                return true; // if they don't overlap but they're all on one side of the variable, then you can tell it's disjoint, i.e. (x, 3) (4, 5)

            if (!variables_in_this.SetEquals(variables_in_interval))
                throw new Exception("cannot check disjointness of two intervals with variable endpoints that have no obvious relationship: " + ToString() + ", " + interval.ToString());

            if (variables_in_this.Count > 0)
            {
                if (variables_in_this.Count == 1)
                {
                    string endpoint = variables_in_this.ElementAt(0);
                    if (Contains(endpoint) && interval.Contains(endpoint))
                        return false;

                    if ((endpoint == Minimum as string && endpoint == interval.Minimum as string) || (endpoint == Maximum as string && endpoint == interval.Maximum as string))
                    {
                        if ((ContainsOnlyOneNumber() && !interval.Contains(endpoint)) || (!Contains(endpoint) && interval.ContainsOnlyOneNumber()))
                            return true; // one interval contains only the endpoint, i.e. [x, x) and the other doesn't contain the endpoint, i.e. (x, 1), so they're disjoint
                        return false; // two intervals of the form (x, a) and (x, b) or (a, x) and (b, x) must not be disjoint, regardless of what a and b are
                    }

                    return true;
                }

                if (variables_in_this.Count == 2)
                    return false; // can only be (x,y) or [x,y] or (x,y] or [x,y), two of which can't be disjoint from each other
            }

            double min_maximum = Math.Min(Convert.ToDouble(Maximum), Convert.ToDouble(interval.Maximum));
            double max_minimum = Math.Max(Convert.ToDouble(Minimum), Convert.ToDouble(interval.Minimum));
            bool first_is_min_max = false;

            if (min_maximum == Convert.ToDouble(Maximum))
                first_is_min_max = true;

            if (min_maximum == max_minimum && (Contains(min_maximum) || interval.Contains(min_maximum)))
                return false;
            
            if (min_maximum < max_minimum || 
                (min_maximum == max_minimum && ((first_is_min_max && (RightType == EndTypeEnum.open || 
                                                                      interval.LeftType == EndTypeEnum.open)) || 
                                                (!first_is_min_max && (LeftType == EndTypeEnum.open || 
                                                                        interval.RightType == EndTypeEnum.open)))))
                return true;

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
                        return false;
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
            if (Minimum is string || Maximum is string)
                return false;

            return Convert.ToDouble(Maximum) == double.PositiveInfinity && Convert.ToDouble(Minimum) == double.NegativeInfinity;
        }

        // checks if a list of intervals is complete,
        // which is only the case if the list is a single interval that is itself complete
        // this version of IsComplete allows one to check the completeness of a union directly by 
        // bool is_complete = IsComplete(Union(list_of_intervals))
        public static bool IsComplete(List<Interval> intervals)
        {
            if (intervals.Count == 1)
                if (intervals[0].IsComplete())
                    return true;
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

            HashSet<string> variables_from_first;
            HashSet<string> variables_from_second;

            bool overlaps1;
            bool all_on_one_side;
            bool overlaps2;
            bool sandwiched;

            List<Interval> condensed_list = intervals;

            int i = 0;
            while (i < condensed_list.Count)
            {
                first_interval = condensed_list[i];
                for (int j = i + 1; j < condensed_list.Count; j++)
                {
                    second_interval = condensed_list[j];

                    variables_from_first = first_interval.GetVariables();
                    variables_from_second = second_interval.GetVariables();

                    // this will tell you if they're overlapping or if all numbers are either to the right or to the left of the variable
                    // ONLY IF there is one variable endpoint in one of the intervals and no variable endpoints in the other
                    (overlaps1, all_on_one_side) = first_interval.OneUnequalVariableButDeterminate(second_interval);
                    // and this will tell you, for two intervals with one variable endpoint each that differ from each other,
                    // if the numeric endpoints are sandwiched between the variable endpoints, i.e. (x, 3) and (4, y)
                    // and if they overlap, i.e. (x, 3] and [3, y) or (x, 3) and (y, 3)
                    (sandwiched, overlaps2) = first_interval.TwoUnequalVariablesButDeterminate(second_interval);

                    if (!variables_from_first.SetEquals(variables_from_second) && !all_on_one_side && !sandwiched)
                        throw new Exception("cannot find the union of two intervals with variable endpoints that have no obvious relationship: " + first_interval.ToString() + ", " + second_interval.ToString());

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
                if (!interval1.IsDisjoint(interval2) || overlaps1 || overlaps2)
                    return true;

                if (all_on_one_side)
                {
                    // if all_on_one_side, then that means one of the intervals has one variable endpoint and the 
                    // other has none, and all the numbers are to the right or left of the number on a number line
                    // i.e. (x, 3) and (3, 5) - these two will be connected if they look like (x, 3] and (3, 5)
                    if (interval1.Minimum is string)
                        if (interval1.RightType == EndTypeEnum.closed || interval2.LeftType == EndTypeEnum.closed)
                            return true;
                    if (interval1.Maximum is string)
                        if (interval1.LeftType == EndTypeEnum.closed || interval2.RightType == EndTypeEnum.closed)
                            return true;
                    if (interval2.Minimum is string)
                        if (interval2.RightType == EndTypeEnum.closed || interval1.LeftType == EndTypeEnum.closed)
                            return true;
                    if (interval2.Maximum is string)
                        if (interval2.LeftType == EndTypeEnum.closed || interval1.RightType == EndTypeEnum.closed)
                            return true;
                    return false;
                }

                if (sandwiched)
                {
                    if (interval1.Minimum is string) // also then we know interval2.Maximum is string
                        if (IsEqual(interval1.Maximum, interval2.Minimum) && (interval1.RightType == EndTypeEnum.closed || interval2.LeftType == EndTypeEnum.closed))
                            return true;
                    if (interval1.Maximum is string) // also then we know interval2.Minimum is string
                        if (IsEqual(interval1.Minimum, interval2.Maximum) && (interval1.LeftType == EndTypeEnum.closed || interval2.RightType == EndTypeEnum.closed))
                            return true;
                    return false;
                }

                if (variables_from_first.Count > 0)
                {
                    // since all interval pairs with strings_from_first.Count == 2 are not disjoint and will already have returned true in this method, 
                    // we can assume strings_from_first.Count == 1

                    string endpoint = variables_from_first.ElementAt(0);

                    if ((endpoint == interval1.Minimum.ToString() && endpoint == interval2.Maximum.ToString()) || (endpoint == interval1.Maximum.ToString() && endpoint == interval2.Minimum.ToString()))
                    {
                        // this means they're of the form (a, x) and (x, b)... or [a, x] and [x, b], [a, x] and (x, b), etc.
                        if (interval1.Contains(endpoint) || interval2.Contains(endpoint)) // they don't both contain endpoint because otherwise they would not be disjoint and already would have returned true
                            return true;
                    }

                    return false;
                }

                double min_maximum = Math.Min(Convert.ToDouble(interval1.Maximum), Convert.ToDouble(interval2.Maximum));
                double max_minimum = Math.Max(Convert.ToDouble(interval1.Minimum), Convert.ToDouble(interval2.Minimum));
                bool first_is_min_max = false;

                if (min_maximum == Convert.ToDouble(interval1.Maximum))
                    first_is_min_max = true;

                if (min_maximum == max_minimum && ((first_is_min_max && (interval1.RightType == EndTypeEnum.closed || interval2.LeftType == EndTypeEnum.closed)) || (!first_is_min_max && (interval1.LeftType == EndTypeEnum.closed || interval2.RightType == EndTypeEnum.closed))))
                    return true;

                return false;
            }

            // finds the union of two of the intervals
            Interval Union_Two_Intervals()
            {
                Interval my_interval = new Interval();

                if (first_interval.ContainsOnlyOneNumber())
                {
                    // this means we have two intervals like [a, a] and (a, b), where a and b are real numbers
                    // or [x, x] and (x, b) or anything like that
                    my_interval = second_interval;
                    if (IsEqual(first_interval.Minimum, second_interval.Minimum))
                        my_interval.LeftType = EndTypeEnum.closed;
                    else if (IsEqual(first_interval.Minimum, second_interval.Maximum))
                        my_interval.RightType = EndTypeEnum.closed;
                    return my_interval;
                }

                if (second_interval.ContainsOnlyOneNumber())
                {
                    // this means again that we have two intervals like [a, a] and (a, b), where a and b are real numbers
                    // or [x, x] and (x, b) or anything like that
                    my_interval = first_interval;
                    if (IsEqual(second_interval.Minimum, first_interval.Minimum))
                        my_interval.LeftType = EndTypeEnum.closed;
                    else if (IsEqual(second_interval.Minimum, first_interval.Maximum))
                        my_interval.RightType = EndTypeEnum.closed;
                    return my_interval;
                }

                if (all_on_one_side || sandwiched)
                {
                    // at this point, we know that the two intervals are connected
                    // so it must be something like (x, 3] and (3, 5) or (x, 3] and [3, 5)

                    if (first_interval.Minimum is string || second_interval.Maximum is string)
                    {
                        my_interval.Minimum = first_interval.Minimum;
                        my_interval.Maximum = second_interval.Maximum;
                        my_interval.LeftType = first_interval.LeftType;
                        my_interval.RightType = second_interval.RightType;

                        return my_interval;
                    }
                    if (first_interval.Maximum is string || second_interval.Minimum is string)
                    {
                        my_interval.Minimum = second_interval.Minimum;
                        my_interval.Maximum = first_interval.Maximum;
                        my_interval.LeftType = second_interval.LeftType;
                        my_interval.RightType = first_interval.RightType;

                        return my_interval;
                    }
                }

                if (variables_from_first.Count > 0)
                {
                    if (variables_from_first.Count == 1)
                    {
                        string endpoint = variables_from_first.ElementAt(0);

                        if (endpoint == first_interval.Minimum.ToString() && endpoint == second_interval.Minimum.ToString())
                        {
                            // two intervals of the form (x, a) and (x, b)... or [x, a) and (x, b], [x, a] and [x, b], etc.
                            // where a and b are real numbers

                            my_interval.Minimum = endpoint;
                            double max_max = Math.Max(Convert.ToDouble(first_interval.Maximum), Convert.ToDouble(second_interval.Maximum));
                            my_interval.Maximum = max_max; // the upper limit is the larger of a and b

                            if (first_interval.LeftType == EndTypeEnum.closed || second_interval.LeftType == EndTypeEnum.closed)
                                my_interval.LeftType = EndTypeEnum.closed;

                            if (max_max == Convert.ToDouble(first_interval.Maximum))
                                my_interval.RightType = first_interval.RightType;
                            else if (max_max == Convert.ToDouble(second_interval.Maximum))
                                my_interval.RightType = second_interval.RightType;
                        }

                        if ((endpoint == first_interval.Minimum.ToString() && endpoint == second_interval.Maximum.ToString()) || (endpoint == first_interval.Maximum.ToString() && endpoint == second_interval.Minimum.ToString()))
                        {
                            // this would be the case with two intervals of the form (a, x] and (x, b)... or [a, x] and [x, b], [a, x) and [x, b], etc. 
                            // (we already know they're "connected", so they're not (a, x) and (x, b))
                            // where a and b are real numbers 

                            if (endpoint == first_interval.Minimum.ToString())
                            {
                                my_interval.Minimum = second_interval.Minimum;
                                my_interval.Maximum = first_interval.Maximum;
                                my_interval.LeftType = second_interval.LeftType;
                                my_interval.RightType = first_interval.RightType;
                            }
                            else
                            {
                                my_interval.Minimum = first_interval.Minimum;
                                my_interval.Maximum = second_interval.Maximum;
                                my_interval.LeftType = first_interval.LeftType;
                                my_interval.RightType = second_interval.RightType;
                            }
                        }

                        if (endpoint == first_interval.Maximum.ToString() && endpoint == second_interval.Maximum.ToString())
                        {
                            // two intervals of the form (a, x) and (b, x)... or [a, x) and (b, x], [a, x] and [b, x], etc.
                            // where a and b are real numbers

                            my_interval.Maximum = endpoint;
                            double min_min = Math.Min(Convert.ToDouble(first_interval.Minimum), Convert.ToDouble(second_interval.Minimum));
                            my_interval.Minimum = min_min; // the lower limit is the smaller of a and b

                            if (first_interval.RightType == EndTypeEnum.closed || second_interval.RightType == EndTypeEnum.closed)
                                my_interval.RightType = EndTypeEnum.closed;

                            if (min_min == Convert.ToDouble(first_interval.Minimum))
                                my_interval.LeftType = first_interval.LeftType;
                            else if (min_min == Convert.ToDouble(second_interval.Minimum))
                                my_interval.LeftType = second_interval.LeftType;
                        }
                    }

                    if (variables_from_first.Count == 2)
                    {
                        my_interval.Minimum = first_interval.Minimum; // two intervals with the same two variable endpoints will both be of the form (x, y), (x, y], [x, y), or [x, y]
                        my_interval.Maximum = first_interval.Maximum; // so the union will have the same two endpoints and we just need to figure out the end types

                        if (first_interval.LeftType == EndTypeEnum.closed || second_interval.LeftType == EndTypeEnum.closed)
                            my_interval.LeftType = EndTypeEnum.closed;
                        if (first_interval.RightType == EndTypeEnum.closed || second_interval.RightType == EndTypeEnum.closed)
                            my_interval.RightType = EndTypeEnum.closed;
                    }

                    return my_interval;
                }

                double first_min = Convert.ToDouble(first_interval.Minimum);
                double first_max = Convert.ToDouble(first_interval.Maximum);
                double second_min = Convert.ToDouble(second_interval.Minimum);
                double second_max = Convert.ToDouble(second_interval.Maximum);

                if (first_min < second_min)
                {
                    my_interval.Minimum = first_interval.Minimum;
                    my_interval.LeftType = first_interval.LeftType;
                }
                else if (first_min > second_min)
                {
                    my_interval.Minimum = second_interval.Minimum;
                    my_interval.LeftType = second_interval.LeftType;
                }
                else
                {
                    if (first_interval.LeftType.Equals(EndTypeEnum.closed) || second_interval.LeftType.Equals(EndTypeEnum.closed))
                    {
                        my_interval.Minimum = second_interval.Minimum;
                        my_interval.LeftType = EndTypeEnum.closed;
                    }
                    else
                    {
                        my_interval.Minimum = second_interval.Minimum;
                        my_interval.LeftType = EndTypeEnum.open;
                    }
                }

                if (first_max > second_max)
                {
                    my_interval.Maximum = first_interval.Maximum;
                    my_interval.RightType = first_interval.RightType;
                }
                else if (first_max < second_max)
                {
                    my_interval.Maximum = second_interval.Maximum;
                    my_interval.RightType = second_interval.RightType;
                }
                else
                {
                    if (first_interval.RightType.Equals(EndTypeEnum.closed) || second_interval.RightType.Equals(EndTypeEnum.closed))
                    {
                        my_interval.Maximum = second_interval.Maximum;
                        my_interval.RightType = EndTypeEnum.closed;
                    }
                    else
                    {
                        my_interval.Maximum = second_interval.Maximum;
                        my_interval.RightType = EndTypeEnum.open;
                    }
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

            HashSet<string> variables_from_first;
            HashSet<string> variables_from_second;

            bool all_on_one_side;
            bool sandwiched;

            first_interval = intervals[0];
            for (int i = 0; i < intervals.Count; i++)
            {
                for (int j = i + 1; j < intervals.Count; j++)
                {
                    second_interval = intervals[j];

                    variables_from_first = first_interval.GetVariables();
                    variables_from_second = second_interval.GetVariables();

                    // this will tell you if all numbers are either to the right or to the left of the variable
                    // ONLY IF there is one variable endpoint in one of the intervals and no variable endpoints in the other
                    all_on_one_side = first_interval.OneUnequalVariableButDeterminate(second_interval).all_on_one_side;
                    // and this will tell you, for two intervals with one variable endpoint each that differ from each other,
                    // if the numeric endpoints are sandwiched between the variable endpoints, i.e. (x, 3) and (4, y)
                    sandwiched = first_interval.TwoUnequalVariablesButDeterminate(second_interval).sandwiched;

                    if (!variables_from_first.SetEquals(variables_from_second) && !all_on_one_side && !sandwiched)
                        throw new Exception("cannot find the intersection of two intervals with variable endpoints that have no obvious relationship: " + first_interval.ToString() + ", " + second_interval.ToString());

                    // if it's disjoint, then the intersection is empty
                    if (first_interval.IsDisjoint(second_interval))
                    {
                        return new List<Interval> { new Interval() };
                    }
                    first_interval = Intersect_Two_Intervals();
                }
            }

            return new List<Interval> { first_interval };

            // finds the intersection of two of the intervals
            Interval Intersect_Two_Intervals()
            {
                Interval my_interval = new Interval();

                if (first_interval.ContainsOnlyOneNumber())
                {
                    if (first_interval.Minimum is string)
                    {
                        if (second_interval.Contains(first_interval.Minimum as string))
                        {
                            my_interval.Minimum = first_interval.Minimum;
                            my_interval.Maximum = first_interval.Maximum;
                            my_interval.LeftType = EndTypeEnum.closed;
                            my_interval.RightType = EndTypeEnum.closed;
                        }
                        return my_interval; // return either the interval with one element or an empty interval

                    }
                    else
                    {
                        if (second_interval.Contains(Convert.ToDouble(first_interval.Minimum)))
                        {
                            my_interval.Minimum = first_interval.Minimum;
                            my_interval.Maximum = first_interval.Maximum;
                            my_interval.LeftType = EndTypeEnum.closed;
                            my_interval.RightType = EndTypeEnum.closed;
                        }
                        return my_interval;
                    }
                }

                if (second_interval.ContainsOnlyOneNumber())
                {
                    if (second_interval.Minimum is string)
                    {
                        if (first_interval.Contains(second_interval.Minimum as string))
                        {
                            my_interval.Minimum = second_interval.Minimum;
                            my_interval.Maximum = second_interval.Maximum;
                            my_interval.LeftType = EndTypeEnum.closed;
                            my_interval.RightType = EndTypeEnum.closed;
                        }
                        return my_interval;
                    }
                    else
                    {
                        if (first_interval.Contains(Convert.ToDouble(second_interval.Minimum)))
                        {
                            my_interval.Minimum = second_interval.Minimum;
                            my_interval.Maximum = second_interval.Maximum;
                            my_interval.LeftType = EndTypeEnum.closed;
                            my_interval.RightType = EndTypeEnum.closed;
                        }
                        return my_interval;
                    }
                }

                if (all_on_one_side || sandwiched)
                {
                    // in the case of an intersection, two intervals that are similar to (x, 3) and (3, 5)
                    // will only have a non-empty intersection if they both contain 3, which is the case if they overlap
                    // which they definitely do in this part of the code since if they didn't overlap, they would be disjoint

                    if (first_interval.Minimum is string || second_interval.Maximum is string)
                    {
                        my_interval.Minimum = first_interval.Maximum;
                        my_interval.Maximum = first_interval.Maximum;
                        my_interval.LeftType = EndTypeEnum.closed;
                        my_interval.RightType = EndTypeEnum.closed;

                        return my_interval;
                    }
                    if (first_interval.Maximum is string || second_interval.Minimum is string)
                    {
                        my_interval.Minimum = first_interval.Minimum;
                        my_interval.Maximum = first_interval.Minimum;
                        my_interval.LeftType = EndTypeEnum.closed;
                        my_interval.RightType = EndTypeEnum.closed;

                        return my_interval;
                    }
                }

                if (variables_from_first.Count > 0)
                {
                    if (variables_from_first.Count == 1)
                    {
                        string endpoint = variables_from_first.ElementAt(0);

                        if (endpoint == first_interval.Minimum.ToString() && endpoint == second_interval.Minimum.ToString())
                        {
                            // two intervals of the form (x, a) and (x, b)... or [x, a) and (x, b], [x, a] and [x, b], etc.
                            // where a and b are real numbers
                            my_interval.Minimum = endpoint;
                            double min_max = Math.Min(Convert.ToDouble(first_interval.Maximum), Convert.ToDouble(second_interval.Maximum));
                            my_interval.Maximum = min_max; // the upper limit is the smaller of a and b

                            if (first_interval.LeftType == EndTypeEnum.closed && second_interval.LeftType == EndTypeEnum.closed)
                                my_interval.LeftType = EndTypeEnum.closed;

                            if (min_max == Convert.ToDouble(first_interval.Maximum) && first_interval.RightType == EndTypeEnum.closed)
                                my_interval.RightType = EndTypeEnum.closed;
                            else if (min_max == Convert.ToDouble(second_interval.Maximum) && second_interval.RightType == EndTypeEnum.closed)
                                my_interval.RightType = EndTypeEnum.closed;
                        }

                        if ((endpoint == first_interval.Minimum.ToString() && endpoint == second_interval.Maximum.ToString()) || (endpoint == first_interval.Maximum.ToString() && endpoint == second_interval.Minimum.ToString()))
                        {
                            // this would be the case with two intervals of the form (a, x) and (x, b)... or [a, x] and [x, b], [a, x) and [x, b], etc.
                            // where a and b are real numbers -  in this case, the intersection will only be non-empty if both intervals contain x

                            if (first_interval.Contains(endpoint) && second_interval.Contains(endpoint))
                            {
                                my_interval.Minimum = endpoint;
                                my_interval.Maximum = endpoint;
                                my_interval.LeftType = EndTypeEnum.closed;
                                my_interval.RightType = EndTypeEnum.closed;
                            }
                        }

                        if (endpoint == first_interval.Maximum.ToString() && endpoint == second_interval.Maximum.ToString())
                        {
                            // two intervals of the form (a, x) and (b, x)... or [a, x) and (b, x], [a, x] and [b, x], etc.
                            // where a and b are real numbers

                            my_interval.Maximum = endpoint;
                            double max_min = Math.Max(Convert.ToDouble(first_interval.Minimum), Convert.ToDouble(second_interval.Minimum));
                            my_interval.Minimum = max_min; // the lower limit is the larger of a and b

                            if (first_interval.RightType == EndTypeEnum.closed && second_interval.RightType == EndTypeEnum.closed)
                                my_interval.RightType = EndTypeEnum.closed;

                            if (max_min == Convert.ToDouble(first_interval.Minimum) && first_interval.LeftType == EndTypeEnum.closed)
                                my_interval.LeftType = EndTypeEnum.closed;
                            else if (max_min == Convert.ToDouble(second_interval.Minimum) && second_interval.LeftType == EndTypeEnum.closed)
                                my_interval.LeftType = EndTypeEnum.closed;
                        }
                    }

                    if (variables_from_first.Count == 2)
                    {
                        my_interval.Minimum = first_interval.Minimum; // two intervals with the same two variable endpoints will both be of the form (x, y), (x, y], [x, y), or [x, y]
                        my_interval.Maximum = first_interval.Maximum; // so the intersection will have the same two endpoints and we just need to figure out the end types

                        if (first_interval.LeftType == EndTypeEnum.closed && second_interval.LeftType == EndTypeEnum.closed)
                            my_interval.LeftType = EndTypeEnum.closed;

                        if (first_interval.RightType == EndTypeEnum.closed && second_interval.RightType == EndTypeEnum.closed)
                            my_interval.RightType = EndTypeEnum.closed;
                    }

                    return my_interval;
                }

                double first_min = Convert.ToDouble(first_interval.Minimum);
                double first_max = Convert.ToDouble(first_interval.Maximum);
                double second_min = Convert.ToDouble(second_interval.Minimum);
                double second_max = Convert.ToDouble(second_interval.Maximum);

                double min_maximum = Math.Min(first_max, second_max);
                double max_minimum = Math.Max(first_min, second_min);
                my_interval.Minimum = max_minimum;
                my_interval.Maximum = min_maximum;

                if (first_interval.Contains(Convert.ToDouble(my_interval.Minimum)) && second_interval.Contains(Convert.ToDouble(my_interval.Minimum)))
                    my_interval.LeftType = EndTypeEnum.closed;
                else
                    my_interval.LeftType = EndTypeEnum.open;

                if (first_interval.Contains(Convert.ToDouble(my_interval.Maximum)) && second_interval.Contains(Convert.ToDouble(my_interval.Maximum)))
                    my_interval.RightType = EndTypeEnum.closed;
                else
                    my_interval.RightType = EndTypeEnum.open;

                return my_interval;
            }
        }

    }
}
