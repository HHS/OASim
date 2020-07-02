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
        /// Collects all categorical and boolean fields present in a list of tiers, 
        /// and for each field collects all factor levels (true/false for booleans) 
        /// present in all of the input 
        /// </summary>
        /// <param name="input_tier_list">The list of tiers whose categorical/boolean fields are being collected</param>
        /// <param name="field_level_reference_dictionary">A dictionary with all fields present in the entire policy, 
        /// and for each field all of the levels present</param>
        /// <returns>A dictionary with each field and all of its levels</returns>
        static private Dictionary<string, HashSet<string>> GetAllFactorFieldsLevels(List<MRBooleanExpression> input_tier_list
                                                                                    , Dictionary<string, RequiredField> field_level_reference_dictionary)
        {

            Dictionary<string, HashSet<string>> categorical_values = new Dictionary<string, HashSet<string>>();

            List<string> cat_names = input_tier_list.SelectMany(item => item.CategoricalPairs.Keys).
                                                Distinct().ToList();

            categorical_values = field_level_reference_dictionary.Where(item => cat_names.Any(names => names.Equals(item.Key))).
                                               ToDictionary(item => item.Key, item => item.Value.Levels);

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
        static private List<MRBooleanExpression> BoolParamToCatParam(List<MRBooleanExpression> input_tier_list)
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
        static private NDimension_Interval Find_NDimension_IntervalIntersection(NDimension_Interval interval_1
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
            return intersect_result;
        }

        static private List<NDimension_Interval> Find_NDimension_IntervalDisjointUnion(NDimension_Interval reference_ndim_interval
                                                                            , NDimension_Interval compare_ndim_interval
                                                                            )
        {

            List<NDimension_Interval> union_result = new List<NDimension_Interval>();

            NDimension_Interval intersect_result = Find_NDimension_IntervalIntersection(reference_ndim_interval
                                                                                          , compare_ndim_interval);
            

            NDimension_Interval higher_dim_interval = new NDimension_Interval();
            NDimension_Interval lower_dim_interval = new NDimension_Interval();

            if (reference_ndim_interval.Count == 1 &&
                compare_ndim_interval.Count == 1)
            {
                if (!reference_ndim_interval.Keys.All(dim_name => compare_ndim_interval.ContainsKey(dim_name)))
                {
                    List<NDimension_Interval> union_null = new List<NDimension_Interval>();
                    union_null.Add(reference_ndim_interval);
                    union_null.Add(compare_ndim_interval);
                    return union_null;
                }
                else
                {
                    foreach (string numeric_var in reference_ndim_interval.Keys.ToList())
                    {
                        List<Interval> inteval_holders = new List<Interval> { new Interval(compare_ndim_interval[numeric_var])
                                                                                ,new Interval(reference_ndim_interval[numeric_var])};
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

            if (reference_ndim_interval.Count >= compare_ndim_interval.Count)
            {
                higher_dim_interval = reference_ndim_interval;
                lower_dim_interval = compare_ndim_interval;
            }
            else
            {
                higher_dim_interval = compare_ndim_interval;
                lower_dim_interval = reference_ndim_interval;
            }


            int matching_dimensions = 0;

            if(!lower_dim_interval.Keys.All(dim_name => higher_dim_interval.ContainsKey(dim_name)))
            {
                List<NDimension_Interval> union_null = new List<NDimension_Interval>();
                union_null.Add(reference_ndim_interval);
                union_null.Add(compare_ndim_interval);
                return union_null;
            }

            foreach (string numeric_var in lower_dim_interval.Keys)
            {
                if (reference_ndim_interval[numeric_var].IsEqual(compare_ndim_interval[numeric_var]))
                {
                    matching_dimensions++;
                }
            }
            if (higher_dim_interval.Count == lower_dim_interval.Count)
            {
                if (matching_dimensions == reference_ndim_interval.Count)
                {
                    union_result.Add(reference_ndim_interval);
                    return union_result;
                }
                if (matching_dimensions != reference_ndim_interval.Count - 1)
                {
                    union_result.Add(reference_ndim_interval);
                    union_result.Add(compare_ndim_interval);
                    return union_result;
                }
            }
            else
            {
                if (matching_dimensions != lower_dim_interval.Count)
                {
                    union_result.Add(reference_ndim_interval);
                    union_result.Add(compare_ndim_interval);
                    return union_result;
                }
            }


            Dictionary<string, List<Interval>> result_holder = new Dictionary<string, List<Interval>>();
            string disjoint_union_result = null;

            foreach (string numeric_var in lower_dim_interval.Keys)
            {
                if (reference_ndim_interval[numeric_var].IsEqual(compare_ndim_interval[numeric_var]))
                {
                    result_holder.Add(numeric_var, new List<Interval> { reference_ndim_interval[numeric_var] });
                }
                if (!reference_ndim_interval[numeric_var].IsEqual(compare_ndim_interval[numeric_var]))
                {
                    List<Interval> inteval_holders = new List<Interval> { reference_ndim_interval[numeric_var], compare_ndim_interval[numeric_var] };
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

        static private List<NDimension_Interval> FindFirst_IntervalUnion(List<NDimension_Interval> interval_list)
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

        static private List<NDimension_Interval> FindAll_IntervalUnions(List<NDimension_Interval> interval_list)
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


        static private Dictionary<string, HashSet<Interval>> Construct_SmallestRightClosed1Dimension_Intervals(List<NDimension_Interval> NDimension_interval_list)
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

        static private List<NDimension_Interval> Decompose_RightCloseNDimension_Interval(NDimension_Interval right_closed_interval)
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
        static private NDimension_Factor Find_NDimension_FactorIntersection(NDimension_Factor factor_1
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
            
            return intersect_result;
        }

        public class NDimension_MRBoolean : IEquatable<NDimension_MRBoolean>
        {
            public NDimension_Factor factor_intersection_results { get; set; }
            public NDimension_Interval interval_intersection_results { get; set; }

            //private int total_dimension_n = factor_intersection_results.Count + interval_intersection_results.Count

            public NDimension_MRBoolean() { }

            public NDimension_MRBoolean(NDimension_MRBoolean existing_intersect)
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

            public bool MRBool_Intersect_Equal(NDimension_MRBoolean MRBool_Int_1
                                                    , NDimension_MRBoolean MRBool_Int_2)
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

            public bool Equals(NDimension_MRBoolean mrbool_int)
            {
                return MRBool_Intersect_Equal(this, mrbool_int);
            }

            public override bool Equals(object obj)
            {
                if (obj.GetType() != GetType())
                {
                    return false;
                }

                return Equals(obj as NDimension_MRBoolean);
            }

        }


        static private NDimension_MRBoolean Find_MRBooleanIntersection(NDimension_MRBoolean expression_1
                                                                        , NDimension_MRBoolean expression_2
                                                                        )
        {
            NDimension_MRBoolean intersection_results = new NDimension_MRBoolean();
            NDimension_Factor factor_intersection = new NDimension_Factor();
            NDimension_Interval interval_intersection = new NDimension_Interval();

            factor_intersection = Find_NDimension_FactorIntersection(expression_1.factor_intersection_results
                                                                     , expression_2.factor_intersection_results);

            interval_intersection = Find_NDimension_IntervalIntersection(expression_1.interval_intersection_results
                                                                        , expression_2.interval_intersection_results);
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
        static private NDimension_MRBoolean Find_MRBooleanIntersection(MRBooleanExpression expression_1
                                                                        , MRBooleanExpression expression_2
                                                                        )
        {
            NDimension_MRBoolean exp1 = new NDimension_MRBoolean();
            NDimension_MRBoolean exp2 = new NDimension_MRBoolean();

            exp1.factor_intersection_results = new NDimension_Factor(expression_1.CategoricalPairs);
            exp1.interval_intersection_results = new NDimension_Interval(expression_1.NumericPairs);

            exp2.factor_intersection_results = new NDimension_Factor(expression_2.CategoricalPairs);
            exp2.interval_intersection_results = new NDimension_Interval(expression_2.NumericPairs);

            NDimension_MRBoolean intersection_results = Find_MRBooleanIntersection(exp1, exp2);
            return intersection_results;
        }


        static private NDimension_MRBoolean Find_MRBooleanIntersection(MRBooleanExpression expression_1
                                                                        , NDimension_MRBoolean expression_2
                                                                        )
        {
            NDimension_MRBoolean exp1 = new NDimension_MRBoolean();
            NDimension_MRBoolean exp2 = new NDimension_MRBoolean();

            exp1.factor_intersection_results = new NDimension_Factor(expression_1.CategoricalPairs);
            exp1.interval_intersection_results = new NDimension_Interval(expression_1.NumericPairs);

            exp2.factor_intersection_results = new NDimension_Factor(expression_2.factor_intersection_results);
            exp2.interval_intersection_results = new NDimension_Interval(expression_2.interval_intersection_results);

            NDimension_MRBoolean intersection_results = Find_MRBooleanIntersection(exp1, exp2);
            return intersection_results;
        }

        public class NDimension_MRBoolean_Intersection_Result
        {
            public MRBooleanExpression Expression_1 { get; set; }
            public MRBooleanExpression Expression_2 { get; set; }
            public NDimension_MRBoolean Intersection_Result { get; set; }
        }

        static private List<NDimension_MRBoolean_Intersection_Result> FindAll_IntersectingTiers(List<MRBooleanExpression> Rule_For_Validation)
        {
            List<MRBooleanExpression> Expression_List = BoolParamToCatParam(Rule_For_Validation);
            List<NDimension_MRBoolean_Intersection_Result> result_set = new List<NDimension_MRBoolean_Intersection_Result>();

            if (Expression_List.Count > 1)
            {
                for (int i = 0; i < Expression_List.Count() - 1; i++)
                {
                    for (int j = i + 1; j < Expression_List.Count(); j++)
                    {
                        NDimension_MRBoolean_Intersection_Result intersection_holder = new NDimension_MRBoolean_Intersection_Result();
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

        //combinatorics
        static private List<string> permutations(string text, List<string> result, int numberOfDigits, int numberOfChars)
        {
            //List<string> holder = new List<string>();
            if (numberOfDigits > 0)
                for (int j = 0; j < numberOfChars; j++)
                    permutations(text + j.ToString(), result, numberOfDigits - 1, numberOfChars);
            else result.Add(text);
            return result;
        }

        static private IEnumerable<IEnumerable<T>> CartesianProduct<T>(this IEnumerable<IEnumerable<T>> sequences)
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

        static private List<Dictionary<string, T>> GetCartesianProduct<T>(Dictionary<string, HashSet<T>> input_dictionary)
        {
            List<IEnumerable<T>> combo_Tester = input_dictionary.Select(item => item.Value).CartesianProduct().ToList();
            List<Dictionary<string, T>> output_list = new List<Dictionary<string, T>>();

            foreach (IEnumerable<T> combo in combo_Tester)
            {
                int i = 0;
                Dictionary<string, T> output_dictionary = new Dictionary<string, T>();

                foreach (string key in input_dictionary.Keys)
                {
                    output_dictionary.Add(key, combo.ElementAt(i));
                    i++;
                }
                output_list.Add(output_dictionary);
            }
            return output_list;
        }

        static private IEnumerable<IEnumerable<T>> GetPowerSet<T>(List<T> list)
        {
            return from m in Enumerable.Range(0, 1 << list.Count)
                   select
                       from i in Enumerable.Range(0, list.Count)
                       where (m & (1 << i)) != 0
                       select list[i];
        }


        static private List<NDimension_MRBoolean> FindAll_MissingCombinations(List<MRBooleanExpression> rule_for_validation
                                                                        , Dictionary<string, RequiredField> RequiredFieldsList)
        {
            List<NDimension_MRBoolean> uncovered_combinations_return_list = new List<NDimension_MRBoolean>();

            //Find All Interval Combos at the Highest Dimension
            List<NDimension_Interval> all_intervals_in_rule = rule_for_validation
                                                                .Where(item => item.NumericPairs.Count > 0)
                                                                .Select(item => new NDimension_Interval(item.NumericPairs))
                                                                .Distinct()
                                                                .ToList();

            Dictionary<string, HashSet<Interval>> smallest_1d_intervals = Construct_SmallestRightClosed1Dimension_Intervals(all_intervals_in_rule);

            List<NDimension_Interval> all_multid_interval_combos = GetCartesianProduct(smallest_1d_intervals)
                                                                     .Select(item => new NDimension_Interval(item))
                                                                     .ToList();

            List<NDimension_Interval> decomposed_multid_interval_combos = all_multid_interval_combos
                                                                            .SelectMany(item => Decompose_RightCloseNDimension_Interval(item))
                                                                            .ToList();

            //Find All Factor Combos at the Highest Dimension
           Dictionary<string, HashSet<string>> all_cat_field_levels_present = GetAllFactorFieldsLevels(rule_for_validation
                                                                                                          , RequiredFieldsList);

            List<NDimension_Factor> all_multid_factor_combos = GetCartesianProduct(all_cat_field_levels_present)
                                                                 .Select(item => new NDimension_Factor(item))
                                                                 .ToList();

            if(all_multid_factor_combos[0].Count == 0 &&
                decomposed_multid_interval_combos[0].Count == 0)
            {
                return uncovered_combinations_return_list;
            }

            //Combine the Factors and the Intervals
            List<NDimension_MRBoolean> all_factor_interval_combos = new List<NDimension_MRBoolean>();

            if(all_multid_factor_combos.Count> 0 &&
                decomposed_multid_interval_combos.Count > 0)
            {
                for (int i = 0; i < all_multid_factor_combos.Count; i++)
                {
                    for (int j = 0; j < decomposed_multid_interval_combos.Count; j++)
                    {
                        NDimension_MRBoolean holder = new NDimension_MRBoolean();
                        holder.factor_intersection_results = all_multid_factor_combos[i];
                        holder.interval_intersection_results = decomposed_multid_interval_combos[j];

                        all_factor_interval_combos.Add(holder);
                    }
                }
            }

            //Remove all of the smallest implied combos that have an intersection with a tier
            for(int i = all_factor_interval_combos.Count - 1; i > -1; i--)
            {
                for(int j = 0; j < rule_for_validation.Count; j++)
                {
                    NDimension_MRBoolean intersect_holder = new NDimension_MRBoolean();

                    intersect_holder = Find_MRBooleanIntersection(rule_for_validation[j]
                                                                    , all_factor_interval_combos[i]);
                    if (intersect_holder.interval_intersection_results.Any(item => item.Value == null) ||
                        intersect_holder.factor_intersection_results.Any(item => item.Value == null))
                    {
                        
                    } else
                    {
                        all_factor_interval_combos.RemoveAt(i);
                        break;
                    }
                }
            }

            //If there are any implied tiers left over Union the intervals to take care of the edges: (10,20) U [20,20] = (10,20]
            Dictionary<NDimension_Factor, List<NDimension_Interval>> output_missing_tiers = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();
            Dictionary<NDimension_Factor, List<NDimension_Interval>> output_missing_tiers_collected = new Dictionary<NDimension_Factor, List<NDimension_Interval>>();
            List<NDimension_MRBoolean> output_list = new List<NDimension_MRBoolean>();

            if (all_factor_interval_combos.Count > 0)
            {
                foreach(NDimension_MRBoolean result in all_factor_interval_combos)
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

            List<NDimension_MRBoolean> result_set = new List<NDimension_MRBoolean>();

            foreach(NDimension_Factor factor in output_missing_tiers_collected.Keys)
            {
                foreach(NDimension_Interval interv in output_missing_tiers_collected[factor])
                {
                    NDimension_MRBoolean result_set_holder = new NDimension_MRBoolean();
                    result_set_holder.factor_intersection_results = factor;
                    result_set_holder.interval_intersection_results = interv;
                    result_set.Add(result_set_holder);
                }
            }

            //Find lower dimensions for the remaining combos
            foreach(NDimension_MRBoolean remaining_combo in result_set)
            {
                List<string> field_names = new List<string>();
                field_names.AddRange(remaining_combo.factor_intersection_results.Keys.ToList());
                field_names.AddRange(remaining_combo.interval_intersection_results.Keys.ToList());

                IEnumerable<IEnumerable<string>> field_names_power_set = GetPowerSet(field_names);
                List<NDimension_MRBoolean> expanded_results_set_holder = new List<NDimension_MRBoolean>();

                for (int i = 1; i < field_names_power_set.Count(); i++)
                {
                    List<string> field_names_holder = new List<string>();
                    field_names_holder.AddRange(field_names_power_set.ElementAt(i));
                    NDimension_MRBoolean intersect_holder = new NDimension_MRBoolean();

                    foreach (string field_name in field_names_holder)
                    {
                        if (remaining_combo.factor_intersection_results.ContainsKey(field_name))
                        {
                            NDimension_Factor factor_holder = new NDimension_Factor();
                            factor_holder.Add(field_name
                                              , remaining_combo.factor_intersection_results[field_name]);
                            intersect_holder.factor_intersection_results = factor_holder;
                        }
                        else if (remaining_combo.interval_intersection_results.ContainsKey(field_name))
                        {
                            NDimension_Interval interval_holder = new NDimension_Interval();
                            interval_holder.Add(field_name
                                                , remaining_combo.interval_intersection_results[field_name]);
                            intersect_holder.interval_intersection_results = interval_holder;
                        }
                    }
                    expanded_results_set_holder.Add(intersect_holder);
                }
                uncovered_combinations_return_list.AddRange(expanded_results_set_holder);
                uncovered_combinations_return_list.Add(remaining_combo);
            }

            List<NDimension_MRBoolean> distinct_output =  uncovered_combinations_return_list
                                                              .Distinct()
                                                              .OrderBy(item => item.dimension_n()).ToList();

            return distinct_output;
        }

        public class Validation_Results
        {
            public List<NDimension_MRBoolean_Intersection_Result> Intersecting_Tiers { get; set; }
            public List<NDimension_MRBoolean> Incomplete_Combos { get; set; }
            public List<string> Unhandled_Expressions { get; set; }
        }

        static private Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          , Dictionary<string, RequiredField> Required_Field_List) {
            var results = new Validation_Results();
            
            List<string> error_holder = new List<string>(Long_Rule_Set.Where(item => !item.ValidationFlag.can_be_validated)
                                                                        .Select(item => item.ValidationFlag.error_type.GetValueOrDefault().ToString())
                                                                        .ToList());

            if(error_holder.Count > 0)
            {
                results.Incomplete_Combos = new List<NDimension_MRBoolean>();
                results.Intersecting_Tiers = new List<NDimension_MRBoolean_Intersection_Result>();
                results.Unhandled_Expressions = error_holder;
            } 
            else 
            {
                results.Intersecting_Tiers = FindAll_IntersectingTiers(Long_Rule_Set);
                results.Incomplete_Combos = FindAll_MissingCombinations(Long_Rule_Set
                                                                          , Required_Field_List);
                results.Unhandled_Expressions = new List<string>();
            }

            return results;
        }

        public class Validation_Results_Output
        {
            public bool All_Rules_Valid { get; set; }
            public List<string> Messages { get; set; }
        }

        static private List<MRBooleanExpression> Trim_Single_Quote(List<MRBooleanExpression> mr_expression)
        {
            foreach (MRBooleanExpression filter in mr_expression)
            {
                foreach (string factor_key in filter.CategoricalPairs.Keys.ToList())
                {
                    HashSet<string> hashholder = new HashSet<string>();

                    foreach (string hashvalue in filter.CategoricalPairs[factor_key].levels)
                    {
                        hashholder.Add(hashvalue.Trim('\''));

                    }
                    filter.CategoricalPairs[factor_key] = (filter.CategoricalPairs[factor_key].needs_validation, hashholder);
                }
            }
            return mr_expression;
        }

            
        static public Validation_Results_Output Validate_Policy_File(PolicyClass Entire_Policy
                                                                       , Dictionary<string, RequiredField> Required_Field_List
                                                                       , List<ExpressionFieldDescriptor> screening_expressions) 
        {   
            Dictionary<string, Validation_Results> results_list = new Dictionary<string, Validation_Results>();

            List<MRBooleanExpression> tester = new List<MRBooleanExpression>();
            List<MRBooleanExpression> tester_long = new List<MRBooleanExpression>();

            List<MRBooleanExpression> screening_expressions_extract = screening_expressions.Where(item => item.SpecificTier)
                                                                                           .SelectMany(item => new MRBooleanExpression(item.Expression)
                                                                                                                    .GetExpressionsSplitByOrs())
                                                                                           .ToList();
            Trim_Single_Quote(screening_expressions_extract);

            List<MRBooleanExpression> donor_filters = Entire_Policy.RuleList.Where(item => item.DonorFilter.ValidationFlag.can_be_validated)
                                                                            .SelectMany(item => item.DonorFilter
                                                                                                    .GetExpressionsSplitByOrs())
                                                                            .ToList();
            donor_filters.AddRange(Entire_Policy.RuleList.Where(item => !item.DonorFilter.ValidationFlag.can_be_validated)
                                                                            .Select(item => item.DonorFilter)
                                                                            .ToList());

            Trim_Single_Quote(donor_filters);

            results_list.Add("Donor Filters"
                             ,Validate_Ruleset(donor_filters
                                               , Required_Field_List));

            foreach (RuleClass rule_class in Entire_Policy.RuleList) {

                List<MRBooleanExpression> long_expression_list_OR = rule_class.TierList.Where(item => item.CandidateFilter.ValidationFlag.can_be_validated)
                                                                            .SelectMany(item => item.CandidateFilter
                                                                                                    .GetExpressionsSplitByOrs())
                                                                            .ToList();
                long_expression_list_OR.AddRange(rule_class.TierList.Where(item => !item.CandidateFilter.ValidationFlag.can_be_validated)
                                                                                .Select(item => item.CandidateFilter)
                                                                                .ToList());

                
                Trim_Single_Quote(long_expression_list_OR);
                long_expression_list_OR.AddRange(screening_expressions_extract);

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

                if(results_list[key].Incomplete_Combos.Count > 0 ||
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