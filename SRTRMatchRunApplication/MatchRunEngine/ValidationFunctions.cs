using System;
using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    public static class ValidationFunctions
    {

        //Select/Filter/General object and/or tier moving

        /// <summary>
        /// Takes a list of tiers and field type: for each tier removes any/all expressions of the given type
        /// </summary>
        /// <param name="input_tier_list">The list of tiers to be modified</param>
        /// <param name="field_type">The field-type to be removed from each tier in input_list. </param>
        /// <returns>A list of tiers without field_type</returns>
        static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByType(List<MRBooleanExpression> input_tier_list
                                                                                     , string field_type = "Numeric")
        {
            //List<MRBooleanExpression> reduced_expression_list = new List<MRBooleanExpression>();
            List<MRBooleanExpression> reduced_expression_list = input_tier_list.Select(expression => new MRBooleanExpression(expression)).ToList();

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

            List<MRBooleanExpression> tester = reduced_expression_list.Distinct().ToList();
            return tester;
        }

        /// <summary>
        /// Collects all categorical and boolean fields present in a list of tiers, 
        /// and for each field collects all factor levels (true/false for booleans) 
        /// present in all of the input 
        /// </summary>
        /// <param name="input_tier_list">The list of tiers whose categorical/boolean fields are being collected</param>
        /// <param name="field_level_reference_dictionary">A dictionary with all fields present in the entire policy, 
        /// and for each field all of the levels present</param>
        /// <returns>A dictionary with each field and all of its levels</returns>
        static public Dictionary<string, HashSet<string>> GetAllCatBoolFieldsLevels(List<MRBooleanExpression> input_tier_list
                                                                                    , Dictionary<string, HashSet<string>> field_level_reference_dictionary)
        {

            Dictionary<string, HashSet<string>> categorical_values = new Dictionary<string, HashSet<string>>();

            List<string> cat_names = input_tier_list.SelectMany(item => item.CategoricalPairs.Keys).
                                                Distinct().ToList();

            categorical_values = field_level_reference_dictionary.Where(item => cat_names.Any(names => names.Equals(item.Key))).
                                               ToDictionary(item => item.Key, item => item.Value);

            List<string> bool_names = input_tier_list.SelectMany(item => item.BooleanPairs.Keys).
                                                 Distinct().ToList();

            foreach (string logical_name in bool_names)
            {
                categorical_values[logical_name] = new HashSet<string> { "true", "false" };
            };

            return categorical_values;
        }

        /// <summary>
        /// Takes a list of tiers and moves any boolean fields (and value) to be categorical fields
        /// </summary>
        /// <param name="input_tier_list">The list of tiers whose boolean fields are being transformed</param>
        /// <returns>A list of tiers with only CategoricalPairs and NumericPairs</returns>
        static public List<MRBooleanExpression> BoolParamToCatParam(List<MRBooleanExpression> input_tier_list)
        {
            foreach (MRBooleanExpression expression in input_tier_list)
            {
                if (expression.BooleanPairs.Count > 0)
                {
                    foreach (string bool_name in expression.BooleanPairs.Keys.ToList())
                    {
                        string bool_value = "true";
                        if (expression.BooleanPairs[bool_name].Equals(MRBooleanExpression.NegationEnum.negated))
                        {
                            bool_value = "false";
                        }
                        expression.CategoricalPairs.Add(bool_name, new HashSet<string> { bool_value });
                    }
                    ICollection<string> BooleanNames = expression.BooleanPairs.Keys;
                    expression.FieldNames.RemoveWhere(qqq => BooleanNames.Contains(qqq));
                    expression.BooleanPairs.Clear();
                }
            }
            return input_tier_list;
        }

        //N-Dimension Interval specific
        //
        //
        //
        public class NDimension_Interval : Dictionary<string, Interval>, IEquatable<NDimension_Interval>
        {
            public NDimension_Interval() : base() { }

            public NDimension_Interval(Dictionary<string, Interval> existing_interval) : base(existing_interval) { }

            public NDimension_Interval(NDimension_Interval existing_interval)
            {
                foreach(string key in existing_interval.Keys.ToList())
                {
                    this.Add(key, existing_interval[key]);
                }
            }

            public override int GetHashCode()
            {
                int hash = 17;

                List<string> keys = Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + this[key].GetHashCode();
                }
                return hash;
            }

            public bool NDimension_Intervals_Equal(NDimension_Interval interval_1
                                                    , NDimension_Interval interval_2)
            {
                
                if (interval_1.Count != interval_2.Count)
                {
                    return false;
                }
                if (!interval_1.Keys.All(key => interval_2.ContainsKey(key)) ||
                    !interval_2.Keys.All(key => interval_1.ContainsKey(key)))
                {
                    return false;
                }
                foreach (string key in interval_1.Keys)
                {
                    if (!interval_1[key].IsEqual(interval_2[key]))
                    {
                        return false;
                    }
                }
                return true;
            }

            public bool Equals(NDimension_Interval interval)
            {
                return NDimension_Intervals_Equal(this, interval);
            }

            public override bool Equals(object obj)
            {
                if (obj.GetType() != GetType())
                {
                    return false;
                }

                return Equals(obj as NDimension_Interval);
            }
        }

        static public NDimension_Interval MultiDIntervalIntersection(NDimension_Interval reference_multid_interval
                                                                     , NDimension_Interval compare_multid_interval
                                                                     )
        {

            NDimension_Interval intersect_result = new NDimension_Interval();
            NDimension_Interval higher_dim_interval = new NDimension_Interval();
            NDimension_Interval lower_dim_interval = new NDimension_Interval();

            if (reference_multid_interval.Count >= compare_multid_interval.Count)
            {
                higher_dim_interval = reference_multid_interval;
                lower_dim_interval = compare_multid_interval;
            }
            else {
                higher_dim_interval = compare_multid_interval;
                lower_dim_interval = reference_multid_interval;
            }
            //If all of the shorter keys are in the longer list of keys
            if (!lower_dim_interval.Keys.Except(higher_dim_interval.Keys).Any())
            {
                foreach (string interval_name in higher_dim_interval.Keys)
                {
                    List<Interval> interval_holder = new List<Interval>();
                    interval_holder.Add(higher_dim_interval[interval_name]);

                    if (lower_dim_interval.ContainsKey(interval_name))
                    {
                        interval_holder.Add(lower_dim_interval[interval_name]);
                        intersect_result.Add(interval_name
                                            , Interval.Intersect(interval_holder)[0]);
                    }
                    else {
                        intersect_result.Add(interval_name
                                            , higher_dim_interval[interval_name]);
                    }
                }
                //If the intersection in any dimension is empty the multi-dim intersection is empty
                if (intersect_result.Values.Any(item => item.IsEmpty())) {
                    foreach (string key in intersect_result.Keys.ToList())
                    {
                        intersect_result[key] = null;
                    }
                }
            }
            return intersect_result;
        }


        public class IntervalIntersectionResult
        {
            public NDimension_Interval Interval_1 { get; set; }
            public NDimension_Interval Interval_2 { get; set; }
            public NDimension_Interval Interval_Intersection_Result { get; set; }
        }

        static public List<IntervalIntersectionResult> MultiDimensionFindAllIntersections(List<NDimension_Interval> MultiD_Interval_List)
        {
            List<IntervalIntersectionResult> Result = new List<IntervalIntersectionResult>();

            for (int i = 0; i < MultiD_Interval_List.Count() - 1; i++)
            {
                for (int j = i + 1; j < MultiD_Interval_List.Count(); j++)
                {
                    NDimension_Interval intersect_result = MultiDIntervalIntersection(MultiD_Interval_List[i]
                                                                                               , MultiD_Interval_List[j]);

                    if (intersect_result.Count > 0)
                    {
                        IntervalIntersectionResult loop_record = new IntervalIntersectionResult();
                        loop_record.Interval_1 = MultiD_Interval_List[i];
                        loop_record.Interval_2 = MultiD_Interval_List[j];
                        loop_record.Interval_Intersection_Result = intersect_result;
                        Result.Add(loop_record);
                    }
                }
            }
            return Result;
        }

        static public List<NDimension_Interval> MultiDimensionDisjointUnion(NDimension_Interval reference_multid_interval
                                                                            , NDimension_Interval compare_multid_interval
                                                                            )
        {

            List<NDimension_Interval> union_result = new List<NDimension_Interval>();

            NDimension_Interval higher_dim_interval = new NDimension_Interval();
            NDimension_Interval lower_dim_interval = new NDimension_Interval();

            if (reference_multid_interval.Count >= compare_multid_interval.Count)
            {
                higher_dim_interval = reference_multid_interval;
                lower_dim_interval = compare_multid_interval;
            }
            else
            {
                higher_dim_interval = compare_multid_interval;
                lower_dim_interval = reference_multid_interval;
            }


            int matching_dimensions = 0;

            foreach (string numeric_var in lower_dim_interval.Keys)
            {
                if (reference_multid_interval[numeric_var].IsEqual(compare_multid_interval[numeric_var]))
                {
                    matching_dimensions++;
                }
            }
            if (higher_dim_interval.Count == lower_dim_interval.Count)
            {
                if (matching_dimensions == reference_multid_interval.Count)
                {
                    union_result.Add(reference_multid_interval);
                    return union_result;
                }
                if (matching_dimensions != reference_multid_interval.Count - 1)
                {
                    union_result.Add(reference_multid_interval);
                    union_result.Add(compare_multid_interval);
                    return union_result;
                }
            }
            else
            {
                if (matching_dimensions != lower_dim_interval.Count)
                {
                    union_result.Add(reference_multid_interval);
                    union_result.Add(compare_multid_interval);
                    return union_result;
                }
            }


            Dictionary<string, List<Interval>> result_holder = new Dictionary<string, List<Interval>>();
            string disjoint_union_result = null;

            foreach (string numeric_var in lower_dim_interval.Keys)
            {
                if (reference_multid_interval[numeric_var].IsEqual(compare_multid_interval[numeric_var]))
                {
                    result_holder.Add(numeric_var, new List<Interval> { reference_multid_interval[numeric_var] });
                }
                if (!reference_multid_interval[numeric_var].IsEqual(compare_multid_interval[numeric_var]))
                {
                    List<Interval> inteval_holders = new List<Interval> { reference_multid_interval[numeric_var], compare_multid_interval[numeric_var] };
                    List<Interval> union_holder = Interval.Union(inteval_holders);
                    if (union_holder.Count > 1)
                    {
                        disjoint_union_result = numeric_var;
                    }
                    result_holder.Add(numeric_var, union_holder);
                }
            }

            if (higher_dim_interval.Count > lower_dim_interval.Count)
            {
                foreach (string numeric_var in higher_dim_interval.Keys)
                {
                    if (!result_holder.ContainsKey(numeric_var))
                    {
                        result_holder.Add(numeric_var, new List<Interval>{ new Interval(Interval.EndTypeEnum.open
                                                                                        , double.NegativeInfinity
                                                                                        , double.PositiveInfinity
                                                                                        , Interval.EndTypeEnum.open) });
                    }
                }
            }

            List<NDimension_Interval> result_holder_list = new List<NDimension_Interval>();

            if (disjoint_union_result != null)
            {
                int union_result_n = result_holder[disjoint_union_result].Count;
                for (int i = 0; i < union_result_n; i++)
                {
                    result_holder_list.Add(new NDimension_Interval());
                    foreach (string numeric_var in lower_dim_interval.Keys)
                    {
                        int holder_union_n = 0;
                        if (numeric_var.Equals(disjoint_union_result))
                        {
                            holder_union_n = i;
                        }
                        result_holder_list[i].Add(numeric_var, result_holder[numeric_var][holder_union_n]);
                    }
                }
            }
            else
            {
                result_holder_list.Add(new NDimension_Interval());
                foreach (string numeric_var in lower_dim_interval.Keys)
                {
                    result_holder_list[0].Add(numeric_var, result_holder[numeric_var][0]);
                }
            }


            union_result = result_holder_list;
            return union_result;
        }

        static public List<NDimension_Interval> findFirstUnion(List<NDimension_Interval> interval_list)
        {
            List<NDimension_Interval> all_union_results = new List<NDimension_Interval>(interval_list);

            for (int i = 0; i < interval_list.Count() - 1; i++)
            {
                for (int j = i + 1; j < interval_list.Count(); j++)
                {
                    List<NDimension_Interval> union_result = MultiDimensionDisjointUnion(interval_list[i]
                                                                                                  , interval_list[j]);
                    if (union_result.Count == 1)
                    {
                        all_union_results.RemoveAt(j);
                        all_union_results.RemoveAt(i);
                        all_union_results.AddRange(union_result);
                        return all_union_results;
                    }
                }
            }
            return all_union_results;
        }

        static public List<NDimension_Interval> findAllUnions(List<NDimension_Interval> interval_list)
        {

            List<NDimension_Interval> firstUnion = new List<NDimension_Interval>(findFirstUnion(interval_list));
            if (firstUnion.Count == interval_list.Count)
            {
                return firstUnion;
            }
            if (firstUnion.Count == interval_list.Count - 1)
            {
                return findAllUnions(firstUnion);
            }
            List<NDimension_Interval> return_holder = new List<NDimension_Interval>();
            return return_holder;
        }


        static public Dictionary<string, HashSet<Interval>> ConstructSmallestRightClosed1DIntervals(List<NDimension_Interval> multid_interval_list)
        {
            Dictionary<string, List<object>> all_cutpoints = new Dictionary<string, List<object>>();
            Dictionary<string, List<object>> all_cutpoints_distinct = new Dictionary<string, List<object>>();
            Dictionary<string, HashSet<Interval>> smallest_intervals = new Dictionary<string, HashSet<Interval>>();

            foreach (NDimension_Interval multid_interval in multid_interval_list)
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

            foreach (string numeric_var in all_cutpoints.Keys)
            {
                all_cutpoints_distinct.Add(numeric_var, all_cutpoints[numeric_var]);
                all_cutpoints_distinct[numeric_var].Add(double.NegativeInfinity);
                all_cutpoints_distinct[numeric_var].Add(double.PositiveInfinity);
                all_cutpoints_distinct[numeric_var] = all_cutpoints_distinct[numeric_var].Distinct().ToList();
                all_cutpoints_distinct[numeric_var].Sort();

                HashSet<Interval> interval_holder = new HashSet<Interval>();

                for (int i = 0; i < all_cutpoints_distinct[numeric_var].Count - 1; i++)
                {
                    Interval.EndTypeEnum right_end_type = new Interval.EndTypeEnum();

                    if (all_cutpoints_distinct[numeric_var][i + 1].Equals(double.PositiveInfinity))
                    {
                        right_end_type = Interval.EndTypeEnum.open;
                    }
                    else
                    {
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

        static public List<NDimension_Interval> DecomposeRightCloseMultiDInterval(NDimension_Interval right_closed_interval)
        {
            List<NDimension_Interval> decomposed_results = new List<NDimension_Interval>();

            List<string> interval_dimension_names = new List<string>(right_closed_interval.Keys.ToList());
            List<string> closed_dimension_names = new List<string>();
            List<string> open_dimension_names = new List<string>();

            foreach (string num_var in interval_dimension_names)
            {
                if (right_closed_interval[num_var].RightType.Equals(Interval.EndTypeEnum.closed))
                {
                    closed_dimension_names.Add(num_var);
                }
                else
                {
                    open_dimension_names.Add(num_var);
                }
            }
            //decomposed_results.Add(interior);

            List<string> result_dummy = new List<string>();

            List<string> end_point_perms = permutations("", result_dummy, closed_dimension_names.Count, 2);

            foreach (string end_point_combo in end_point_perms)
            {
                int i = 0;
                NDimension_Interval interval_holder = new NDimension_Interval();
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

            foreach (string open_interval in open_dimension_names)
            {
                foreach (NDimension_Interval num_interval in decomposed_results)
                {
                    num_interval.Add(open_interval, right_closed_interval[open_interval]);
                }
            }

            return decomposed_results;
        }


        public class NDimension_Factor : Dictionary<string, string>, IEquatable<NDimension_Factor>
        {
            public NDimension_Factor() : base() { }

            public NDimension_Factor(Dictionary<string, string> existing_factor) : base(existing_factor) { }

            public NDimension_Factor(NDimension_Factor existing_factor)
            {
                foreach (string key in existing_factor.Keys.ToList())
                {
                    this.Add(key, existing_factor[key]);
                }
            }

            public NDimension_Factor(Dictionary<string, HashSet<string>> existing_CategoricalPairs)
            {
                foreach (string key in existing_CategoricalPairs.Keys.ToList())
                {
                    this.Add(key, existing_CategoricalPairs[key].ToList()[0]);
                }
            }

            public override int GetHashCode()
            {
                int hash = 17;

                List<string> keys = Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + this[key].GetHashCode();
                }
                return hash;
            }

            public bool NDimension_Factors_Equal(NDimension_Factor factor_1
                                                    , NDimension_Factor factor_2)
            {

                if (factor_1.Count != factor_2.Count)
                {
                    return false;
                }
                if (!factor_1.Keys.All(key => factor_2.ContainsKey(key)) ||
                    !factor_2.Keys.All(key => factor_1.ContainsKey(key)))
                {
                    return false;
                }
                foreach (string key in factor_1.Keys)
                {
                    if (!factor_1[key].Equals(factor_2[key]))
                    {
                        return false;
                    }
                }
                return true;
            }

            public bool Equals(NDimension_Factor factor)
            {
                return NDimension_Factors_Equal(this, factor);
            }

            public override bool Equals(object obj)
            {
                if (obj.GetType() != GetType())
                {
                    return false;
                }

                return Equals(obj as NDimension_Factor);
            }
        }

        static public NDimension_Factor MultiDFactorIntersection(NDimension_Factor reference_multid_factor
                                                                 , NDimension_Factor compare_multid_factor
                                                                 )
        {
            NDimension_Factor intersect_result = new NDimension_Factor();
            NDimension_Factor higher_dim_factor = new NDimension_Factor();
            NDimension_Factor lower_dim_factor = new NDimension_Factor();

            if (reference_multid_factor.Count >= compare_multid_factor.Count)
            {
                higher_dim_factor = reference_multid_factor;
                lower_dim_factor = compare_multid_factor;
            }
            else
            {
                higher_dim_factor = compare_multid_factor;
                lower_dim_factor = reference_multid_factor;
            }

            if (lower_dim_factor.Keys.All(item => higher_dim_factor.ContainsKey(item) &&
                                         higher_dim_factor[item].Equals(lower_dim_factor[item])))
            {
                intersect_result = higher_dim_factor;
            }
            else if (lower_dim_factor.Keys.All(item => higher_dim_factor.ContainsKey(item)))
            {
                foreach (string dim_name in higher_dim_factor.Keys)
                {
                    intersect_result.Add(dim_name, null);
                }
            }

            return intersect_result;
        }

        public class MRBoolean_Intersection
        {
            public NDimension_Factor factor_intersection_results { get; set; }
            public NDimension_Interval interval_intersection_results { get; set; }
        }

        static public MRBoolean_Intersection MRBooleanIntersection(MRBooleanExpression reference_mrbool
                                                                   , MRBooleanExpression compare_mrbool
                                                                    )
        {
            MRBoolean_Intersection intersection_results = new MRBoolean_Intersection();
            NDimension_Factor factor_intersection = new NDimension_Factor();
            NDimension_Interval interval_intersection = new NDimension_Interval();

            factor_intersection = MultiDFactorIntersection(new NDimension_Factor(reference_mrbool.CategoricalPairs)
                                                           , new NDimension_Factor(compare_mrbool.CategoricalPairs));

            interval_intersection = MultiDIntervalIntersection(new NDimension_Interval(reference_mrbool.NumericPairs)
                                                               ,new NDimension_Interval(compare_mrbool.NumericPairs));
            if (factor_intersection.Count == 0 || interval_intersection.Count == 0)
            {
                return intersection_results;
            }
            if (factor_intersection.Keys.All(key => factor_intersection[key] == null) ||
                interval_intersection.Keys.All(key => interval_intersection[key] == null))
            {
                foreach (string key in factor_intersection.Keys.ToList())
                {
                    factor_intersection[key] = null;
                }
                foreach (string key in interval_intersection.Keys.ToList())
                {
                    interval_intersection[key] = null;
                }
            }

            intersection_results.factor_intersection_results = factor_intersection;
            intersection_results.interval_intersection_results = interval_intersection;
            return intersection_results;
        }

        public class MRBoolean_Intersection_Result
        {
            public MRBooleanExpression Expression_1 { get; set; }
            public MRBooleanExpression Expression_2 { get; set; }
            public MRBoolean_Intersection Intersection_Result { get; set; }
        }

        static public List<MRBoolean_Intersection_Result> find_all_intersecting_tiers(List<MRBooleanExpression> Expression_List)
        {
            List<MRBoolean_Intersection_Result> result_set = new List<MRBoolean_Intersection_Result>();

            if (Expression_List.Count > 1)
            {
                for (int i = 0; i < Expression_List.Count() - 1; i++)
                {
                    for (int j = i + 1; j < Expression_List.Count(); j++)
                    {
                        MRBoolean_Intersection_Result intersection_holder = new MRBoolean_Intersection_Result();
                        MRBooleanExpression ref_exp = new MRBooleanExpression(Expression_List[i]);
                        MRBooleanExpression comp_exp = new MRBooleanExpression(Expression_List[j]);
                        intersection_holder.Expression_1 = ref_exp;
                        intersection_holder.Expression_2 = comp_exp;
                        intersection_holder.Intersection_Result = MRBooleanIntersection(ref_exp
                                                                                        , comp_exp);
                        result_set.Add(intersection_holder);
                    }
                }


                for (int i = result_set.Count() - 1; i > -1; i--)
                {
                    if (result_set[i].Intersection_Result.factor_intersection_results == null ||
                        result_set[i].Intersection_Result.interval_intersection_results == null ||
                        result_set[i].Intersection_Result.factor_intersection_results.Keys.Any(key => result_set[i].Intersection_Result.factor_intersection_results[key] == null) ||
                        result_set[i].Intersection_Result.interval_intersection_results.Keys.Any(key => result_set[i].Intersection_Result.interval_intersection_results[key] == null))
                    {
                        result_set.RemoveAt(i);
                    }
                }
            }

            return result_set;
        }



        static public Dictionary<NDimension_Factor, List<NDimension_Interval>> CollectIntervalsIntersectingFactors(NDimension_Factor factor_combo
                                                                                                                   ,List<MRBooleanExpression> tiers_with_intervals)
        {
            Dictionary<NDimension_Factor, List<NDimension_Interval>> collected_intervals = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();

            foreach(MRBooleanExpression tier in tiers_with_intervals)
            {
                NDimension_Factor factor_intersection = new NDimension_Factor();

                if (factor_combo.Count > 0 && tier.CategoricalPairs.Count > 0)
                {
                    factor_intersection = MultiDFactorIntersection(factor_combo
                                                                   , new NDimension_Factor(tier.CategoricalPairs));

                    if (factor_intersection.Count == 0 || factor_intersection.Any(combo => combo.Value == null))
                    {
                        continue;
                    }
                }
                if (collected_intervals.ContainsKey(new NDimension_Factor(tier.CategoricalPairs)))
                {
                    collected_intervals[new NDimension_Factor(tier.CategoricalPairs)].Add(new NDimension_Interval(tier.NumericPairs));
                }
                else
                {
                    collected_intervals.Add(new NDimension_Factor(tier.CategoricalPairs), new List<NDimension_Interval> { new NDimension_Interval(tier.NumericPairs)} );
                }
            }
            return collected_intervals;
        }


        

        static public Dictionary<NDimension_Interval, List<NDimension_Factor>> CollectFactorsIntersectingIntervals(NDimension_Interval interval_combo
                                                                                                                   , List<MRBooleanExpression> tiers_with_factors)
        {
            Dictionary<NDimension_Interval, List<NDimension_Factor>> collected_factors = new Dictionary<NDimension_Interval, List<NDimension_Factor>>();

            foreach (MRBooleanExpression tier in tiers_with_factors)
            {
                NDimension_Interval interval_intersection = new NDimension_Interval();
                interval_intersection = MultiDIntervalIntersection(interval_combo
                                                                    , new NDimension_Interval(tier.NumericPairs));

                NDimension_Interval interval_intersection_2 = new NDimension_Interval(interval_intersection);

                List<NDimension_Interval> existing_keys = new List<NDimension_Interval>(collected_factors.Keys.ToList());
                
                if (interval_intersection.Count == 0 || interval_intersection.Any(combo => combo.Value == null))
                {
                    continue;
                }
                if (collected_factors.Keys.Any(interval => interval.Equals(interval_intersection_2)))
                {
                    collected_factors[interval_intersection_2].Add(new NDimension_Factor(tier.CategoricalPairs));
                }
                else
                {
                    collected_factors.Add(interval_intersection_2, new List<NDimension_Factor> { new NDimension_Factor(tier.CategoricalPairs)});
                }
            }
            return collected_factors;
        }




        //combinatorics
        static public List<string> permutations(string text, List<string> result, int numberOfDigits, int numberOfChars)
        {
            //List<string> holder = new List<string>();
            if (numberOfDigits > 0)
                for (int j = 0; j < numberOfChars; j++)
                    permutations(text + j.ToString(), result, numberOfDigits - 1, numberOfChars);
            else result.Add(text);
            return result;
        }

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


        //Categorical specific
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

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_up(List<NDimension_Factor> matched
                                                                       , List<NDimension_Factor> remaining)
        {

            List<NDimension_Factor> result_set = new List<NDimension_Factor>(remaining);

            foreach (NDimension_Factor initial_tier in matched)
            {

                result_set.RemoveAll(item => item.Count >= initial_tier.Count &&
                                            initial_tier.Keys.All(init => item.ContainsKey(init) &&
                                                                  item[init].Equals(initial_tier[init])));
            }
            return result_set.Distinct().ToList();
        }

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_keep(List<NDimension_Factor> matched
                                                                         , List<NDimension_Factor> remaining)
        {

            List<NDimension_Factor> result_set = new List<NDimension_Factor>();

            foreach (NDimension_Factor initial_tier in matched)
            {

                result_set.AddRange(remaining.Where(item => item.Count >= initial_tier.Count &&
                                            initial_tier.Keys.All(init => item.ContainsKey(init) &&
                                                                  item[init].Equals(initial_tier[init]))));

            }
            return result_set.Distinct().ToList();
        }

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_down(List<NDimension_Factor> matched
                                                                         , List<NDimension_Factor> remaining)
        {

            List<NDimension_Factor> result_set = new List<NDimension_Factor>(remaining);

            foreach (NDimension_Factor initial_tier in matched)
            {

                result_set.RemoveAll(item => item.Count < initial_tier.Count &&
                                            item.Keys.All(init => initial_tier.ContainsKey(init) &&
                                                                  initial_tier[init].Equals(item[init])));
            }
            return result_set.Distinct().ToList();
        }

        
        //Apply the above functions:
        // Checking the numeric values
        public class numeric_results
        {
            public List<IntervalIntersectionResult> intersecting_intervals { get; set; }
            public List<NDimension_Interval> uncovered_intervals { get; set; }
            public List<MRBooleanExpression> higher_dim_factor_combos_with_issues { get; set; }
        }

        static public Dictionary<MRBooleanExpression, List<NDimension_Interval>> Validate_Numeric(List<MRBooleanExpression> Rule_For_Validation)
        {
            Dictionary<MRBooleanExpression, List<NDimension_Interval>> result_set = new Dictionary<MRBooleanExpression, List<NDimension_Interval>>();


            NDimension_Interval tester = new NDimension_Interval(Rule_For_Validation[0].NumericPairs);
            //Objects from the rule: "real" in that the intervals and/or factor combos come right from the ruleset, 
            // they are not constructed (like the intervals defined below)
            List<MRBooleanExpression> tiers_with_intervals = new List<MRBooleanExpression>();
            tiers_with_intervals = Rule_For_Validation.Where(item => item.NumericPairs.Count > 0).ToList();
            //Just the factor combos that have intervals
            List<MRBooleanExpression> tiers_with_intervals_removed = MRExpressionList_ReduceFiltersByType(tiers_with_intervals);

            tiers_with_intervals_removed = BoolParamToCatParam(tiers_with_intervals_removed);
            tiers_with_intervals_removed = tiers_with_intervals_removed.OrderByDescending(item => item.CategoricalPairs.Count).ToList();

            List<NDimension_Factor> covered_tiers = new List<NDimension_Factor>();

            // For each factor combo, e.g., ABO_Compat == 'I' & cand_group == 'LAS'
            // determine that the intervals present are complete and disjoint
            foreach (MRBooleanExpression factor_combo in tiers_with_intervals_removed)
            {
                // Blank objects
              
                List<NDimension_Interval> intervals_per_factor_combo = new List<NDimension_Interval>();
                List<IntervalIntersectionResult> intersections_between_tiers = new List<IntervalIntersectionResult>();
                List<IntervalIntersectionResult> intersections_between_constructed_intervals = new List<IntervalIntersectionResult>();

                List<NDimension_Interval> uncovered_multid_intervals_smallest = new List<NDimension_Interval>();
                List<NDimension_Interval> uncovered_multid_intervals = new List<NDimension_Interval>();
              
                Dictionary<NDimension_Factor, List<NDimension_Interval>> intersecting_factors = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();
                intersecting_factors = CollectIntervalsIntersectingFactors(new NDimension_Factor(factor_combo.CategoricalPairs), tiers_with_intervals);

                Dictionary<string, HashSet<Interval>> smallest_1d_intervals = new Dictionary<string, HashSet<Interval>>();
                List<Dictionary<string, HashSet<Interval>>> all_multid_interval_combos = new List<Dictionary<string, HashSet<Interval>>>();
                List<NDimension_Interval> all_multid_interval_combos_list = new List<NDimension_Interval>();

                if (intersecting_factors.Keys.All(item =>  item.Count <= factor_combo.CategoricalPairs.Count))
                {
                    foreach(NDimension_Factor combo in intersecting_factors.Keys)
                    {
                        intervals_per_factor_combo.AddRange(intersecting_factors[combo]);
                    }
                    
                    smallest_1d_intervals = ConstructSmallestRightClosed1DIntervals(intervals_per_factor_combo);

                    all_multid_interval_combos = GetCartesianProduct(smallest_1d_intervals);

                    //this is not doing any meaningful operation. Just a transformation from Dictionary<string,HashSet<Interval>> -> Dictionary<string, Interval>
                    //by construction the HashSet<Interval> only has a single element, so its type can be simplified
                    List<NDimension_Interval> outer_list_holder = new List<NDimension_Interval>();
                    foreach (Dictionary<string, HashSet<Interval>> multi_interval in all_multid_interval_combos)
                    {
                        NDimension_Interval list_holder = new NDimension_Interval();

                        foreach (string num_var in multi_interval.Keys)
                        {
                            list_holder.Add(num_var, multi_interval[num_var].ToList()[0]);

                        }
                        outer_list_holder.Add(list_holder);
                    }
                    all_multid_interval_combos_list.AddRange(outer_list_holder);

                    //Now, for a given factor combo we have:
                    // - tiers from the ruleset
                    // - the dimension space implied by the tiers described in the smallest intervals: this is complete, i.e. all dimensions are covered for (-inf, inf)
                    foreach (NDimension_Interval constructed_multid_interval in all_multid_interval_combos_list)
                    {
                        List<NDimension_Interval> decomposed_multid_interval = DecomposeRightCloseMultiDInterval(constructed_multid_interval);

                        List<NDimension_Interval> all_tiers_plus_constructed = new List<NDimension_Interval>();
                        all_tiers_plus_constructed.AddRange(intervals_per_factor_combo);
                        all_tiers_plus_constructed.AddRange(decomposed_multid_interval);

                        List<IntervalIntersectionResult> intersection_holder = MultiDimensionFindAllIntersections(all_tiers_plus_constructed);
                        //again, no operations happening, just manipulating the type
                        List<NDimension_Interval> intersection_intervals = intersection_holder.Select(item => item.Interval_Intersection_Result).ToList();
                        intersection_intervals.RemoveAll(item => item.Keys.All(key => item[key] == null));

                        List<NDimension_Interval> remaining_decomposed_intervals = new List<NDimension_Interval>();

                        //for each smallest element of the decomposed consturcted interval, check that it is covered in the tiers
                        // this happens per dimension
                        foreach (NDimension_Interval decomposed_component in decomposed_multid_interval)
                        {
                            bool interval_covered = false;

                            foreach (NDimension_Interval covered_interval in intersection_intervals)
                            {
                                bool dimension_covered = false;
                                int dimension_n_covered = 0;
                                foreach (string num_var in decomposed_component.Keys)
                                {
                                    dimension_covered = decomposed_component[num_var].IsEqual(covered_interval[num_var]);
                                    if (dimension_covered)
                                    {
                                        dimension_n_covered++;
                                    }
                                }

                                if (dimension_n_covered.Equals(decomposed_component.Count))
                                {
                                    interval_covered = true;
                                    break;
                                }
                            }
                            if (!interval_covered)
                            {
                                remaining_decomposed_intervals.Add(decomposed_component);
                            }
                        }

                        if (remaining_decomposed_intervals.Count > 0)
                        {
                            uncovered_multid_intervals_smallest.AddRange(remaining_decomposed_intervals);
                        }
                    }

                    if (uncovered_multid_intervals_smallest.Count > 0)
                    {
                        uncovered_multid_intervals.AddRange(findAllUnions(uncovered_multid_intervals_smallest));
                    }

                    numeric_results result_holder = new numeric_results();
                    result_holder.intersecting_intervals = intersections_between_tiers;
                    result_holder.uncovered_intervals = uncovered_multid_intervals;
                    if (uncovered_multid_intervals.Count > 0 )
                    {
                        result_set.Add(factor_combo, uncovered_multid_intervals);
                    }
                    else
                    {
                        covered_tiers.Add(new NDimension_Factor(factor_combo.CategoricalPairs));
                    }
                }
                else
                {
                    List<NDimension_Factor> higher_dim_factors = new List<NDimension_Factor>();

                    foreach(NDimension_Factor factor_tier in intersecting_factors.Keys)
                    {
                        if(factor_tier.Count > factor_combo.CategoricalPairs.Count)
                        {
                            higher_dim_factors.Add(factor_tier);
                        }
                    }

                    List<NDimension_Factor> covered_higher_dim = new List<NDimension_Factor>();

                    int covered_higher_dim_n = 0;

                    foreach(NDimension_Factor fact_comb in higher_dim_factors)
                    {
                        foreach(NDimension_Factor covered_comb in covered_tiers)
                        {
                            NDimension_Factor holder = MultiDFactorIntersection(fact_comb
                                                                                , covered_comb);
                            if(holder.Count == fact_comb.Count && holder.Keys.All(key => holder[key] != null))
                            {
                                covered_higher_dim.Add(fact_comb);
                                covered_higher_dim_n++;
                                break;
                            }
                        }
                    }

                    if (covered_higher_dim_n == higher_dim_factors.Count)
                    {
                        covered_tiers.Add(new NDimension_Factor(factor_combo.CategoricalPairs));
                    }
                    else
                    {
                        result_set.Add(factor_combo, null);
                    }
                }
            }
            return result_set;
        }

        
        static public Dictionary<NDimension_Interval, List<NDimension_Factor>> Validate_Categorical(List<MRBooleanExpression> rule_for_validation
                                                                                                         , Dictionary<string, HashSet<string>> RequiredFieldsList)
        {
            Dictionary<NDimension_Interval, List<NDimension_Factor>> results = new Dictionary<NDimension_Interval, List<NDimension_Factor>>();
            if (rule_for_validation.Count > 1)
            {
                List<MRBooleanExpression> category_only_tiers = MRExpressionList_ReduceFiltersByType(rule_for_validation
                                                                                                     , "Numeric");

                List<MRBooleanExpression> numeric_only_tiers = MRExpressionList_ReduceFiltersByType(rule_for_validation
                                                                                                     , "Categorical");
                numeric_only_tiers = MRExpressionList_ReduceFiltersByType(numeric_only_tiers
                                                                          , "Boolean");

                Dictionary<string, HashSet<string>> all_cat_field_levels_present = GetAllCatBoolFieldsLevels(category_only_tiers
                                                                                                                 , RequiredFieldsList);

                foreach (MRBooleanExpression numeric_tier in numeric_only_tiers)
                {
                    Dictionary<NDimension_Interval, List<NDimension_Factor>> testing = CollectFactorsIntersectingIntervals(new NDimension_Interval(numeric_tier.NumericPairs)
                                                                                                                                                      , rule_for_validation);

                    List<NDimension_Factor> category_only_list = new List<NDimension_Factor>();

                    List<string> cat_column_names = new List<string>();

                    foreach(NDimension_Interval key in testing.Keys.ToList())
                    {
                        category_only_list.AddRange(testing[key]);

                        foreach (NDimension_Factor factor_combo in testing[key])
                        {
                            cat_column_names.AddRange(factor_combo.Keys.ToList());
                        }
                    }

                    cat_column_names = cat_column_names.Distinct().ToList();
                    category_only_list = category_only_list.Distinct().ToList();

                    List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_field_levels_present.Where(item => cat_column_names.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value));

                    List<NDimension_Factor> all_level_combos_holder = new List<NDimension_Factor>();

                    foreach(Dictionary<string, HashSet<string>> factor_combo in all_level_combos)
                    {
                        all_level_combos_holder.Add(new NDimension_Factor(factor_combo));
                    }

                    List<NDimension_Factor> un_allocated = Compare_Two_Sub_Tiers_up(category_only_list, all_level_combos_holder);
                    List<NDimension_Factor> removed_combos = Compare_Two_Sub_Tiers_keep(category_only_list, all_level_combos_holder);
                    un_allocated = Compare_Two_Sub_Tiers_down(removed_combos, un_allocated);
                    
                    if (un_allocated.Count > 0)
                    {
                        NDimension_Interval interval_holder = new NDimension_Interval(numeric_tier.NumericPairs);
                        results.Add(interval_holder, un_allocated);
                    }
                }
            }
            return results;
        }

        public class Validation_Results
        {
            public List<MRBoolean_Intersection_Result> Intersecting_Tiers { get; set; }
            public Dictionary<MRBooleanExpression, List<NDimension_Interval>> Incomplete_Intervals { get; set; }
            public Dictionary<NDimension_Interval, List<NDimension_Factor>> Incomplete_Factors { get; set; }
        }

        static public Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          , Dictionary<string, HashSet<string>> Required_Field_List) {
            var results = new Validation_Results();

            results.Intersecting_Tiers = find_all_intersecting_tiers(Long_Rule_Set);
            results.Incomplete_Intervals = Validate_Numeric(Long_Rule_Set);
            results.Incomplete_Factors = Validate_Categorical(Long_Rule_Set
                                                               , Required_Field_List);
            return results;
        }


        static public string Factor_Combo_To_string(NDimension_Factor factor_combo)
        {
            string out_string = "";

            if (factor_combo.Count > 0)
            {
                foreach (string key in factor_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }
                    out_string += key + " == '" + String.Join("", factor_combo[key]) + "' ";
                }
            }
            return out_string;
        }

        static public string Bool_Combo_To_string(Dictionary<string, MRExpression.NegationEnum> bool_combo)
        {
            string out_string = "";

            if (bool_combo.Count > 0)
            {
                foreach (string key in bool_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }
                    if (bool_combo[key].Equals(MRExpression.NegationEnum.negated))
                    {
                        out_string += "!";
                    }
                    out_string += key;
                }
            }
            return out_string;
        }

        static public string Interval_Combo_To_string(Dictionary<string, Interval> interval_combo)
        {
            string out_string = "";

            if (interval_combo.Count > 0)
            {
                foreach (string key in interval_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }

                    if (interval_combo[key].Minimum.Equals(double.NegativeInfinity) &&
                        interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                    {
                        continue;
                    }
                    if (interval_combo[key].Minimum.Equals(double.NegativeInfinity) ||
                        interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                    {
                        out_string += key;

                        if (interval_combo[key].Minimum.Equals(double.NegativeInfinity))
                        {
                            if (interval_combo[key].RightType.Equals(Interval.EndTypeEnum.closed))
                            {
                                out_string += " <= ";
                            }
                            else
                            {
                                out_string += " < ";
                            }
                            out_string += interval_combo[key].Maximum;
                        }
                        if (interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                        {
                            if (interval_combo[key].LeftType.Equals(Interval.EndTypeEnum.closed))
                            {
                                out_string += " >= ";
                            }
                            else
                            {
                                out_string += " > ";
                            }
                            out_string += interval_combo[key].Minimum;
                        }
                    }
                    else
                    {
                        out_string += key;
                        if (interval_combo[key].LeftType.Equals(Interval.EndTypeEnum.closed))
                        {
                            out_string += " >=";
                        }
                        else
                        {
                            out_string += " >";
                        }
                        out_string += interval_combo[key].Minimum + " && " + key;

                        if (interval_combo[key].RightType.Equals(Interval.EndTypeEnum.closed))
                        {
                            out_string += " <=";
                        }
                        else
                        {
                            out_string += " <";
                        }
                        out_string += interval_combo[key].Maximum;
                    }
                }
            }
            return out_string;
        }


            static public string MRBoolExp_To_String(MRBooleanExpression MRBool_expression)
        {

            string out_string = "";

            out_string += "";
            
            out_string += Factor_Combo_To_string(new NDimension_Factor(MRBool_expression.CategoricalPairs));

            string bc_string = Bool_Combo_To_string(MRBool_expression.BooleanPairs);

            if (!out_string.Equals("") && bc_string.Length > 0)
            {
                out_string += " && " + bc_string;
            }
           
            string ic_string = Interval_Combo_To_string(MRBool_expression.NumericPairs);

            if (!out_string.Equals("") && ic_string.Length > 0)
            {
                out_string += " && " + ic_string;
            }
            return out_string;
        }

        static public string Incomplete_Factors_To_String(Dictionary<NDimension_Interval, List<NDimension_Factor>> Incomplete_Factors)
        {
            string out_string = "There are incomplete factor combinations:\n";

            foreach(NDimension_Interval interval_key in Incomplete_Factors.Keys)
            {
                out_string += "    For the interval: " + Interval_Combo_To_string(interval_key) + "\n";
                foreach(NDimension_Factor factor_combos in Incomplete_Factors[interval_key])
                {
                    out_string += "        " + Factor_Combo_To_string(factor_combos) + "\n";
                }
            }
            return out_string;
        }

        static public string Incomplete_Intervals_To_String(Dictionary<MRBooleanExpression, List<NDimension_Interval>> Incomplete_Intervals)
        {
            string out_string = "There are incomplete intervals:\n";

            foreach (MRBooleanExpression factor_key in Incomplete_Intervals.Keys)
            {
                out_string += "    For the factor combination: " + Factor_Combo_To_string(new NDimension_Factor(factor_key.CategoricalPairs)) + "\n";
                if (Incomplete_Intervals[factor_key] != null)
                {
                    foreach (Dictionary<string, Interval> NDim_Interval in Incomplete_Intervals[factor_key])
                    {
                        out_string += "        " + Interval_Combo_To_string(NDim_Interval) + "\n";
                    }
                } 
                else
                {
                    out_string += "        There are incomplete intervals at higher dimension.\n";
                }
            }
            return out_string;
        }

        static public string Overlapping_Tiers_To_String(List<MRBoolean_Intersection_Result> Overlapping_Tiers)
        {
            string out_string = "There are overlapping tiers:\n";

            foreach (MRBoolean_Intersection_Result intersect_results in Overlapping_Tiers)
            {
                out_string += "    These two tiers:\n    Tier 1: " + MRBoolExp_To_String(intersect_results.Expression_1) + 
                                        ", and\n    Tier 2: " +
                                        MRBoolExp_To_String(intersect_results.Expression_2) + "\n";

                out_string += "        Overlap for this group:\n        ";

                bool factors_exist = false;
                if(intersect_results.Intersection_Result.factor_intersection_results.Count > 0)
                {
                    out_string += Factor_Combo_To_string(intersect_results.Intersection_Result.factor_intersection_results);
                    factors_exist = true;
                }
                if (intersect_results.Intersection_Result.interval_intersection_results.Count > 0)
                {
                    if (factors_exist)
                    {
                        out_string += " && ";
                    }
                    out_string += Interval_Combo_To_string(intersect_results.Intersection_Result.interval_intersection_results);
                }
                out_string += "\n\n";
            }
            return out_string;
        }

        static public string Validation_Results_To_String(Validation_Results validation_results)
        {
            string out_string = "";

            if(validation_results.Incomplete_Factors.Count > 0)
            {
                out_string += Incomplete_Factors_To_String(validation_results.Incomplete_Factors);
            }
            if(validation_results.Incomplete_Intervals.Count > 0)
            {
                out_string += "\n" + Incomplete_Intervals_To_String(validation_results.Incomplete_Intervals);
            }
            if(validation_results.Intersecting_Tiers.Count > 0)
            {
                out_string += "\n" + Overlapping_Tiers_To_String(validation_results.Intersecting_Tiers);
            }
            return out_string;
        }

        static public string Validate_Policy_File(PolicyClass Entire_Policy
                                                  , Dictionary<string, HashSet<string>> Required_Field_List) {

            
            Dictionary<string, Validation_Results> results_list = new Dictionary<string, Validation_Results>();

            List<MRBooleanExpression> donor_filters = new List<MRBooleanExpression>();

            foreach (RuleClass single_donor_filter in Entire_Policy.RuleList) {
                donor_filters.AddRange(single_donor_filter.DonorFilter.GetExpressionsSplitByOrs());
            }

            results_list.Add("Donor Filters"
                             ,Validate_Ruleset(BoolParamToCatParam(donor_filters)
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
                                 , Validate_Ruleset(BoolParamToCatParam(long_expression_list_OR)
                                                    , Required_Field_List));
            }

            string out_string = "";
            foreach(string key in results_list.Keys)
            {
                out_string += "\nFor the rule named: " + key + "\n";
                if(results_list[key].Incomplete_Factors.Count > 0 ||
                    results_list[key].Incomplete_Intervals.Count > 0 ||
                    results_list[key].Intersecting_Tiers.Count > 0)
                {
                    out_string += Validation_Results_To_String(results_list[key]);
                }
                else
                {
                    out_string += "    Valid rule: complete and disjoint\n";
                }
            }

            return out_string;
        }
    }
}