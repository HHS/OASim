using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    public static class ValidationFunctions
    {

        //Select/Filter/General object moving

        public static List<MRBooleanExpression> MRExpressionList_SelectFiltersWithName(List<MRBooleanExpression> input_list
                                                                                     , string field_name)
        {
            List<MRBooleanExpression> filtered_expression_list = input_list.Where(expression => expression.FieldNames.Contains(field_name)).
                                                                            Select(expression => new MRBooleanExpression(expression)).ToList();
            return filtered_expression_list;
        }

        static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByName(List<MRBooleanExpression> input_list
                                                                                     , string field_name)
        {
            List<MRBooleanExpression> reduced_expression_list = input_list.Select(expression => new MRBooleanExpression(expression)).ToList();

            reduced_expression_list.ForEach(expression =>
            {
                expression.NumericPairs.Remove(field_name);
                expression.CategoricalPairs.Remove(field_name);
                expression.BooleanPairs.Remove(field_name);
                expression.FieldNames.Remove(field_name);
            });
            reduced_expression_list = reduced_expression_list.Distinct().ToList();

            return reduced_expression_list;
        }

        static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByType(List<MRBooleanExpression> input_list
                                                                                     , string field_type = "Numeric")
        {
            //List<MRBooleanExpression> reduced_expression_list = new List<MRBooleanExpression>();
            List<MRBooleanExpression> reduced_expression_list = input_list.Select(expression => new MRBooleanExpression(expression)).ToList();

            foreach (MRBooleanExpression expression in reduced_expression_list)
            {
                if (field_type.Equals("Numeric"))
                {
                    ICollection<string> NumericKeys = expression.NumericPairs.Keys;
                    expression.FieldNames.RemoveWhere(qqq => NumericKeys.Contains(qqq));
                    expression.NumericPairs.Clear();
                }
                if (field_type.Equals("Categorical"))
                {
                    ICollection<string> CategoricalKeys = expression.CategoricalPairs.Keys;
                    expression.FieldNames.RemoveWhere(qqq => CategoricalKeys.Contains(qqq));
                    expression.CategoricalPairs.Clear();
                }
                if (field_type.Equals("Boolean"))
                {
                    ICollection<string> BooleanNames = expression.BooleanPairs.Keys;
                    expression.FieldNames.RemoveWhere(qqq => BooleanNames.Contains(qqq));
                    expression.BooleanPairs.Clear();
                }
            }
            return reduced_expression_list.Distinct().ToList();
        }

        static public List<string> MRExpressionList_GetNumericColumnNames(List<MRBooleanExpression> numeric_reduced)
        {
            List<string> numeric_column_names = new List<string>();

            foreach (MRBooleanExpression num_tiers in numeric_reduced)
            {

                numeric_column_names.AddRange(num_tiers.NumericPairs.Keys);
            }

            return numeric_column_names.Distinct().ToList();
        }

        static public Dictionary<string, HashSet<string>> GetAllCatBoolFieldsLevels(List<MRBooleanExpression> input_list
                                                                                        , Dictionary<string, HashSet<string>> AllFieldsList)
        {

            Dictionary<string, HashSet<string>> CategoricalValues = new Dictionary<string, HashSet<string>>();

            List<string> cat_names = input_list.SelectMany(item => item.CategoricalPairs.Keys).
                                                Distinct().ToList();

            CategoricalValues = AllFieldsList.Where(item => cat_names.Any(names => names.Equals(item.Key))).
                                               ToDictionary(item => item.Key, item => item.Value);

            List<string> bool_names = input_list.SelectMany(item => item.BooleanPairs.Keys).
                                                 Distinct().ToList();

            foreach (string logical_name in bool_names)
            {

                CategoricalValues[logical_name] = new HashSet<string> { "true", "false" };

            };

            return CategoricalValues;
        }


        static public List<MRBooleanExpression> BoolParamToCatParam(List<MRBooleanExpression> expressions
                                                                    , bool Add_Value = true)
        {

            foreach (MRBooleanExpression expression in expressions)
            {
                if (expression.BooleanPairs.Count > 0)
                {
                    foreach (string bool_name in expression.BooleanPairs.Keys.ToList())
                    {
                        if (Add_Value)
                        {
                            expression.CategoricalPairs.Add(bool_name, new HashSet<string> { "true" });
                        }
                        else
                        {
                            expression.CategoricalPairs.Remove(bool_name);
                        }
                        expression.BooleanPairs.Clear();
                    }
                }
            }
            return expressions;
        }

        static public List<Dictionary<string, HashSet<string>>> CategoricalPairsToList(List<MRBooleanExpression> MRB_list)
        {

            List<Dictionary<string, HashSet<string>>> cat_pairs_return = new List<Dictionary<string, HashSet<string>>>();
            foreach (MRBooleanExpression expression in MRB_list)
            {
                cat_pairs_return.Add(expression.CategoricalPairs);
            }
            return cat_pairs_return;
        }

        //Interval specific
        public class multid_interval
        {
            public Dictionary<string, Interval> intervals { get; set; }
        }

        static public Dictionary<string, Interval> MultiDimensionIntersection(Dictionary<string, Interval> reference_tier
                                                                            , Dictionary<string, Interval> compare_tier
                                                                            )
        {

            Dictionary<string, Interval> intersect_result = new Dictionary<string, Interval>();
            Dictionary<string, Interval> longer_tier = new Dictionary<string, Interval>();
            Dictionary<string, Interval> shorter_tier = new Dictionary<string, Interval>();

            //TODO: figure out how to get the multid_interval to inherit the dictionary.Count...
            if (reference_tier.Count >= compare_tier.Count)
            {
                longer_tier = reference_tier;
                shorter_tier = compare_tier;
            }
            else {
                longer_tier = compare_tier;
                shorter_tier = reference_tier;
            }
            //If all of the shorter keys are in the longer list of keys
            if (!shorter_tier.Keys.Except(longer_tier.Keys).Any())
            {
                foreach (string interval_name in longer_tier.Keys)
                {
                    List<Interval> interval_holder = new List<Interval>();
                    interval_holder.Add(longer_tier[interval_name]);
                    if (shorter_tier.ContainsKey(interval_name))
                    {
                        interval_holder.Add(shorter_tier[interval_name]);
                        intersect_result.Add(interval_name
                                            , Interval.Intersect(interval_holder)[0]);
                    }
                    else {
                        intersect_result.Add(interval_name
                                            , longer_tier[interval_name]);
                    }
                }
                //If the intersection in any dimension is empty the multi-dim intersection is empty
                if (intersect_result.Values.Any(item => item.IsEmpty())) {
                    intersect_result = new Dictionary<string, Interval>();
                }
            }
            return intersect_result;
        }

    //    public static bool Are_Adjacent(Dictionary<string, Interval> reference_tier
    //                                    , Dictionary<string, Interval> compare_tier
    //                                    )
    //    {
    //        Dictionary<string, Interval> intersect_result = new Dictionary<string, Interval>();
    //        Dictionary<string, Interval> longer_tier = new Dictionary<string, Interval>();
    //        Dictionary<string, Interval> shorter_tier = new Dictionary<string, Interval>();
    //
    //        if (reference_tier.Count >= compare_tier.Count)
    //        {
    //            longer_tier = reference_tier;
    //            shorter_tier = compare_tier;
    //        }
    //        else
    //        {
    //            longer_tier = compare_tier;
    //            shorter_tier = reference_tier;
    //        }
    //
    //        double min_maximum = Math.Min(interval1.Maximum, interval2.Maximum);
    //        double max_minimum = Math.Max(interval1.Minimum, interval2.Minimum);
    //        bool first_is_min_max = false;
    // 
    //        if (min_maximum == interval1.Maximum)
    //        {
    //            first_is_min_max = true;
    //        }
    // 
    //        if (!interval1.IsDisjoint(interval2))
    //        {
    //            return true;
    //        }
    //        else if (min_maximum == max_minimum && ((first_is_min_max && (interval1.RightType == EndTypeEnum.closed || interval2.LeftType == EndTypeEnum.closed)) || (!first_is_min_max && (interval1.LeftType == EndTypeEnum.closed || interval2.RightType == EndTypeEnum.closed))))
    //        {
    //            return true;
    //        }
    //        else
    //        {
    //            return false;
    //        }
    //    }


        static public List<Dictionary<string, Interval>> MultiDimensionDisjointUnion(Dictionary<string, Interval> reference_tier
                                                                                     , Dictionary<string, Interval> compare_tier
                                                                                     )
        {

            Dictionary<string, Interval> intersection_result = new Dictionary<string, Interval>();

            intersection_result = MultiDimensionIntersection(reference_tier, compare_tier);

            List<Dictionary<string, Interval>> union_result = new List<Dictionary<string, Interval>>();
            

            Dictionary<string, List<Interval>> per_var_union = new Dictionary<string, List<Interval>>();

            Dictionary<string, Interval> longer_tier = new Dictionary<string, Interval>();
            Dictionary<string, Interval> shorter_tier = new Dictionary<string, Interval>();

            if (reference_tier.Count >= compare_tier.Count)
            {
                longer_tier = reference_tier;
                shorter_tier = compare_tier;
            }
            else
            {
                longer_tier = compare_tier;
                shorter_tier = reference_tier;
            }


            int matching_dimensions = 0;

            foreach (string numeric_var in shorter_tier.Keys)
            {
                if (reference_tier[numeric_var].IsEqual(compare_tier[numeric_var]))
                {
                    matching_dimensions++;
                }
            }
            if(longer_tier.Count == shorter_tier.Count)
            {
                if (matching_dimensions == reference_tier.Count)
                {
                    union_result.Add(reference_tier);
                    return union_result;
                }
                if (matching_dimensions != reference_tier.Count - 1)
                {
                    union_result.Add(reference_tier);
                    union_result.Add(compare_tier);
                    return union_result;
                }
            }
            else
            {
                if (matching_dimensions != shorter_tier.Count)
                {
                    union_result.Add(reference_tier);
                    union_result.Add(compare_tier);
                    return union_result;
                }
            }
            

            Dictionary<string, Interval> interval_tier_holder = new Dictionary<string, Interval>();
            foreach (string numeric_var in shorter_tier.Keys)
            {
                if (reference_tier[numeric_var].IsEqual(compare_tier[numeric_var]))
                {
                    interval_tier_holder.Add(numeric_var, reference_tier[numeric_var]);
                }
                if (!reference_tier[numeric_var].IsEqual(compare_tier[numeric_var]))
                {
                    List<Interval> inteval_holders = new List<Interval> { reference_tier[numeric_var], compare_tier[numeric_var] };
                    List<Interval> union_holder = Interval.Union(inteval_holders);
                    if(union_holder.Count == 1)
                    {
                        interval_tier_holder.Add(numeric_var, union_holder[0]);
                    }
                }
            }

            if (longer_tier.Count > shorter_tier.Count)
            {
                foreach (string numeric_var in longer_tier.Keys)
                {
                    if (!interval_tier_holder.ContainsKey(numeric_var))
                    {
                        interval_tier_holder.Add(numeric_var, new Interval(Interval.EndTypeEnum.open
                                                                           , double.NegativeInfinity
                                                                           , double.PositiveInfinity
                                                                           , Interval.EndTypeEnum.open));
                    }
                }
            }

            union_result.Add(interval_tier_holder);
            return union_result;



            //    Dictionary<string, Interval> longer_tier = new Dictionary<string, Interval>();
            //    Dictionary<string, Interval> shorter_tier = new Dictionary<string, Interval>();
            //
            //    //TODO: figure out how to get the multid_interval to inherit the dictionary.Count...
            //    if (reference_tier.Count >= compare_tier.Count)
            //    {
            //        longer_tier = reference_tier;
            //        shorter_tier = compare_tier;
            //    }
            //    else
            //    {
            //        longer_tier = compare_tier;
            //        shorter_tier = reference_tier;
            //    }
            //    //If all of the shorter keys are in the longer list of keys
            //    if (!shorter_tier.Keys.Except(longer_tier.Keys).Any())
            //    {
            //        foreach (string interval_name in longer_tier.Keys)
            //        {
            //            List<Interval> interval_holder = new List<Interval>();
            //            interval_holder.Add(longer_tier[interval_name]);
            //            if (shorter_tier.ContainsKey(interval_name))
            //            {
            //                interval_holder.Add(shorter_tier[interval_name]);
            //                intersect_result.Add(interval_name
            //                                    , Interval.Intersect(interval_holder)[0]);
            //            }
            //            else
            //            {
            //                intersect_result.Add(interval_name
            //                                    , new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity
            //                                                 , double.PositiveInfinity, Interval.EndTypeEnum.open));
            //            }
            //        }
            //        //If the intersection in any dimension is empty the multi-dim intersection is empty
            //        if (intersect_result.Values.Any(item => item.IsEmpty()))
            //        {
            //            intersect_result = new Dictionary<string, Interval>();
            //        }
            //    }
            //    return intersect_result;

        }

        static public List<List<Interval.EndTypeEnum>> IntervalEndTypePermutations(int dimension_n
                                                                                   , int open_n)
        {
            List<Interval.EndTypeEnum> permuted_endtypes = new List<Interval.EndTypeEnum>();
            List<List<Interval.EndTypeEnum>> smallest_endpoint = new List<List<Interval.EndTypeEnum>>();

            if (dimension_n.Equals(2) && open_n.Equals(1))
            {
                List<Interval.EndTypeEnum> open_closed = new List<Interval.EndTypeEnum> { Interval.EndTypeEnum.open, Interval.EndTypeEnum.closed };
                List<Interval.EndTypeEnum> closed_open = new List<Interval.EndTypeEnum> { Interval.EndTypeEnum.closed, Interval.EndTypeEnum.open };
                smallest_endpoint.Add(open_closed);
                smallest_endpoint.Add(closed_open);
                return smallest_endpoint;
            }
            else
            {
                List<List<Interval.EndTypeEnum>> hhhhm = IntervalEndTypePermutations(dimension_n, open_n - 1);
                return hhhhm;
            }

        }
        static public List<string> permutations(string text, List<string> result, int numberOfDigits, int numberOfChars)
        {
            //List<string> holder = new List<string>();
            if (numberOfDigits > 0)
                for (int j = 0; j < numberOfChars; j++)
                    permutations(text + j.ToString(), result, numberOfDigits - 1, numberOfChars);
            else result.Add(text);
            return result;
        }


        static public List<Dictionary<string, Interval>> DecomposeRightCloseMultiDInterval(Dictionary<string, Interval> right_closed_interval)
        {
            List<Dictionary<string, Interval>> decomposed_results = new List<Dictionary<string, Interval>>();

            List<string> interval_dimension_names = new List<string>(right_closed_interval.Keys.ToList());
            List<string> closed_dimension_names = new List<string>();
            List<string> open_dimension_names = new List<string>();

            foreach (string num_var in interval_dimension_names)
            {
                if (right_closed_interval[num_var].RightType.Equals(Interval.EndTypeEnum.closed))
                {
                    closed_dimension_names.Add(num_var);
                } else
                {
                    open_dimension_names.Add(num_var);
                }
            }
            //decomposed_results.Add(interior);

            List<string> result_dummy = new List<string>();

            List<string> end_point_perms = permutations("", result_dummy, closed_dimension_names.Count, 2);

            foreach(string end_point_combo in end_point_perms)
            {
                int i = 0;
                Dictionary<string, Interval> interval_holder = new Dictionary<string, Interval>();
                foreach (string num_var in closed_dimension_names)
                {
                    interval_holder.Add(num_var, new Interval(right_closed_interval[num_var]));

                    if (end_point_combo[i].Equals('0'))
                    {
                        interval_holder[num_var].RightType = Interval.EndTypeEnum.open;
                    }
                    else if (end_point_combo[i].Equals('1'))
                    {
                        interval_holder[num_var].RightType = Interval.EndTypeEnum.closed;
                        interval_holder[num_var].Minimum = interval_holder[num_var].Maximum;
                        interval_holder[num_var].LeftType = Interval.EndTypeEnum.closed;
                    }
                    i++;
                }
                decomposed_results.Add(interval_holder);
            }

            foreach(string open_interval in open_dimension_names)
            {
                foreach(Dictionary<string, Interval> num_interval in decomposed_results)
                {
                    num_interval.Add(open_interval, right_closed_interval[open_interval]);
                }
            }

        //    Dictionary<string, Interval> boundaries = new Dictionary<string, Interval>();
        //    foreach (string num_var in closed_dimension_names)
        //    {
        //        boundaries.Add(num_var, right_closed_interval[num_var]);
        //    }
        //
        //
        //    foreach (string num_var in closed_dimension_names)
        //    {
        //        for (int i = 1; i < closed_dimension_names.Count(); i++)
        //        {
        //
        //        }
        //    }
        //
        //
        //
        //    //Point
        //    Dictionary<string, Interval> point = new Dictionary<string, Interval>();
        //    bool add_point = true;
        //    foreach (string num_var in interval_dimension_names)
        //    {
        //        if (right_closed_interval[num_var].Maximum.Equals(double.PositiveInfinity) &&
        //            right_closed_interval[num_var].RightType.Equals(Interval.EndTypeEnum.open))
        //        {
        //            add_point = false;
        //            break;
        //        }
        //        Interval interval_holder = new Interval(right_closed_interval[num_var]);
        //        point.Add(num_var, interval_holder);
        //
        //        point[num_var].LeftType = Interval.EndTypeEnum.closed;
        //        point[num_var].Minimum = point[num_var].Maximum;
        //        point[num_var].RightType = Interval.EndTypeEnum.closed;
        //    }
        //    if (add_point)
        //    {
        //        decomposed_results.Add(point);
        //    }
        //
        //    //Edges and sides
        //    //List<Dictionary<string, Interval>> edges = new List<Dictionary<string, Interval>>();
        //    //List<Dictionary<string, Interval>> sides = new List<Dictionary<string, Interval>>();
        //    foreach (string num_var in interval_dimension_names)
        //    {
        //        Dictionary<string, Interval> edge = new Dictionary<string, Interval>();
        //        Dictionary<string, Interval> side = new Dictionary<string, Interval>();
        //        foreach (string num_var_inner in interval_dimension_names)
        //        {
        //            Interval interval_holder_edge = new Interval(right_closed_interval[num_var_inner]);
        //            edge.Add(num_var_inner, interval_holder_edge);
        //
        //            Interval interval_holder_side = new Interval(right_closed_interval[num_var_inner]);
        //            side.Add(num_var_inner, interval_holder_side);
        //
        //            if (num_var.Equals(num_var_inner))
        //            {
        //                edge[num_var_inner].RightType = Interval.EndTypeEnum.open;
        //
        //                side[num_var_inner].LeftType = Interval.EndTypeEnum.closed;
        //                side[num_var_inner].Minimum = side[num_var_inner].Maximum;
        //                side[num_var_inner].RightType = Interval.EndTypeEnum.closed;
        //            }
        //            else
        //            {
        //                edge[num_var_inner].LeftType = Interval.EndTypeEnum.closed;
        //                edge[num_var_inner].Minimum = edge[num_var_inner].Maximum;
        //                edge[num_var_inner].RightType = Interval.EndTypeEnum.closed;
        //
        //                side[num_var_inner].RightType = Interval.EndTypeEnum.open;
        //            }
        //        }
        //
        //        decomposed_results.Add(edge);
        //        decomposed_results.Add(side);
        //    }
            return decomposed_results;
        }




        static public multid_interval MutiDimTester(int dummy) {

            Dictionary<string, Interval> ref_test = new Dictionary<string, Interval>{
                { "A", new Interval(Interval.EndTypeEnum.closed, 0, 10, Interval.EndTypeEnum.open)}
                ,{ "B", new Interval(Interval.EndTypeEnum.closed, 15, 25, Interval.EndTypeEnum.closed)}
                ,{ "C", new Interval(Interval.EndTypeEnum.closed, 50, 60, Interval.EndTypeEnum.open)}
                ,{ "D", new Interval(Interval.EndTypeEnum.closed, 500,515, Interval.EndTypeEnum.open)}
                };
            Dictionary<string, Interval> com_test = new Dictionary<string, Interval>{
                { "A", new Interval(Interval.EndTypeEnum.closed, 6, 12, Interval.EndTypeEnum.open)}
                ,{ "B", new Interval(Interval.EndTypeEnum.open, 24, 35, Interval.EndTypeEnum.open)}
                ,{ "C", new Interval(Interval.EndTypeEnum.closed, 55, 110, Interval.EndTypeEnum.open)}
                ,{ "F", new Interval(Interval.EndTypeEnum.closed, 505, 517, Interval.EndTypeEnum.open)}
                ,{ "E", new Interval(Interval.EndTypeEnum.closed, 50, 60, Interval.EndTypeEnum.open)}
                };

            multid_interval int_result = new multid_interval();
            int_result.intervals = MultiDimensionIntersection(ref_test
                                                             ,com_test);
            return int_result;
        }

        static public Dictionary<MRBooleanExpression, List<Interval>> CollectIntervalsPerCategoricalCombo(List<MRBooleanExpression> reduced_list
                                                                                                   ,List<MRBooleanExpression> full_list
                                                                                                   ,string interval_name) {
            Dictionary<MRBooleanExpression, List<Interval>> intervals_per_expression = new Dictionary<MRBooleanExpression, List<Interval>>();

            foreach (MRBooleanExpression reduced_expressions in reduced_list)
            {
                intervals_per_expression.Add(reduced_expressions
                                             ,full_list.Where(expression => expression.SubExpressionEquals(reduced_expressions, interval_name))
                                                       .SelectMany(qqq => qqq.NumericPairs.Where(zzz => zzz.Key == interval_name)
                                                                                          .Select(www => www.Value))
                                                       .ToList());
            }
            return intervals_per_expression;
        }

        static public Dictionary<MRBooleanExpression, Dictionary<string, bool>> IsCompleteAndDisjoint(Dictionary<MRBooleanExpression
                                                                                                      ,List<Interval>> collected_intervals) {

            Dictionary<MRBooleanExpression, Dictionary<string, bool>> CD_Dictionary = new Dictionary<MRBooleanExpression, Dictionary<string, bool>>();

            foreach (MRBooleanExpression expression in collected_intervals.Keys) {

                Dictionary<string, bool> CD_bool_dictionary = new Dictionary<string, bool>();

                CD_bool_dictionary.Add("Disjoint", Interval.AllAreDisjoint(collected_intervals[expression]));
                CD_bool_dictionary.Add("Complete", Interval.IsComplete(Interval.Union(collected_intervals[expression])));

                CD_Dictionary.Add(expression
                                  ,CD_bool_dictionary);
            }
            return CD_Dictionary;
        }


        static public Dictionary<MRBooleanExpression, Dictionary<string, bool>> Validate_Intervals(List<MRBooleanExpression> Allocation_List
                                                                                                   ,string interval_name)
        {
            List<MRBooleanExpression> interval_tiers = MRExpressionList_SelectFiltersWithName(Allocation_List
                                                                                              ,interval_name);

            List<MRBooleanExpression> category_only_tiers = MRExpressionList_ReduceFiltersByName(interval_tiers
                                                                                                 ,interval_name);

            Dictionary<MRBooleanExpression, List<Interval>> all_intervals_per_expression = CollectIntervalsPerCategoricalCombo(category_only_tiers
                                                                                                                               ,interval_tiers
                                                                                                                               ,interval_name);

            Dictionary<MRBooleanExpression, Dictionary<string, bool>> intervals_CAD = IsCompleteAndDisjoint(all_intervals_per_expression);

            
            foreach (MRBooleanExpression expression in intervals_CAD.Keys.ToList()) {
         
                if (intervals_CAD[expression].All(item => item.Value == true)){
                    intervals_CAD.Remove(expression);
                }
            }

            return intervals_CAD;
        }
            
        //Categorical specific

            //Combinations
        static public IEnumerable<IEnumerable<T>> CartesianProduct<T>(this IEnumerable<IEnumerable<T>> sequences)
        {
            IEnumerable<IEnumerable<T>> emptyProduct = new[] { Enumerable.Empty<T>() };
            return sequences.Aggregate(
                emptyProduct,
                (accumulator, sequence) =>
                    from accseq in accumulator
                    from item in sequence
                    select accseq.Concat(new[] { item })
                );
        }

        static public List<Dictionary<string, HashSet<T>>> GetCartesianProduct<T>(Dictionary<string, HashSet<T>> input_dictionary) {

            List<IEnumerable<T>> combo_Tester = input_dictionary.Select(item => item.Value).CartesianProduct().ToList();
            List<Dictionary<string, HashSet<T>>> output_list = new List<Dictionary<string, HashSet<T>>>();

            foreach (IEnumerable<T> combo in combo_Tester) {
                int i = 0;
                Dictionary<string, HashSet<T>> output_dictionary = new Dictionary<string, HashSet<T>>();

                foreach (string key in input_dictionary.Keys) {
                    HashSet<T> output_hashset = new HashSet<T>();

                    output_hashset.Add(combo.ElementAt(i));
                    output_dictionary.Add(key, output_hashset);
                    i++;
                }
                output_list.Add(output_dictionary);
            }
            return output_list;
        }

        static public IEnumerable<IEnumerable<T>> GetPowerSet<T>(List<T> list)
        {
            return from m in Enumerable.Range(0, 1 << list.Count)
                   select
                       from i in Enumerable.Range(0, list.Count)
                       where (m & (1 << i)) != 0
                       select list[i];
        }


        static public List<Dictionary<string, HashSet<string>>> findSubPowersets(Dictionary<string, HashSet<string>> fields)
        {
            List<string> field_names = fields.Select(item => item.Key).ToList();

            IEnumerable<IEnumerable<string>> power_set_tester = GetPowerSet(field_names);

            
            List<Dictionary<string, HashSet<string>>> holder_list = new List<Dictionary<string, HashSet<string>>>();

            for (int i = 1; i < power_set_tester.Count(); i++)
            {
                Dictionary<string, HashSet<string>> field_holder = new Dictionary<string, HashSet<string>>();
                var values = power_set_tester.ElementAt(i).Where(item => fields.ContainsKey(item)).Select(item => fields[item]);
                for (int j = 0; j < values.Count(); j++)
                {
                    field_holder.Add(power_set_tester.ElementAt(i).ElementAt(j),
                        values.ElementAt(j));
                }
                holder_list.Add(field_holder);
            }
            return holder_list;
        }

        static public List<Dictionary<string, HashSet<string>>> FindAllFactorCombos(Dictionary<string, HashSet<string>> fields)
        {
            List<Dictionary<string, HashSet<string>>> field_combos = findSubPowersets(fields);
            field_combos = field_combos.OrderBy(item => item.Count()).ToList();

            List<Dictionary<string, HashSet<string>>> value_combos = new List<Dictionary<string, HashSet<string>>>();

            foreach (Dictionary<string, HashSet<string>> field in field_combos)
            {

                value_combos.AddRange(GetCartesianProduct(field));
            }

            return value_combos;
        }



        static public List<Dictionary<string, HashSet<string>>> Compare_Sub_Tiers(List<Dictionary<string, HashSet<string>>> cat_tiers) {

            List<Dictionary<string, HashSet<string>>> multi_combos = new List<Dictionary<string, HashSet<string>>>();

            foreach (Dictionary<string, HashSet<string>> initial_tier in cat_tiers) {

                multi_combos.AddRange(cat_tiers.Where(dict => dict.Count > initial_tier.Count &&
                                                              initial_tier.Keys.All(init => dict.ContainsKey(init) &&
                                                                                            dict[init].SetEquals(initial_tier[init]))));
            }
            return multi_combos.Distinct().ToList();
        }

        static public List<Dictionary<string, HashSet<string>>> Compare_Two_Sub_Tiers_up(List<Dictionary<string, HashSet<string>>> matched
                                                                                      , List<Dictionary<string, HashSet<string>>> remaining)
        {

            List<Dictionary<string, HashSet<string>>> result_set = new List<Dictionary<string, HashSet<string>>>(remaining);

            foreach (Dictionary<string, HashSet<string>> initial_tier in matched)
            {

                result_set.RemoveAll(item => item.Count >= initial_tier.Count &&
                                            initial_tier.Keys.All(init => item.ContainsKey(init) &&
                                                                  item[init].SetEquals(initial_tier[init])));
            }
            return result_set.Distinct().ToList();
        }

        static public List<Dictionary<string, HashSet<string>>> Compare_Two_Sub_Tiers_keep(List<Dictionary<string, HashSet<string>>> matched
                                                                                          , List<Dictionary<string, HashSet<string>>> remaining)
        {

            List<Dictionary<string, HashSet<string>>> result_set = new List<Dictionary<string, HashSet<string>>>();

            foreach (Dictionary<string, HashSet<string>> initial_tier in matched)
            {

                result_set.AddRange(remaining.Where(item => item.Count >= initial_tier.Count &&
                                            initial_tier.Keys.All(init => item.ContainsKey(init) &&
                                                                  item[init].SetEquals(initial_tier[init]))));

            }
            return result_set.Distinct().ToList();
        }

        static public List<Dictionary<string, HashSet<string>>> Compare_Two_Sub_Tiers_down(List<Dictionary<string, HashSet<string>>> matched
                                                                                           , List<Dictionary<string, HashSet<string>>> remaining)
        {

            List<Dictionary<string, HashSet<string>>> result_set = new List<Dictionary<string, HashSet<string>>>(remaining);

            foreach (Dictionary<string, HashSet<string>> initial_tier in matched)
            {

                result_set.RemoveAll(item => item.Count < initial_tier.Count &&
                                            item.Keys.All(init => initial_tier.ContainsKey(init) &&
                                                                  initial_tier[init].SetEquals(item[init])));
            }
            return result_set.Distinct().ToList();
        }


        static public Dictionary<string, List<Dictionary<string, Interval>>> FindIntersectionsOtherTiers(Dictionary<string, Interval> Reference_Num_Tier
                                                                                                         , List<Dictionary<string, Interval>> The_Other_Tiers
                                                                                                         ) {

            Dictionary<string, List<Dictionary<string, Interval>>> intersections_by_variable = new Dictionary<string, List<Dictionary<string, Interval>>>();
            
            foreach (string variable in Reference_Num_Tier.Keys) {

                List<Dictionary<string, Interval>> interval_collection = new List<Dictionary<string, Interval>>();
                Dictionary<string, Interval> numeric_combo_ref = new Dictionary<string, Interval>(Reference_Num_Tier);
                numeric_combo_ref.Remove(variable);

                foreach (Dictionary<string, Interval> numeric_combo in The_Other_Tiers)
                {
                    
                    Dictionary<string, Interval> numeric_combo_loop = new Dictionary<string, Interval>(numeric_combo);
                    if (numeric_combo.Count > 1)
                    {
                        numeric_combo_loop.Remove(variable);
                    }
                    Dictionary<string, Interval> intersect_result = MultiDimensionIntersection(numeric_combo_loop
                                                                        , numeric_combo_ref);
                    if (intersect_result.Count > 0) {
                        interval_collection.Add(intersect_result);
                        
                    }
                }
                if (interval_collection.Count > 0)
                {
                    intersections_by_variable.Add(variable, interval_collection);
                }
            }

            return intersections_by_variable;
        }

        public class IntersectionResult
        {
            public Dictionary<string, Interval> Interval_1 { get; set; }
            public Dictionary<string, Interval> Interval_2 { get; set; }
            public Dictionary<string, Interval> Intersection_Result { get; set; }

        }

        static public List<IntersectionResult> FindAllIntersections(List<Dictionary<string, Interval>> All_Tiers)
        {


            List<IntersectionResult> Result = new List<IntersectionResult>();

            for(int i = 0; i < All_Tiers.Count() - 1; i++){
                for(int j = i + 1; j < All_Tiers.Count(); j++)
                {
                    Dictionary<string, Interval> intersect_result = MultiDimensionIntersection(All_Tiers[i]
                                                                                               ,All_Tiers[j]);

                    if (intersect_result.Count > 0)
                    {
                        IntersectionResult loop_record = new IntersectionResult();
                        loop_record.Interval_1 = All_Tiers[i];
                        loop_record.Interval_2 = All_Tiers[j];
                        loop_record.Intersection_Result = intersect_result;
                        Result.Add(loop_record);
                    }
                }
            }
            return Result;
        }



        static public Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> CollectMultiDIntervalForFactorCombo(MRBooleanExpression factor_combo
                                                                                                                              ,List<MRBooleanExpression> tiers_with_intervals)
        {
            Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> output_holder = new Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>>();

            List<Dictionary<string, Interval>> interval_collection = new List<Dictionary<string, Interval>>();

            foreach (MRBooleanExpression tier_with_interval in tiers_with_intervals)
            {

                List<MRBooleanExpression> list_holder = new List<MRBooleanExpression>();
                list_holder.Add(tier_with_interval);

                List<MRBooleanExpression> removed_holder = MRExpressionList_ReduceFiltersByType(list_holder);

                if (removed_holder[0].Equals(factor_combo))
                {
                    interval_collection.Add(tier_with_interval.NumericPairs);
                }
            }
            output_holder.Add(factor_combo, interval_collection);
            return output_holder;
        }


        static public Dictionary<string, HashSet<Interval>> CollectIntervalEndPoints(List<Dictionary<string, Interval>> All_Tiers)
        {
            Dictionary<string, List<object>> all_cutpoints = new Dictionary<string, List<object>>();
            Dictionary<string, List<object>> all_cutpoints_distinct = new Dictionary<string, List<object>>();

            Dictionary<string, HashSet<Interval>> smallest_intervals = new Dictionary<string, HashSet<Interval>>();

            foreach (Dictionary<string, Interval> multid_interval in All_Tiers)
            {
                foreach (string numeric_var in multid_interval.Keys)
                {
                    List<object> cutpoints = new List<object> { multid_interval[numeric_var].Maximum, multid_interval[numeric_var].Minimum };

                    if (all_cutpoints.Keys.Contains(numeric_var))
                    {
                        all_cutpoints[numeric_var].AddRange(cutpoints);
                    }
                    else
                    {
                        all_cutpoints.Add(numeric_var, cutpoints);
                    }
                }
            }

            foreach (string numeric_var in all_cutpoints.Keys) {
                all_cutpoints_distinct.Add(numeric_var, all_cutpoints[numeric_var]);
                all_cutpoints_distinct[numeric_var].Add(double.NegativeInfinity);
                all_cutpoints_distinct[numeric_var].Add(double.PositiveInfinity);
                all_cutpoints_distinct[numeric_var] = all_cutpoints_distinct[numeric_var].Distinct().ToList();
                all_cutpoints_distinct[numeric_var].Sort();

                HashSet<Interval> interval_holder = new HashSet<Interval>();

                for (int i =0; i < all_cutpoints_distinct[numeric_var].Count - 1 ; i++)
                {

                    Interval.EndTypeEnum right_end_type = new Interval.EndTypeEnum();

                    if (all_cutpoints_distinct[numeric_var][i + 1].Equals(double.PositiveInfinity)) {
                        right_end_type = Interval.EndTypeEnum.open;
                    } else {
                        right_end_type = Interval.EndTypeEnum.closed;
                    }

                    interval_holder.Add(new Interval(Interval.EndTypeEnum.open
                                                     , all_cutpoints_distinct[numeric_var][i]
                                                     , all_cutpoints_distinct[numeric_var][i + 1]
                                                     , right_end_type));

                }
                smallest_intervals.Add(numeric_var, interval_holder);
            }
            return smallest_intervals;
        }

        static public Dictionary<string, Dictionary<string, List<object>>> CollectAllIntervalEndpoints(Dictionary<string, List<Dictionary<string, Interval>>> IntervalsForCutpoints)
        {

            Dictionary<string, Dictionary<string, List<object>>> all_cutpoints = new Dictionary<string, Dictionary<string, List<object>>>();

            foreach (string variable in IntervalsForCutpoints.Keys)
            {
                Dictionary<string, List<object>> other_var_cutpoints = new Dictionary<string, List<object>>();
                foreach (Dictionary<string, Interval> other_tier in IntervalsForCutpoints[variable])
                {
                    foreach (string other_var in other_tier.Keys)
                    {
                        List<object> cutpoints = new List<object> { other_tier[other_var].Maximum, other_tier[other_var].Minimum };

                        if (other_var_cutpoints.Keys.Contains(other_var))
                        {
                            other_var_cutpoints[other_var].AddRange(cutpoints);
                            other_var_cutpoints[other_var] = other_var_cutpoints[other_var].Distinct().ToList();
                            other_var_cutpoints[other_var].Sort();
                        }
                        else
                        {
                            other_var_cutpoints.Add(other_var, cutpoints);
                        }
                    }
                }
                all_cutpoints.Add(variable, other_var_cutpoints);
            }
            return all_cutpoints;
        }



        static public List<Dictionary<string, Interval>> findFirstUnion(List<Dictionary<string, Interval>> interval_list)
        {
            List<Dictionary<string, Interval>> entire_list = new List<Dictionary<string, Interval>>(interval_list);

            for (int i = 0; i < interval_list.Count() - 1; i++)
            {
                for (int j = i + 1; j < interval_list.Count(); j++)
                {
                    List<Dictionary<string, Interval>> union_result = MultiDimensionDisjointUnion(interval_list[i]
                                                                                                  , interval_list[j]);
                    if (union_result.Count == 1)
                    {
                        entire_list.RemoveAt(j);
                        entire_list.RemoveAt(i);
                        entire_list.AddRange(union_result);
                        return entire_list;
                    }
                }
            }
            return entire_list;
        }

        static public List<Dictionary<string, Interval>> findAllUnions(List<Dictionary<string, Interval>> interval_list){

            List<Dictionary<string, Interval>> firstUnion = findFirstUnion(interval_list);
            if (firstUnion.Count == interval_list.Count)
            {
                return firstUnion;
            }
            if (firstUnion.Count == interval_list.Count - 1) {
                return findAllUnions(firstUnion);
            }
            List<Dictionary<string, Interval>> return_holder = new List<Dictionary<string, Interval>>();
            return return_holder;
        }

        public class numeric_results
        {
            public List<IntersectionResult> intersecting_intervals { get; set; }
            public List<Dictionary<string, Interval>> uncovered_intervals { get; set; }
        }

        static public Dictionary<MRBooleanExpression, numeric_results> Validate_Numeric(List<MRBooleanExpression> Rule_validate)
            //Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> 
        {
            Dictionary<MRBooleanExpression, numeric_results> result_set = new Dictionary<MRBooleanExpression, numeric_results>();
            
            //List<string> numeric_column_names = MRExpressionList_GetNumericColumnNames(Rule_validate);

            List<MRBooleanExpression> tiers_with_intervals = new List<MRBooleanExpression>();

            tiers_with_intervals = Rule_validate.Where(item => item.NumericPairs.Count > 0).ToList();

            List<MRBooleanExpression> intervals_removed = MRExpressionList_ReduceFiltersByType(tiers_with_intervals);

            //Dictionary<string, List<Dictionary<string, Interval>>> collected_intervals = new Dictionary<string, List<Dictionary<string, Interval>>>();

            //Dictionary <MRBooleanExpression, Dictionary<string, List<double>>> collected_cutpoints = new Dictionary<MRBooleanExpression, Dictionary<string, List<double>>>();

            Dictionary<MRBooleanExpression, Dictionary<string, HashSet<Interval>>> smallest_collected_intervals = new Dictionary<MRBooleanExpression, Dictionary<string, HashSet<Interval>>>();

            Dictionary <MRBooleanExpression, List<Dictionary<string, Interval>>> intervals_per_factor_combo = new Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>>();

            Dictionary <MRBooleanExpression, List<IntersectionResult>> intersect_tester = new Dictionary<MRBooleanExpression, List<IntersectionResult>>();

            Dictionary<MRBooleanExpression, List<Dictionary<string, HashSet<Interval>>>> all_interval_combos = new Dictionary<MRBooleanExpression, List<Dictionary<string, HashSet<Interval>>>>();
            Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> all_interval_combos_list = new Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>>();

            Dictionary<MRBooleanExpression, List<IntersectionResult>> intersect_tester_smallest_intervals = new Dictionary<MRBooleanExpression, List<IntersectionResult>>();

            Dictionary<MRBooleanExpression, List<IntersectionResult>> intersect_comparison = new Dictionary<MRBooleanExpression, List<IntersectionResult>>();

            //Dictionary<MRBooleanExpression, Dictionary<string, Interval>> intersect_coverage = new Dictionary<MRBooleanExpression, Dictionary<string, Interval>>();

            foreach (MRBooleanExpression factor_combo in intervals_removed)
            {
                List<Dictionary<string, Interval>> uncovered_tiers = new List<Dictionary<string, Interval>>();
                List<Dictionary<string, Interval>> left_overs = new List<Dictionary<string, Interval>>();
                intervals_per_factor_combo = CollectMultiDIntervalForFactorCombo(factor_combo, tiers_with_intervals);

                intersect_tester.Add(factor_combo, FindAllIntersections(intervals_per_factor_combo[factor_combo]));

                //collected_cutpoints.Add(factor_combo, CollectIntervalEndPoints(testers[factor_combo]));

                smallest_collected_intervals.Add(factor_combo, CollectIntervalEndPoints(intervals_per_factor_combo[factor_combo]));

                all_interval_combos.Add(factor_combo, GetCartesianProduct(smallest_collected_intervals[factor_combo]));
                List<Dictionary<string, Interval>> outer_list_holder = new List<Dictionary<string, Interval>>();

                foreach (Dictionary<string,HashSet<Interval>> multi_interval in all_interval_combos[factor_combo])
                {
                    Dictionary<string, Interval> list_holder = new Dictionary<string, Interval>();

                    foreach (string num_var in multi_interval.Keys)
                    {
                        list_holder.Add(num_var, multi_interval[num_var].ToList()[0]);

                    }
                    outer_list_holder.Add(list_holder);
                }
                all_interval_combos_list.Add(factor_combo, outer_list_holder);

                intersect_tester_smallest_intervals.Add(factor_combo, FindAllIntersections(all_interval_combos_list[factor_combo]));

                intersect_comparison.Add(factor_combo, FindAllIntersections(all_interval_combos_list[factor_combo]));

                foreach (Dictionary<string, Interval> small_interval in all_interval_combos_list[factor_combo])
                {
                    List<Dictionary<string, Interval>> small_w_tiers = new List<Dictionary<string, Interval>>();
                    small_w_tiers.AddRange(intervals_per_factor_combo[factor_combo]);
                    //small_w_tiers.Add(small_interval);

                    List<Dictionary<string, Interval>> decomp_tester = DecomposeRightCloseMultiDInterval(small_interval);
                    small_w_tiers.AddRange(decomp_tester);

                    List<IntersectionResult> intersection_holder = FindAllIntersections(small_w_tiers);
                    List<Dictionary<string, Interval>> intersection_intervals = intersection_holder.Select(item => item.Intersection_Result).ToList();

                    List<Dictionary<string, Interval>> left_over_decomp = new List<Dictionary<string, Interval>>();


                    foreach (Dictionary<string, Interval> multi_interval in decomp_tester)
                    {
                        bool interval_covered = false;
                        foreach(Dictionary<string, Interval> ref_interval in intersection_intervals)
                        {
                            bool dimension_covered = false;
                            int dim_n_covered = 0;
                            foreach (string num_var in multi_interval.Keys)
                            {
                                dimension_covered = multi_interval[num_var].IsEqual(ref_interval[num_var]);
                                if (dimension_covered)
                                {
                                    dim_n_covered++;
                                }
                            }

                            if (dim_n_covered.Equals(multi_interval.Count))
                            {
                                interval_covered = true;
                                break;
                            }
                        }
                        if (!interval_covered)
                        {
                            left_over_decomp.Add(multi_interval);
                        }
                    }

                    Interval disjoint_tester1 = new Interval(Interval.EndTypeEnum.closed, 0, 10, Interval.EndTypeEnum.closed);
                    Interval disjoint_tester2 = new Interval(Interval.EndTypeEnum.closed, 10, 10, Interval.EndTypeEnum.closed);

                    bool test_order_1 = disjoint_tester1.IsDisjoint(disjoint_tester2);
                    bool test_order_2 = disjoint_tester2.IsDisjoint(disjoint_tester1);

                    List<Interval> intersect_tester_1 = new List<Interval>();
                    intersect_tester_1.Add(disjoint_tester1);
                    intersect_tester_1.Add(disjoint_tester2);

                    List<Interval> intersect_tester_2 = new List<Interval>();
                    intersect_tester_2.Add(disjoint_tester2);
                    intersect_tester_2.Add(disjoint_tester1);

                    List<Interval> test_int_1 = Interval.Intersect(intersect_tester_1);
                    List<Interval> test_int_2 = Interval.Intersect(intersect_tester_2);

                    // IEnumerable<IEnumerable<string>> perm_tester = GetPermutationsWithRept(new List<string> { "c", "c", "c", "o", "o" },  5);

                    //List<List<Interval.EndTypeEnum>> perm_tester = IntervalEndTypePermutations(5, 3);

                    List<Dictionary<string, Interval>> tester = findFirstUnion(intersection_holder.Select(item => item.Intersection_Result).ToList());

                    List<Dictionary<string, Interval>> all_unions = findAllUnions(intersection_holder.Select(item => item.Intersection_Result).ToList());

                    List<string> result_holder_arrr = new List<string>();

                    List<string> perm_tester_like_57 = permutations("", result_holder_arrr, 1, 2);

                    bool equal_multi_dim_interval = true;
                    //  if (all_unions.Count == 1)
                    //  {
                    //      foreach(string num_var in small_interval.Keys)
                    //      {
                    //          equal_multi_dim_interval = small_interval[num_var].Equals(all_unions[0][num_var]);
                    //          if (!equal_multi_dim_interval) {
                    //              break;
                    //          }
                    //      }
                    //  }
                    //
                    //  if (all_unions.Count > 1 || !equal_multi_dim_interval)
                    //  {
                    //      
                    //
                    //      numeric_results result_holder = new numeric_results();
                    //      result_holder.small_interval = small_interval;
                    //      result_holder.uncovered_intervals = intersection_holder.Select(item => item.Intersection_Result).ToList();
                    //      result_set.Add(result_holder);
                    //  }

                   // numeric_results results_holder = new numeric_results();
                   // results_holder.intersecting_intervals = intersect_tester[factor_combo];
                   // results_holder.uncovered_intervals = left_over_decomp;
                    if (left_over_decomp.Count > 0)
                    {
                        
                        uncovered_tiers.AddRange(left_over_decomp);
                    }
                }
                //collected_intervals = FindIntersectionsOtherTiers(intervals_per_factor_combo[factor_combo][0], intervals_per_factor_combo[factor_combo]);
                if (uncovered_tiers.Count > 0)
                {
                    left_overs.AddRange(findAllUnions(uncovered_tiers));
                }
                List<Dictionary<string, Interval>> union_test_diff_dim = new List<Dictionary<string, Interval>>();

                union_test_diff_dim.AddRange(findAllUnions(left_overs));

                numeric_results result_holder = new numeric_results();
                result_holder.intersecting_intervals = intersect_tester[factor_combo];
                result_holder.uncovered_intervals = left_overs;
                if(left_overs.Count > 0 || intersect_tester[factor_combo].Count > 0)
                {
                    result_set.Add(factor_combo, result_holder);
                }
            }

            //Dictionary<string, Dictionary<string, List<double>>> all_cutpoints = new Dictionary<string, Dictionary<string, List<double>>>();
            //all_cutpoints = CollectAllIntervalEndpoints(collected_intervals);
            Dictionary<string, List<Dictionary<string, Interval>>> duuu = new Dictionary<string, List<Dictionary<string, Interval>>>();
            return result_set;
        }

        //
        static public Dictionary<string, List<Dictionary<string, HashSet<string>>>> Validate_Categorical(List<MRBooleanExpression> rule_for_validation
                                                                                                         , Dictionary<string, HashSet<string>> RequiredFieldsList)
        {
            List<MRBooleanExpression> category_only_tiers = MRExpressionList_ReduceFiltersByType(rule_for_validation
                                                                                                 , "Numeric");

            Dictionary<string, HashSet<string>> all_cat_field_levels_present = GetAllCatBoolFieldsLevels(category_only_tiers
                                                                                                         , RequiredFieldsList);

            List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_field_levels_present);

            category_only_tiers = BoolParamToCatParam(category_only_tiers);

            List<Dictionary<string, HashSet<string>>> category_only_list = CategoricalPairsToList(category_only_tiers);

            List<Dictionary<string, HashSet<string>>> multi_allocated = Compare_Sub_Tiers(category_only_list);
            List<Dictionary<string, HashSet<string>>> un_allocated = Compare_Two_Sub_Tiers_up(category_only_list, all_level_combos);
            List<Dictionary<string, HashSet<string>>> removed_combos = Compare_Two_Sub_Tiers_keep(category_only_list, all_level_combos);
            un_allocated = Compare_Two_Sub_Tiers_down(removed_combos, un_allocated);

            Dictionary<string, List<Dictionary<string, HashSet<string>>>> results = new Dictionary<string, List<Dictionary<string, HashSet<string>>>>
            {
                { "Multi Allocated", multi_allocated },
                { "Unallocated", un_allocated }
            };


            return results;
        }

        public class Validation_Results
        {

            public Dictionary<MRBooleanExpression, numeric_results> Numeric_Results { get; set; }
            public Dictionary<string, List<Dictionary<string, HashSet<string>>>> Categorical_Results { get; set; }

        }

        static public Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          , Dictionary<string, HashSet<string>> Required_Field_List) {
            var results = new Validation_Results();

            results.Numeric_Results = Validate_Numeric(Long_Rule_Set);
            //var numeric_tester = new Dictionary<MRBooleanExpression, numeric_results>();
            //numeric_tester = Validate_Numeric(Long_Rule_Set);

            results.Categorical_Results = Validate_Categorical(Long_Rule_Set
                                                               , Required_Field_List);

            return results;
        }

        static public Dictionary<string, Validation_Results> Validate_Policy_File(PolicyClass Entire_Policy
                                                                                  , Dictionary<string, HashSet<string>> Required_Field_List) {

            
            Dictionary<string, Validation_Results> results_list = new Dictionary<string, Validation_Results>();

            List<MRBooleanExpression> donor_filters = new List<MRBooleanExpression>();

            foreach (RuleClass single_donor_filter in Entire_Policy.RuleList) {
                donor_filters.AddRange(single_donor_filter.DonorFilter.GetExpressionsSplitByOrs());
            }

            results_list.Add("Donor Filters"
                             ,Validate_Ruleset(donor_filters
                                               , Required_Field_List));

            //List<MRBooleanExpression> long_expression_list_OR = new List<MRBooleanExpression>();

            foreach (RuleClass rule_class in Entire_Policy.RuleList) {

                List<MRBooleanExpression> long_expression_list_OR = new List<MRBooleanExpression>();

                foreach (TierClass tier_class in rule_class.TierList)
                {
                    long_expression_list_OR.AddRange(tier_class.CandidateFilter.GetExpressionsSplitByOrs());
                }

                foreach (MRBooleanExpression filter in long_expression_list_OR)
                {

                    List<string> keys = new List<string>(filter.CategoricalPairs.Keys);
                    foreach (string key in keys)
                    {
                        HashSet<string> hashholder = new HashSet<string>();

                        foreach (string hashvalue in filter.CategoricalPairs[key]) {
                            hashholder.Add(hashvalue.Trim('\''));

                        }
                        filter.CategoricalPairs[key] = hashholder;
                        //filter.CategoricalPairs[key] = filter.CategoricalPairs[key].Select(x => x.Trim('\''));
                    }
                }

                results_list.Add(rule_class.Name
                                 , Validate_Ruleset(long_expression_list_OR
                                                    , Required_Field_List));
            }

            return results_list;

        }
    }
}