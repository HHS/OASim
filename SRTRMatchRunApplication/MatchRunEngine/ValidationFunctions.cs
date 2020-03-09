using System;
using System.Collections.Generic;
using System.Linq;
using static MatchRunEngine.ValidationMessageStrings;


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
                    foreach(string key in NumericKeys)
                    {
                        expression.FieldRefs.Remove(key);
                    }
                    expression.NumericPairs.Clear();
                }
                if (field_type.Equals("Categorical"))
                {
                    ICollection<string> CategoricalKeys = expression.CategoricalPairs.Keys;
                    foreach (string key in CategoricalKeys)
                    {
                        expression.FieldRefs.Remove(key);
                    }
                    expression.CategoricalPairs.Clear();
                }
                if (field_type.Equals("Boolean"))
                {
                    ICollection<string> BooleanNames = expression.BooleanPairs.Keys;
                    foreach (string key in BooleanNames)
                    {
                        expression.FieldRefs.Remove(key);
                    }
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
            List<MRBooleanExpression> output_tier_list = new List<MRBooleanExpression>();

            foreach(MRBooleanExpression expression in input_tier_list)
            {
                output_tier_list.Add(new MRBooleanExpression(expression));
            }

            foreach (MRBooleanExpression expression in output_tier_list)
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
                        expression.CategoricalPairs.Add(bool_name, (false, new HashSet<string> { bool_value }));
                    }
                    ICollection<string> BooleanNames = expression.BooleanPairs.Keys;
                    expression.FieldRefs.Where(qqq => !BooleanNames.Contains(qqq.Key));
                    expression.BooleanPairs.Clear();
                }
            }
            return output_tier_list;
        }

        //N-Dimension Interval specific
        //

        /// <summary>
        /// A single N-dimension interval. Simply a Dictionary<string, Interval>
        /// </summary>
        /// <param name="Keys">The list of dimension names</param>
        /// <param name="Values">For each dimension name (Key), a single interval <see cref="Interval"/>.</param>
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

        /// <summary>
        /// Find the intersection of two N-dimension intervals
        /// </summary>
        /// <param name="interval_1">An NDimension_Interval <see cref="NDimension_Interval"/>.</param>
        /// <param name="interval_2">An NDimension_Interval <see cref="NDimension_Interval"/>.</param>
        /// <returns>An N-dimension interval, where N is the higher dimension of interval_1 and interval_2.
        /// If the two intervals are not comparable (the dimension names do not match), then the result will be null.
        /// If the two intervals are comparable (the dimension names match or one is a powerset of the other), 
        /// then the result will include the Keys from the higher dimension interval: 
        /// if the intersection in any dimension is empty the Values will all be null, otherwise the pairwise 
        /// intersections will be returned in Values, <see cref="Interval.Intersect"/></returns>
        static public NDimension_Interval Find_NDimension_IntervalIntersection(NDimension_Interval interval_1
                                                                     , NDimension_Interval interval_2
                                                                     )
        {

            NDimension_Interval intersect_result = new NDimension_Interval();
            NDimension_Interval higher_dim_interval = new NDimension_Interval();
            NDimension_Interval lower_dim_interval = new NDimension_Interval();

            List<string> all_dim_names = new List<string>();

            all_dim_names.AddRange(interval_1.Keys);
            all_dim_names.AddRange(interval_2.Keys);
            all_dim_names = all_dim_names.Distinct().ToList();

            if (interval_1.Count >= interval_2.Count)
            {
                higher_dim_interval = interval_1;
                lower_dim_interval = interval_2;
            }
            else {
                higher_dim_interval = interval_2;
                lower_dim_interval = interval_1;
            }

            if (higher_dim_interval.Count == 0)
            {
                return intersect_result;
            }

            if (lower_dim_interval.Count == 0)
            {
                intersect_result = higher_dim_interval;
                return intersect_result;
            }


            foreach (string dim_name in all_dim_names)
            {
                intersect_result.Add(dim_name, null);

                if (higher_dim_interval.ContainsKey(dim_name) &&
                    lower_dim_interval.ContainsKey(dim_name))
                {
                    List<Interval> interval_holder = new List<Interval>();
                    interval_holder.Add(higher_dim_interval[dim_name]);
                    interval_holder.Add(lower_dim_interval[dim_name]);
                    intersect_result[dim_name] = Interval.Intersect(interval_holder)[0];
                }    
                else if (higher_dim_interval.ContainsKey(dim_name))
                {
                    intersect_result[dim_name] = higher_dim_interval[dim_name];
                }
                else if (lower_dim_interval.ContainsKey(dim_name))
                {
                    intersect_result[dim_name] = lower_dim_interval[dim_name];
                }
            }

            if (intersect_result.Values.Any(item => item.IsEmpty()))
            {
                foreach (string key in intersect_result.Keys.ToList())
                {
                    intersect_result[key] = null;
                }
            }

            //    if (!intersection_has_values)
            //    {
            //        foreach (string dim_name in intersect_result.Keys)
            //        {
            //            intersect_result[dim_name] = null;
            //        }
            //    }

            //If all of the shorter keys are in the longer list of keys
            //    if (!lower_dim_interval.Keys.Except(higher_dim_interval.Keys).Any())
            //    {
            //        foreach (string interval_name in higher_dim_interval.Keys)
            //        {
            //            List<Interval> interval_holder = new List<Interval>();
            //            interval_holder.Add(higher_dim_interval[interval_name]);
            //
            //            if (lower_dim_interval.ContainsKey(interval_name))
            //            {
            //                interval_holder.Add(lower_dim_interval[interval_name]);
            //                intersect_result.Add(interval_name
            //                                    , Interval.Intersect(interval_holder)[0]);
            //            }
            //            else {
            //                intersect_result.Add(interval_name
            //                                    , higher_dim_interval[interval_name]);
            //            }
            //        }
            //        //If the intersection in any dimension is empty the multi-dim intersection is empty
            //        if (intersect_result.Values.Any(item => item.IsEmpty())) {
            //            foreach (string key in intersect_result.Keys.ToList())
            //            {
            //                intersect_result[key] = null;
            //            }
            //        }
            //    }
            return intersect_result;
        }


        public class IntervalIntersectionResult
        {
            public NDimension_Interval Interval_1 { get; set; }
            public NDimension_Interval Interval_2 { get; set; }
            public NDimension_Interval Interval_Intersection_Result { get; set; }
        }

        /// <summary>
        /// Find all pairwise intersections in a list of N-dimension intervals
        /// </summary>
        /// <param name="NDimension_Interval_List">A list of NDimension_Interval <see cref="NDimension_Interval"/>.</param>
        /// <returns>Any pariwise intersections that exist; 
        /// the two input intervals will be returned along with the intersection results. 
        /// If all pariwise intersections are null the result is null<see cref="Find_NDimension_IntervalIntersection"/></returns>
        static public List<IntervalIntersectionResult> FindAll_NDimension_IntervalIntersections(List<NDimension_Interval> NDimension_Interval_List)
        {
            List<IntervalIntersectionResult> Result = new List<IntervalIntersectionResult>();

            for (int i = 0; i < NDimension_Interval_List.Count() - 1; i++)
            {
                for (int j = i + 1; j < NDimension_Interval_List.Count(); j++)
                {
                    NDimension_Interval intersect_result = Find_NDimension_IntervalIntersection(NDimension_Interval_List[i]
                                                                                               , NDimension_Interval_List[j]);

                    if (intersect_result.Count > 0)
                    {
                        IntervalIntersectionResult loop_record = new IntervalIntersectionResult();
                        loop_record.Interval_1 = NDimension_Interval_List[i];
                        loop_record.Interval_2 = NDimension_Interval_List[j];
                        loop_record.Interval_Intersection_Result = intersect_result;
                        Result.Add(loop_record);
                    }
                }
            }
            return Result;
        }

        static public List<NDimension_Interval> Find_NDimension_IntervalDisjointUnion(NDimension_Interval reference_multid_interval
                                                                            , NDimension_Interval compare_multid_interval
                                                                            )
        {
            List<NDimension_Interval> union_result = new List<NDimension_Interval>();

            NDimension_Interval higher_dim_interval = new NDimension_Interval();
            NDimension_Interval lower_dim_interval = new NDimension_Interval();

            if (reference_multid_interval.Count == 1 &&
                compare_multid_interval.Count == 1)
            {
                if (!reference_multid_interval.Keys.All(dim_name => compare_multid_interval.ContainsKey(dim_name)))
                {
                    List<NDimension_Interval> union_null = new List<NDimension_Interval>();
                    union_null.Add(reference_multid_interval);
                    union_null.Add(compare_multid_interval);
                    return union_null;
                }
                else
                {
                    foreach (string numeric_var in reference_multid_interval.Keys.ToList())
                    {
                        List<Interval> inteval_holders = new List<Interval> { new Interval(compare_multid_interval[numeric_var])
                                                                                ,new Interval(reference_multid_interval[numeric_var])};
                        List<Interval> union_holder = new List<Interval>(Interval.Union(new List<Interval>(inteval_holders)));
                        foreach(Interval interval in union_holder)
                        {
                            Dictionary<string, Interval> ndim_holder = new Dictionary<string, Interval>();
                            ndim_holder.Add(numeric_var, interval);
                            union_result.Add(new NDimension_Interval(ndim_holder));
                        }
                    }
                    return union_result;
                }
            }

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

            if(!lower_dim_interval.Keys.All(dim_name => higher_dim_interval.ContainsKey(dim_name)))
            {
                List<NDimension_Interval> union_null = new List<NDimension_Interval>();
                union_null.Add(reference_multid_interval);
                union_null.Add(compare_multid_interval);
                return union_null;
            }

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
                //foreach (string numeric_var in result_holder.Keys)
                foreach (string numeric_var in lower_dim_interval.Keys)
                {
                    result_holder_list[0].Add(numeric_var, result_holder[numeric_var][0]);
                }
            }


            union_result = result_holder_list;
            return union_result;
        }

        static public List<NDimension_Interval> FindFirst_IntervalUnion(List<NDimension_Interval> interval_list)
        {
            List<NDimension_Interval> all_union_results = new List<NDimension_Interval>(interval_list);

            for (int i = 0; i < interval_list.Count() - 1; i++)
            {
                for (int j = i + 1; j < interval_list.Count(); j++)
                {
                    List<NDimension_Interval> union_result = Find_NDimension_IntervalDisjointUnion(interval_list[i]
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

        static public List<NDimension_Interval> FindAll_IntervalUnions(List<NDimension_Interval> interval_list)
        {

            List<NDimension_Interval> firstUnion = new List<NDimension_Interval>(FindFirst_IntervalUnion(interval_list));
            if (firstUnion.Count == interval_list.Count)
            {
                return firstUnion;
            }
            if (firstUnion.Count == interval_list.Count - 1)
            {
                return FindAll_IntervalUnions(firstUnion);
            }
            List<NDimension_Interval> return_holder = new List<NDimension_Interval>();
            return return_holder;
        }


        static public Dictionary<string, HashSet<Interval>> Construct_SmallestRightClosed1Dimension_Intervals(List<NDimension_Interval> NDimension_interval_list)
        {
            Dictionary<string, List<object>> all_cutpoints = new Dictionary<string, List<object>>();
            Dictionary<string, List<object>> all_cutpoints_distinct = new Dictionary<string, List<object>>();
            Dictionary<string, HashSet<Interval>> smallest_intervals = new Dictionary<string, HashSet<Interval>>();

            foreach (NDimension_Interval multid_interval in NDimension_interval_list)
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

        static public List<NDimension_Interval> Decompose_RightCloseNDimension_Interval(NDimension_Interval right_closed_interval)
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

        /// <summary>
        /// A single N-dimension factor. Simply a Dictionary<string, string>
        /// </summary>
        /// <param name="Keys">The list of dimension names</param>
        /// <param name="Values">For each dimension name (Key), a single factor level</param>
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

            public NDimension_Factor(Dictionary<string, (bool, HashSet<string> levels)> existing_CategoricalPairs)
            {
                foreach (string key in existing_CategoricalPairs.Keys.ToList())
                {
                    this.Add(key, existing_CategoricalPairs[key].levels.ToList()[0]);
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



        /// <summary>
        /// Find the intersection of two N-dimension factors
        /// </summary>
        /// <param name="factor_1">An NDimension_Factor <see cref="NDimension_Factor"/>.</param>
        /// <param name="factor_2">An NDimension_Factor <see cref="NDimension_Factor"/>.</param>
        /// <returns>An N-dimension factor, where N is the higher dimension of factor_1 and factor_2.
        /// If the two intervals are not comparable (the dimension names do not match), then the result will be null.
        /// If the two intervals are comparable (the dimension names match or one is a powerset of the other), 
        /// then the result will include the Keys from the higher dimension interval: 
        /// if the values in any dimension do not match the Values will all be null, otherwise higher dimension factor
        /// will be returned in Values</returns>
        static public NDimension_Factor Find_NDimension_FactorIntersection(NDimension_Factor factor_1
                                                                 , NDimension_Factor factor_2
                                                                 )
        {
            NDimension_Factor intersect_result = new NDimension_Factor();
            NDimension_Factor higher_dim_factor = new NDimension_Factor();
            NDimension_Factor lower_dim_factor = new NDimension_Factor();

            List<string> all_dim_names = new List<string>();

            all_dim_names.AddRange(factor_1.Keys);
            all_dim_names.AddRange(factor_2.Keys);
            all_dim_names = all_dim_names.Distinct().ToList();

            if (factor_1.Count >= factor_2.Count)
            {
                higher_dim_factor = factor_1;
                lower_dim_factor = factor_2;
            }
            else
            {
                higher_dim_factor = factor_2;
                lower_dim_factor = factor_1;
            }
            
            if(higher_dim_factor.Count == 0)
            {
                return intersect_result;
            }

            if(lower_dim_factor.Count == 0)
            {
                intersect_result = higher_dim_factor;
                return intersect_result;
            }

            bool intersection_has_values = true; 
            foreach(string dim_name in all_dim_names)
            {
                intersect_result.Add(dim_name, null);

                if (higher_dim_factor.ContainsKey(dim_name) && 
                    lower_dim_factor.ContainsKey(dim_name))
                {
                    if (higher_dim_factor[dim_name].Equals(lower_dim_factor[dim_name]))
                    {
                        intersect_result[dim_name] = higher_dim_factor[dim_name];
                    }
                    else
                    {
                        intersection_has_values = false;
                    }
                }
                else if (higher_dim_factor.ContainsKey(dim_name))
                {
                    intersect_result[dim_name] = higher_dim_factor[dim_name];
                }
                else if (lower_dim_factor.ContainsKey(dim_name))
                {
                    intersect_result[dim_name] = lower_dim_factor[dim_name];
                }
            }

            if (!intersection_has_values)
            {
                foreach (string dim_name in all_dim_names)
                {
                    intersect_result[dim_name] = null;
                }
            }


          //  if (lower_dim_factor.Keys.All(item => higher_dim_factor.ContainsKey(item) &&
          //                               higher_dim_factor[item].Equals(lower_dim_factor[item])))
          //  {
          //      intersect_result = higher_dim_factor;
          //  }
          //  else if (lower_dim_factor.Keys.All(item => higher_dim_factor.ContainsKey(item)))
          //  {
          //      foreach (string dim_name in higher_dim_factor.Keys)
          //      {
          //          intersect_result.Add(dim_name, null);
          //      }
          //  }
            return intersect_result;
        }

        public class MRBoolean_Intersection : IEquatable<MRBoolean_Intersection>
        {
            public NDimension_Factor factor_intersection_results { get; set; }
            public NDimension_Interval interval_intersection_results { get; set; }

           //public int total_dimension_n = factor_intersection_results.Count + interval_intersection_results.Count

            public MRBoolean_Intersection() { }

            public MRBoolean_Intersection(MRBoolean_Intersection existing_intersect)
            {
                factor_intersection_results = new NDimension_Factor(existing_intersect.factor_intersection_results);
                interval_intersection_results = new NDimension_Interval(existing_intersect.interval_intersection_results);
            }
             
            public int dimension_n()
            {
                int dim_n = 0;

                if(this.factor_intersection_results != null)
                {
                    dim_n = dim_n + this.factor_intersection_results.Count;
                }
                if (this.interval_intersection_results != null)
                {
                    dim_n = dim_n + this.interval_intersection_results.Count;
                }

                return  dim_n;
            }


            public override int GetHashCode()
            {
                int hash = 17 * 31;

                if (factor_intersection_results != null)
                {
                    List<string> factor_keys = factor_intersection_results.Keys.ToList();
                    factor_keys.Sort();
                    foreach (string key in factor_keys)
                    {
                        hash = hash + key.GetHashCode() + factor_intersection_results[key].GetHashCode();
                    }
                }

                if (interval_intersection_results != null)
                {
                    List<string> interval_keys = interval_intersection_results.Keys.ToList();
                    interval_keys.Sort();
                    foreach (string key in interval_keys)
                    {
                        hash = hash + key.GetHashCode() + interval_intersection_results[key].GetHashCode();
                    }
                }
                return hash;
            }

            public bool MRBool_Intersect_Equal(MRBoolean_Intersection MRBool_Int_1
                                                    , MRBoolean_Intersection MRBool_Int_2)
            {
                if(MRBool_Int_1.interval_intersection_results == null && MRBool_Int_2.interval_intersection_results != null)
                {
                    return false;
                }
                if (MRBool_Int_1.factor_intersection_results == null && MRBool_Int_2.factor_intersection_results != null)
                {
                    return false;
                }
                if (MRBool_Int_2.interval_intersection_results == null && MRBool_Int_1.interval_intersection_results != null)
                {
                    return false;
                }
                if (MRBool_Int_2.factor_intersection_results == null && MRBool_Int_1.factor_intersection_results != null)
                {
                    return false;
                }

                if(MRBool_Int_1.factor_intersection_results != null)
                {
                    if (MRBool_Int_1.factor_intersection_results.Count != MRBool_Int_2.factor_intersection_results.Count)
                    {
                        return false;
                    }

                    if (!MRBool_Int_1.factor_intersection_results.Keys.All(key => MRBool_Int_2.factor_intersection_results.ContainsKey(key)) ||
                    !MRBool_Int_2.factor_intersection_results.Keys.All(key => MRBool_Int_1.factor_intersection_results.ContainsKey(key)))
                    {
                        return false;
                    }

                    foreach (string key in MRBool_Int_1.factor_intersection_results.Keys)
                    {
                        if (!MRBool_Int_1.factor_intersection_results[key].Equals(MRBool_Int_2.factor_intersection_results[key]))
                        {
                            return false;
                        }
                    }
                }
                if (MRBool_Int_1.interval_intersection_results != null)
                {
                    if (MRBool_Int_1.interval_intersection_results.Count != MRBool_Int_2.interval_intersection_results.Count)
                    {
                        return false;
                    }

                    if (!MRBool_Int_1.interval_intersection_results.Keys.All(key => MRBool_Int_2.interval_intersection_results.ContainsKey(key)) ||
                    !MRBool_Int_2.interval_intersection_results.Keys.All(key => MRBool_Int_1.interval_intersection_results.ContainsKey(key)))
                    {
                        return false;
                    }

                    foreach (string key in MRBool_Int_1.interval_intersection_results.Keys)
                    {
                        if (!MRBool_Int_1.interval_intersection_results[key].IsEqual(MRBool_Int_2.interval_intersection_results[key]))
                        {
                            return false;
                        }
                    }
                }
                
                return true;
            }

            public bool Equals(MRBoolean_Intersection mrbool_int)
            {
                return MRBool_Intersect_Equal(this, mrbool_int);
            }

            public override bool Equals(object obj)
            {
                if (obj.GetType() != GetType())
                {
                    return false;
                }

                return Equals(obj as MRBoolean_Intersection);
            }

        }


        /// <summary>
        /// Find the intersection of two MRBooleanExpression expressions (with all BooleanPairs 
        /// converted to CategoricalPairs)
        /// </summary>
        /// <param name="expression_1">An MRBooleanExpression after running BoolParamToCatParam <see cref="BoolParamToCatParam"/>.</param>
        /// <param name="expression_2">An MRBooleanExpression after running BoolParamToCatParam <see cref="BoolParamToCatParam"/>.</param>
        /// <returns>An N-dimension factor, where N is the higher dimension of factor_1 and factor_2, 
        /// and an N-dimension interval.
        /// If either is null the result will be null. 
        /// If the dimension level intersections are null all dimensions will be null</returns>
        static public MRBoolean_Intersection Find_MRBooleanIntersection(MRBooleanExpression expression_1
                                                                        , MRBooleanExpression expression_2
                                                                        )
        {
            MRBoolean_Intersection intersection_results = new MRBoolean_Intersection();
            NDimension_Factor factor_intersection = new NDimension_Factor();
            NDimension_Interval interval_intersection = new NDimension_Interval();

            List<string> exp1_fields = expression_1.CategoricalPairs.Keys.ToList();
            exp1_fields.AddRange(expression_1.NumericPairs.Keys.ToList());

            List<string> exp2_fields = expression_2.CategoricalPairs.Keys.ToList();
            exp2_fields.AddRange(expression_2.NumericPairs.Keys.ToList());

        //    if(exp1_fields.Count >= exp2_fields.Count)
        //    {
        //        if(!exp2_fields.All(field_name => exp1_fields.Contains(field_name)))
        //        {
        //            return intersection_results;
        //        }
        //    }
        //    else
        //    {
        //        if (!exp1_fields.All(field_name => exp2_fields.Contains(field_name)))
        //        {
        //            return intersection_results;
        //        }
        //    }

            factor_intersection = Find_NDimension_FactorIntersection(new NDimension_Factor(expression_1.CategoricalPairs)
                                                           , new NDimension_Factor(expression_2.CategoricalPairs));

            interval_intersection = Find_NDimension_IntervalIntersection(new NDimension_Interval(expression_1.NumericPairs)
                                                               ,new NDimension_Interval(expression_2.NumericPairs));
            if (factor_intersection.Count == 0 && interval_intersection.Count == 0)
            {
                return intersection_results;
            }
            if ((factor_intersection.Count > 0 && 
                factor_intersection.Keys.All(key => factor_intersection[key] == null)) ||
                (interval_intersection.Count > 0 &&
                interval_intersection.Keys.All(key => interval_intersection[key] == null)))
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


        static public MRBoolean_Intersection Find_MRBooleanIntersection(MRBoolean_Intersection expression_1
                                                                        , MRBoolean_Intersection expression_2
                                                                        )
        {
            MRBoolean_Intersection intersection_results = new MRBoolean_Intersection();
            NDimension_Factor factor_intersection = new NDimension_Factor();
            NDimension_Interval interval_intersection = new NDimension_Interval();

            factor_intersection = Find_NDimension_FactorIntersection(expression_1.factor_intersection_results
                                                                     , expression_2.factor_intersection_results);

            interval_intersection = Find_NDimension_IntervalIntersection(expression_1.interval_intersection_results
                                                                        ,expression_2.interval_intersection_results);
            if (factor_intersection.Count == 0 && interval_intersection.Count == 0)
            {
                return intersection_results;
            }
            if ((factor_intersection.Count > 0 &&
                factor_intersection.Keys.All(key => factor_intersection[key] == null)) ||
                (interval_intersection.Count > 0 &&
                interval_intersection.Keys.All(key => interval_intersection[key] == null)))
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

        static public MRBoolean_Intersection Find_MRBooleanIntersection(MRBooleanExpression expression_1
                                                                        , MRBoolean_Intersection expression_2
                                                                        )
        {
            MRBoolean_Intersection intersection_results = new MRBoolean_Intersection();
            NDimension_Factor factor_intersection = new NDimension_Factor();
            NDimension_Interval interval_intersection = new NDimension_Interval();

            factor_intersection = Find_NDimension_FactorIntersection(new NDimension_Factor(expression_1.CategoricalPairs)
                                                                     , new NDimension_Factor(expression_2.factor_intersection_results));

            interval_intersection = Find_NDimension_IntervalIntersection(new NDimension_Interval(expression_1.NumericPairs)
                                                                        , new NDimension_Interval(expression_2.interval_intersection_results));
            if (factor_intersection.Count == 0 && interval_intersection.Count == 0)
            {
                return intersection_results;
            }
            if ((factor_intersection.Count > 0 &&
                factor_intersection.Keys.All(key => factor_intersection[key] == null)) ||
                (interval_intersection.Count > 0 &&
                interval_intersection.Keys.All(key => interval_intersection[key] == null)))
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

        static public List<MRBoolean_Intersection_Result> FindAll_IntersectingTiers(List<MRBooleanExpression> Rule_For_Validation)
        {
            List<MRBooleanExpression> Expression_List = BoolParamToCatParam(Rule_For_Validation);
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
                        intersection_holder.Intersection_Result = Find_MRBooleanIntersection(ref_exp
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

        static public Dictionary<NDimension_Factor, List<NDimension_Interval>> CollectIntervals_ForIntersectingFactors(NDimension_Factor factor_combo
                                                                                                                   ,List<MRBooleanExpression> tiers_with_intervals)
        {
            Dictionary<NDimension_Factor, List<NDimension_Interval>> collected_intervals = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();

            foreach(MRBooleanExpression tier in tiers_with_intervals)
            {
                NDimension_Factor factor_intersection = new NDimension_Factor();

                if (factor_combo.Count > 0 && tier.CategoricalPairs.Count > 0)
                {
                    factor_intersection = Find_NDimension_FactorIntersection(factor_combo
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


        

        static public Dictionary<NDimension_Interval, List<NDimension_Factor>> CollectFactors_ForIntersectingIntervals(NDimension_Interval interval_combo
                                                                                                                   , List<MRBooleanExpression> tiers_with_factors)
        {
            Dictionary<NDimension_Interval, List<NDimension_Factor>> collected_factors = new Dictionary<NDimension_Interval, List<NDimension_Factor>>();

            foreach (MRBooleanExpression tier in tiers_with_factors)
            {
                NDimension_Interval interval_intersection = new NDimension_Interval();
                interval_intersection = Find_NDimension_IntervalIntersection(interval_combo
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
        static public List<Dictionary<string, HashSet<T>>> findSubPowersets<T>(Dictionary<string, HashSet<T>> fields)
        {
            List<string> field_names = fields.Select(item => item.Key).ToList();

            IEnumerable<IEnumerable<string>> power_set_tester = GetPowerSet(field_names);

            
            List<Dictionary<string, HashSet<T>>> holder_list = new List<Dictionary<string, HashSet<T>>>();

            for (int i = 1; i < power_set_tester.Count(); i++)
            {
                Dictionary<string, HashSet<T>> field_holder = new Dictionary<string, HashSet<T>>();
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


        static public List<Dictionary<string, HashSet<T>>> FindAllCombos<T>(Dictionary<string, HashSet<T>> fields)
        {
            List<Dictionary<string, HashSet<T>>> field_combos = findSubPowersets(fields);
            field_combos = field_combos.OrderBy(item => item.Count()).ToList();

            List<Dictionary<string, HashSet<T>>> value_combos = new List<Dictionary<string, HashSet<T>>>();

            foreach (Dictionary<string, HashSet<T>> field in field_combos)
            {

                value_combos.AddRange(GetCartesianProduct(field));
            }

            return value_combos;
        }

        static public List<Dictionary<string, HashSet<T>>> FindAllFactorCombos<T>(Dictionary<string, HashSet<T>> fields)
        {
            List<Dictionary<string, HashSet<T>>> field_combos = findSubPowersets(fields);
            field_combos = field_combos.OrderBy(item => item.Count()).ToList();

            List<Dictionary<string, HashSet<T>>> value_combos = new List<Dictionary<string, HashSet<T>>>();

            foreach (Dictionary<string, HashSet<T>> field in field_combos)
            {

                value_combos.AddRange(GetCartesianProduct(field));
            }

            return value_combos;
        }

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_up(List<NDimension_Factor> factor_collection
                                                                       , List<NDimension_Factor> all_implied_factor_combos)
        {
            List<NDimension_Factor> result_set = new List<NDimension_Factor>(all_implied_factor_combos);

            foreach (NDimension_Factor factor_combo in factor_collection)
            {
                result_set.RemoveAll(implied_factor => implied_factor.Count >= factor_combo.Count &&
                                            factor_combo.Keys.All(dimension_name => implied_factor.ContainsKey(dimension_name) &&
                                                                  implied_factor[dimension_name].Equals(factor_combo[dimension_name])));
            }
            return result_set.Distinct().ToList();
        }

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_keep(List<NDimension_Factor> factor_collection
                                                                         , List<NDimension_Factor> all_implied_factor_combos)
        {
            List<NDimension_Factor> result_set = new List<NDimension_Factor>();

            foreach (NDimension_Factor factor_combo in factor_collection)
            {
                result_set.AddRange(all_implied_factor_combos.Where(implied_factor => implied_factor.Count >= factor_combo.Count &&
                                            factor_combo.Keys.All(dimension_name => implied_factor.ContainsKey(dimension_name) &&
                                                                  implied_factor[dimension_name].Equals(factor_combo[dimension_name]))));
            }
            return result_set.Distinct().ToList();
        }

        static public List<NDimension_Factor> Compare_Two_Sub_Tiers_down(List<NDimension_Factor> factor_collection
                                                                         , List<NDimension_Factor> remaining_implied_factors)
        {
            List<NDimension_Factor> result_set = new List<NDimension_Factor>(remaining_implied_factors);

            foreach (NDimension_Factor factor_combo in factor_collection)
            {
                
                result_set.RemoveAll(implied_factor => implied_factor.Count < factor_combo.Count &&
                                            implied_factor.Keys.All(dimension_name => factor_combo.ContainsKey(dimension_name) &&
                                                                  factor_combo[dimension_name].Equals(implied_factor[dimension_name])));
               
            }
            return result_set.Distinct().ToList();
        }


        static public Dictionary<MRBooleanExpression, List<NDimension_Interval>> Validate_Numeric(List<MRBooleanExpression> Rule_For_Validation)
        {
            Rule_For_Validation = BoolParamToCatParam(Rule_For_Validation);

            Dictionary<MRBooleanExpression, List<NDimension_Interval>> result_set = new Dictionary<MRBooleanExpression, List<NDimension_Interval>>();

            //Objects from the rule: "real" in that the intervals and/or factor combos come right from the ruleset, 
            // they are not constructed (like the intervals defined below)
            List<MRBooleanExpression> tiers_with_intervals = new List<MRBooleanExpression>();
            tiers_with_intervals = Rule_For_Validation.Where(item => item.NumericPairs.Count > 0).ToList();
            //Just the factor combos that have intervals
            List<MRBooleanExpression> tiers_with_intervals_removed = MRExpressionList_ReduceFiltersByType(tiers_with_intervals);

           // tiers_with_intervals_removed = BoolParamToCatParam(tiers_with_intervals_removed);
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
                intersecting_factors = CollectIntervals_ForIntersectingFactors(new NDimension_Factor(factor_combo.CategoricalPairs), tiers_with_intervals);

                Dictionary<string, HashSet<Interval>> smallest_1d_intervals = new Dictionary<string, HashSet<Interval>>();
                List<Dictionary<string, HashSet<Interval>>> all_multid_interval_combos = new List<Dictionary<string, HashSet<Interval>>>();
                List<NDimension_Interval> all_multid_interval_combos_list = new List<NDimension_Interval>();

                if (intersecting_factors.Keys.All(item =>  item.Count <= factor_combo.CategoricalPairs.Count))
                {
                    foreach(NDimension_Factor combo in intersecting_factors.Keys)
                    {
                        intervals_per_factor_combo.AddRange(intersecting_factors[combo]);
                    }
                    
                    smallest_1d_intervals = Construct_SmallestRightClosed1Dimension_Intervals(intervals_per_factor_combo);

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
                        List<NDimension_Interval> decomposed_multid_interval = Decompose_RightCloseNDimension_Interval(constructed_multid_interval);

                        List<NDimension_Interval> all_tiers_plus_constructed = new List<NDimension_Interval>();
                        all_tiers_plus_constructed.AddRange(intervals_per_factor_combo);
                        all_tiers_plus_constructed.AddRange(decomposed_multid_interval);

                        List<IntervalIntersectionResult> intersection_holder = FindAll_NDimension_IntervalIntersections(all_tiers_plus_constructed);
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
                                    dimension_covered = covered_interval.ContainsKey(num_var) && decomposed_component[num_var].IsEqual(covered_interval[num_var]) ||
                                        !covered_interval.ContainsKey(num_var);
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
                        uncovered_multid_intervals.AddRange(FindAll_IntervalUnions(uncovered_multid_intervals_smallest));
                    }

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
                            NDimension_Factor holder = Find_NDimension_FactorIntersection(fact_comb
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



        static public List<MRBoolean_Intersection> Validate_All_Of_Em(List<MRBooleanExpression> rule_for_validation
                                                                        , Dictionary<string, HashSet<string>> RequiredFieldsList)
        {
            //rule_for_validation = BoolParamToCatParam(rule_for_validation);

            //Find All Interval Combos at the Highest Dimension
            MRBoolean_Intersection_Result tester = new MRBoolean_Intersection_Result();
            List<MRBoolean_Intersection> expanded_results_set = new List<MRBoolean_Intersection>();

            List<NDimension_Interval> all_intervals = new List<NDimension_Interval>();

            foreach (MRBooleanExpression tier in rule_for_validation) 
            {
                all_intervals.Add(new NDimension_Interval(tier.NumericPairs));
            }
            all_intervals.Distinct().ToList();

            Dictionary<string, HashSet<Interval>> smallest_1d_intervals = new Dictionary<string, HashSet<Interval>>();
            List<Dictionary<string, HashSet<Interval>>> all_multid_interval_combos = new List<Dictionary<string, HashSet<Interval>>>();
            List<NDimension_Interval> all_multid_interval_combos_list = new List<NDimension_Interval>();


            smallest_1d_intervals = Construct_SmallestRightClosed1Dimension_Intervals(all_intervals);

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
            List<NDimension_Interval> decomposed_multid_intervals = new List<NDimension_Interval>();

            foreach (NDimension_Interval constructed_multid_interval in all_multid_interval_combos_list)
            {
                decomposed_multid_intervals.AddRange(Decompose_RightCloseNDimension_Interval(constructed_multid_interval));
            }

            //Find All Factor Combos at the Highest Dimension
            List<NDimension_Factor> all_factors = new List<NDimension_Factor>();

            foreach (MRBooleanExpression tier in rule_for_validation)
            {
                all_factors.Add(new NDimension_Factor(tier.CategoricalPairs));
            }
            all_factors.Distinct().ToList();

            List<MRBooleanExpression> category_only_tiers = MRExpressionList_ReduceFiltersByType(rule_for_validation
                                                                                                     , "Numeric");
            
            Dictionary<string, HashSet<string>> all_cat_field_levels_present = GetAllCatBoolFieldsLevels(category_only_tiers
                                                                                                                 , RequiredFieldsList);

            rule_for_validation = BoolParamToCatParam(rule_for_validation);


            List<Dictionary<string, HashSet<string>>> all_multid_factor_combos = new List<Dictionary<string, HashSet<string>>>();
            List<NDimension_Factor> all_multid_factor_combos_list = new List<NDimension_Factor>();
            all_multid_factor_combos = GetCartesianProduct(all_cat_field_levels_present);

            List<NDimension_Factor> outer_list_holder2 = new List<NDimension_Factor>();
            foreach (Dictionary<string, HashSet<string>> multi_factor in all_multid_factor_combos)
            {
                NDimension_Factor list_holder = new NDimension_Factor();

                foreach (string string_var in multi_factor.Keys)
                {
                    list_holder.Add(string_var, multi_factor[string_var].ToList()[0]);

                }
                outer_list_holder2.Add(list_holder);
            }
            all_multid_factor_combos_list.AddRange(outer_list_holder2);

            //List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_field_levels_present);

            if(all_multid_factor_combos_list[0].Count == 0 &&
                decomposed_multid_intervals[0].Count == 0)
            {
                return expanded_results_set;
            }

            //Combine the Factors and the Intervals
            List<MRBoolean_Intersection> tester2 = new List<MRBoolean_Intersection>();

            if(all_multid_factor_combos_list.Count> 0 &&
                decomposed_multid_intervals.Count > 0)
            {
                for (int i = 0; i < all_multid_factor_combos_list.Count; i++)
                {
                    for (int j = 0; j < decomposed_multid_intervals.Count; j++)
                    {
                        MRBoolean_Intersection holder = new MRBoolean_Intersection();
                        holder.factor_intersection_results = all_multid_factor_combos_list[i];
                        holder.interval_intersection_results = decomposed_multid_intervals[j];

                        tester2.Add(holder);
                    }
                }
            }

            //Remove all of the smallest implied combos that have an intersection with a tier
            for(int i = tester2.Count - 1; i > -1; i--)
            {
                for(int j = 0; j < rule_for_validation.Count; j++)
                {
                    MRBoolean_Intersection intersect_holder = new MRBoolean_Intersection();

                    intersect_holder = Find_MRBooleanIntersection(rule_for_validation[j]
                                                                    , tester2[i]);
                    if (intersect_holder.interval_intersection_results.Any(item => item.Value == null) ||
                        intersect_holder.factor_intersection_results.Any(item => item.Value == null))
                    {
                        
                    } else
                    {
                        tester2.RemoveAt(i);
                        break;
                    }
                }
            }

            //If there are any implied tiers left over Union the intervals to take care of the edges: (10,20) U [20,20] = (10,20]
            Dictionary<NDimension_Factor, List<NDimension_Interval>> output_missing_tiers = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();
            Dictionary<NDimension_Factor, List<NDimension_Interval>> output_missing_tiers_collected = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();
            List<MRBoolean_Intersection> output_list = new List<MRBoolean_Intersection>();

            if (tester2.Count > 0)
            {
                foreach(MRBoolean_Intersection result in tester2)
                {
                    if (!output_missing_tiers.ContainsKey(result.factor_intersection_results))
                    {
                        output_missing_tiers.Add(result.factor_intersection_results
                                                    , new List<NDimension_Interval>{ result.interval_intersection_results });
                    } else 
                    {
                        output_missing_tiers[result.factor_intersection_results].Add(result.interval_intersection_results);
                    }
                }
                foreach(NDimension_Factor factor in output_missing_tiers.Keys)
                {
                    output_missing_tiers_collected.Add(factor
                                                        ,FindAll_IntervalUnions(output_missing_tiers[factor]));
                }
            }

            List<MRBoolean_Intersection> result_set = new List<MRBoolean_Intersection>();

            foreach(NDimension_Factor factor in output_missing_tiers_collected.Keys)
            {
                foreach(NDimension_Interval interv in output_missing_tiers_collected[factor])
                {
                    MRBoolean_Intersection result_set_holder = new MRBoolean_Intersection();
                    result_set_holder.factor_intersection_results = factor;
                    result_set_holder.interval_intersection_results = interv;
                    result_set.Add(result_set_holder);
                }
            }

            //Find lower levels for the remaining combos

            

            foreach(MRBoolean_Intersection inter in result_set)
            {
                List<string> field_names = new List<string>();
                field_names.AddRange(inter.factor_intersection_results.Keys.ToList());
                field_names.AddRange(inter.interval_intersection_results.Keys.ToList());

                IEnumerable<IEnumerable<string>> power_set_tester = GetPowerSet(field_names);
                List<MRBoolean_Intersection> expanded_results_set_holder = new List<MRBoolean_Intersection>();

                for (int i = 1; i < power_set_tester.Count(); i++)
                {
                    List<string> field_names_holder = new List<string>();
                    field_names_holder.AddRange(power_set_tester.ElementAt(i));
                    MRBoolean_Intersection inter_holder = new MRBoolean_Intersection();

                    foreach (string field_name in field_names_holder)
                    {
                        if (inter.factor_intersection_results.ContainsKey(field_name))
                        {
                            NDimension_Factor factor_holder = new NDimension_Factor();
                            factor_holder.Add(field_name
                                              , inter.factor_intersection_results[field_name]);
                            inter_holder.factor_intersection_results = factor_holder;
                        }
                        else if (inter.interval_intersection_results.ContainsKey(field_name))
                        {
                            NDimension_Interval interval_holder = new NDimension_Interval();
                            interval_holder.Add(field_name
                                                , inter.interval_intersection_results[field_name]);
                            inter_holder.interval_intersection_results = interval_holder;
                        }
                    }
                    expanded_results_set_holder.Add(inter_holder);
                }
                expanded_results_set.AddRange(expanded_results_set_holder);
                expanded_results_set.Add(inter);
            }

            List<MRBoolean_Intersection> distinct_output =  expanded_results_set.Distinct().OrderBy(item => item.dimension_n()).ToList();

            return distinct_output;

        }



            static public Dictionary<NDimension_Interval, List<NDimension_Factor>> Validate_Categorical(List<MRBooleanExpression> rule_for_validation
                                                                                                         , Dictionary<string, HashSet<string>> RequiredFieldsList)
        {

            List<string> bool_field_names = rule_for_validation.SelectMany(mrbool => mrbool.BooleanPairs.Keys).Distinct().ToList();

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

                rule_for_validation = BoolParamToCatParam(rule_for_validation);

                foreach (MRBooleanExpression numeric_tier in numeric_only_tiers)
                {
                    List<NDimension_Factor> category_only_list = new List<NDimension_Factor>();
                    List<string> cat_column_names = new List<string>();

                    if (numeric_tier.NumericPairs.Count > 0)
                    {
                        Dictionary<NDimension_Interval, List<NDimension_Factor>> testing = CollectFactors_ForIntersectingIntervals(new NDimension_Interval(numeric_tier.NumericPairs)
                                                                                                                                                          , rule_for_validation);

                        foreach (NDimension_Interval key in testing.Keys.ToList())
                        {
                            category_only_list.AddRange(testing[key]);

                            foreach (NDimension_Factor factor_combo in testing[key])
                            {
                                cat_column_names.AddRange(factor_combo.Keys.ToList());
                            }
                        }
                    }
                    else
                    {
                        foreach(MRBooleanExpression tier in rule_for_validation)
                        {
                            cat_column_names.AddRange(tier.CategoricalPairs.Keys.ToList());
                            category_only_list.Add(new NDimension_Factor(tier.CategoricalPairs));
                        }
                    }

                    cat_column_names = cat_column_names.Distinct().ToList();
                    category_only_list = category_only_list.Distinct().ToList();

                //    foreach(NDimension_Factor factor in category_only_list)
                //    {
                //        foreach(string field_name in bool_field_names)
                //        {
                //            if (!factor.ContainsKey(field_name))
                //            {
                //                factor.Add(field_name, "false");
                //            }
                //        }
                //    }


                    List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_field_levels_present.Where(item => cat_column_names.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value));

                //    for(int i = all_level_combos.Count - 1; i > -1; i--)
                //    {
                //        foreach(string key in all_level_combos[i].Keys.ToList())
                //        {
                //            if (all_level_combos[i][key].Contains("false"))
                //            {
                //                all_level_combos.RemoveAt(i);
                //                break;
                //            }
                //        }
                //    }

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
            public List<MRBoolean_Intersection> Incomplete_Combos { get; set; }
            public List<string> Unhandled_Expressions { get; set; }
        }

        static public Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          , Dictionary<string, HashSet<string>> Required_Field_List) {
            var results = new Validation_Results();

            //var results1 = Verify_Complete(Long_Rule_Set, Required_Field_List);

            List<string> error_holder = new List<string>();

            foreach (MRBooleanExpression filter in Long_Rule_Set)
            {
                if (!filter.ValidationFlag.can_be_validated)
                {
                    error_holder.Add(filter.ValidationFlag.error_type.GetValueOrDefault().ToString());
                }
            }

            results.Unhandled_Expressions = error_holder;

            if(results.Unhandled_Expressions.Count > 0)
            {
                results.Intersecting_Tiers = new List<MRBoolean_Intersection_Result>();
                results.Incomplete_Intervals = new Dictionary<MRBooleanExpression, List<NDimension_Interval>>();
                results.Incomplete_Factors = new Dictionary<NDimension_Interval, List<NDimension_Factor>>();
            }

            if (results.Unhandled_Expressions.Count == 0)
            {
                results.Intersecting_Tiers = FindAll_IntersectingTiers(Long_Rule_Set);
                results.Incomplete_Intervals = Validate_Numeric(Long_Rule_Set);
                results.Incomplete_Factors = Validate_Categorical(Long_Rule_Set
                                                                   , Required_Field_List);
                results.Incomplete_Combos = Validate_All_Of_Em(Long_Rule_Set
                                                                   , Required_Field_List);
                
            }
            return results;
        }

        public class Validation_Results_Output
        {
            public bool All_Rules_Valid { get; set; }
            public List<string> Messages { get; set; }
        }

            static public Validation_Results_Output Validate_Policy_File(PolicyClass Entire_Policy
                                                  , Dictionary<string, HashSet<string>> Required_Field_List
                                                    , List<ExpressionFieldDescriptor> screened) {

            
            Dictionary<string, Validation_Results> results_list = new Dictionary<string, Validation_Results>();

            List<ExpressionFieldDescriptor> holder = screened;

            List<MRBooleanExpression> tester = new List<MRBooleanExpression>();
            List<MRBooleanExpression> tester_long = new List<MRBooleanExpression>();

            foreach(ExpressionFieldDescriptor screened_exp in screened.Where(item => item.SpecificTier).ToList())
            {
                tester.Add(new MRBooleanExpression(screened_exp.Expression));
            }

            foreach(MRBooleanExpression screened_field in tester)
            {
                tester_long.AddRange(screened_field.GetExpressionsSplitByOrs());
            }

            List<MRBooleanExpression> donor_filters = new List<MRBooleanExpression>();

            foreach (RuleClass single_donor_filter in Entire_Policy.RuleList) {
                if (single_donor_filter.DonorFilter.ValidationFlag.can_be_validated)
                {
                    donor_filters.AddRange(single_donor_filter.DonorFilter.GetExpressionsSplitByOrs());
                }
                else
                {
                    donor_filters.Add(single_donor_filter.DonorFilter);
                }
            }

            foreach (MRBooleanExpression filter in donor_filters)
            {

                List<string> keys = new List<string>(filter.CategoricalPairs.Keys);
                foreach (string key in keys)
                {
                    HashSet<string> hashholder = new HashSet<string>();

                    foreach (string hashvalue in filter.CategoricalPairs[key].levels)
                    {
                        hashholder.Add(hashvalue.Trim('\''));

                    }
                    filter.CategoricalPairs[key] = (filter.CategoricalPairs[key].needs_validation, hashholder);
                    //filter.CategoricalPairs[key] = filter.CategoricalPairs[key].Select(x => x.Trim('\''));
                }
            }



            results_list.Add("Donor Filters"
                             ,Validate_Ruleset(donor_filters
                                               , Required_Field_List));

            //List<MRBooleanExpression> long_expression_list_OR = new List<MRBooleanExpression>();

            foreach (RuleClass rule_class in Entire_Policy.RuleList) {

                List<MRBooleanExpression> long_expression_list_OR = new List<MRBooleanExpression>();

                foreach (TierClass tier_class in rule_class.TierList)
                {
                    if (tier_class.CandidateFilter.ValidationFlag.can_be_validated)
                    {
                        long_expression_list_OR.AddRange(tier_class.CandidateFilter.GetExpressionsSplitByOrs());
                    }
                    else
                    {
                        long_expression_list_OR.Add(tier_class.CandidateFilter);
                    }
                }

                long_expression_list_OR.AddRange(tester_long);

                foreach (MRBooleanExpression filter in long_expression_list_OR)
                {

                    List<string> keys = new List<string>(filter.CategoricalPairs.Keys);
                    foreach (string key in keys)
                    {
                        HashSet<string> hashholder = new HashSet<string>();

                        foreach (string hashvalue in filter.CategoricalPairs[key].levels) {
                            hashholder.Add(hashvalue.Trim('\''));

                        }
                        filter.CategoricalPairs[key] = (filter.CategoricalPairs[key].needs_validation, hashholder);
                        //filter.CategoricalPairs[key] = filter.CategoricalPairs[key].Select(x => x.Trim('\''));
                    }
                }

                results_list.Add(rule_class.Name
                                 , Validate_Ruleset(long_expression_list_OR
                                                    , Required_Field_List));
            }

            string out_string = "";
            bool all_rules_valid = true; 

            foreach(string key in results_list.Keys)
            {
                if (key.Equals("Donor Filters"))
                {
                    out_string += "The collection of DonorFilter conditions:\n";
                }
                else
                {
                    out_string += "\nThe rule named: " + key + "\n";
                }

                if(results_list[key].Incomplete_Factors.Count > 0 ||
                    results_list[key].Incomplete_Intervals.Count > 0 ||
                    results_list[key].Intersecting_Tiers.Count > 0 ||
                    results_list[key].Unhandled_Expressions.Count > 0)
                {
                    out_string += Validation_Results_To_String(results_list[key]);
                    all_rules_valid = false;
                }
                else
                {
                    out_string += "    Is a valid partitioning rule: complete and disjoint\n\n";
                }
            }

            List<string> out_string_list = out_string.Split(
                                            new[] { "\r\n", "\r", "\n" },
                                            StringSplitOptions.None).ToList();

            Validation_Results_Output return_collection = new Validation_Results_Output();
            return_collection.All_Rules_Valid = all_rules_valid;
            return_collection.Messages = out_string_list;
            return return_collection;
        }
    }
}