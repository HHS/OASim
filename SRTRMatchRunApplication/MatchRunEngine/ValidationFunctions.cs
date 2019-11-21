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

        /// <summary>
        /// For each tier in a list, extracts the CategoricalPairs attribute
        /// </summary>
        /// <param name="input_tier_list">The list of tiers whose categorical fields are being extracted</param>
        /// <returns>A list the same length as input_tier_list holding only each tier's CategoricalPairs attribute</returns>
        static public List<Dictionary<string, HashSet<string>>> CategoricalPairsToList(List<MRBooleanExpression> input_tier_list)
        {

            List<Dictionary<string, HashSet<string>>> cat_pairs_return = new List<Dictionary<string, HashSet<string>>>();
            foreach (MRBooleanExpression expression in input_tier_list)
            {
                cat_pairs_return.Add(expression.CategoricalPairs);
            }
            return cat_pairs_return;
        }


        public class FactorComboIntervalTiers
        {
            public List<Dictionary<string, Interval>> intervals_at_or_below_tier { get; set; }

            public List<MRBooleanExpression> expressions_at_higher_tier { get; set; }
        }
        /// <summary>
        /// For each tier in a list, extracts the CategoricalPairs attribute
        /// </summary>
        /// <param name="input_tier_list">The list of tiers whose categorical fields are being extracted</param>
        /// <returns>A list the same length as input_tier_list holding only each tier's CategoricalPairs attribute</returns>
        static public FactorComboIntervalTiers CollectMultiDIntervalsForFactorCombo(MRBooleanExpression factor_combo
                                                                                    , List<MRBooleanExpression> tiers_with_intervals)
        {
            FactorComboIntervalTiers interval_collection_results = new FactorComboIntervalTiers();
            List<MRBooleanExpression> higher_dim_tiers = new List<MRBooleanExpression>();
            List<Dictionary<string, Interval>> interval_collection = new List<Dictionary<string, Interval>>();
            List<Dictionary<string, HashSet<string>>> factor_combo_list = new List<Dictionary<string, HashSet<string>>>();
            factor_combo_list.Add(factor_combo.CategoricalPairs);

            //tiers_with_intervals = tiers_with_intervals.OrderByDescending(item => item.CategoricalPairs.Count).ToList();

            foreach (MRBooleanExpression tier_with_interval in tiers_with_intervals)
            {
                //Dictionary<string, Hashset<string>> MultiDFactorIntersection()
                //List<MRBooleanExpression> list_holder = new List<MRBooleanExpression>();
                //list_holder.Add(tier_with_interval);
                List<MRBooleanExpression> removed_holder = MRExpressionList_ReduceFiltersByType(new List<MRBooleanExpression> { tier_with_interval });
                List<MRBooleanExpression> removed_holder_bool = BoolParamToCatParam(removed_holder);
                //list position is hardcoded ya dummy!!!
                // if (removed_holder[0].Equals(factor_combo))
                // {
                //     interval_collection.Add(tier_with_interval.NumericPairs);
                // }

                //make lists because the category comparison functions use lists of CategoricalPairs... because yr still a huge dummy and can't 
                //get yr data structures in order!!
                //not to mention not being able to get this whole problem solved... ya dummy!
                List<Dictionary<string, HashSet<string>>> removed_holder_list = new List<Dictionary<string, HashSet<string>>>();
                removed_holder_list.Add(removed_holder_bool[0].CategoricalPairs);

                List<Dictionary<string, HashSet<string>>> testing_upkeep = Compare_Two_Sub_Tiers_up_keep(factor_combo_list
                                                                                                        , removed_holder_list);

                List<Dictionary<string, HashSet<string>>> testing_downkeep = Compare_Two_Sub_Tiers_down_keep(factor_combo_list
                                                                                                        , removed_holder_list);
                if (testing_downkeep.Count > 0)
                {
                    interval_collection.Add(tier_with_interval.NumericPairs);
                }
                if (testing_upkeep.Count > 0)
                {
                    higher_dim_tiers.AddRange(removed_holder);
                }
            }

            interval_collection_results.intervals_at_or_below_tier = interval_collection;
            interval_collection_results.expressions_at_higher_tier = higher_dim_tiers;
            return interval_collection_results;
        }


        //Multi-Dimension Interval specific
        //
        //
        //
        public class multid_interval : IEquatable<multid_interval>
        {
            public Dictionary<string, Interval> intervals { get; set; }

            public multid_interval()
            {
                intervals = new Dictionary<string, Interval>();
            }

            public multid_interval(Dictionary<string, Interval> existing_interval)
            {
                intervals = new Dictionary<string, Interval>(existing_interval);
            }

            public override int GetHashCode()
            {
                int hash = 17;

                List<string> keys = intervals.Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + intervals[key].GetHashCode();
                }
                return hash;
            }

            public bool multi_d_intervals_equal(Dictionary<string, Interval> interval_1
                                                    , Dictionary<string, Interval> interval_2)
            {
                bool intervals_equal = true;

                if (interval_1.Count != interval_2.Count)
                {
                    intervals_equal = false;
                    return intervals_equal;
                }
                if (!interval_1.Keys.All(key => interval_2.ContainsKey(key)) ||
                    !interval_2.Keys.All(key => interval_1.ContainsKey(key)))
                {
                    intervals_equal = false;
                    return intervals_equal;
                }
                foreach (string key in interval_1.Keys)
                {
                    if (!interval_1[key].IsEqual(interval_2[key]))
                    {
                        intervals_equal = false;
                        return intervals_equal;
                    }
                }
                return intervals_equal;
            }

            public bool Equals(multid_interval interval)
            {
                return multi_d_intervals_equal(this.intervals, interval.intervals);
            }

            public override bool Equals(object obj)
            {
                if (obj.GetType() != GetType())
                {
                    return false;
                }

                return Equals(obj as multid_interval);
            }
        }

        public class multid_factor
        {
            public Dictionary<string, HashSet<string>> factor_combo { get; set; }
        }

        static public Dictionary<string, HashSet<string>> MultiDFactorIntersection(Dictionary<string, HashSet<string>> reference_multid_factor
                                                                            , Dictionary<string, HashSet<string>> compare_multid_factor
                                                                            )
        {
            Dictionary<string, HashSet<string>> intersect_result = new Dictionary<string, HashSet<string>>();
            Dictionary<string, HashSet<string>> higher_dim_factor = new Dictionary<string, HashSet<string>>();
            Dictionary<string, HashSet<string>> lower_dim_factor = new Dictionary<string, HashSet<string>>();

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
                                         higher_dim_factor[item].SetEquals(lower_dim_factor[item])))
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
            //  else
            //  {
            //      
            //  }
            return intersect_result;
        }

        public class MRBoolean_Intersection
        {
            public Dictionary<string, HashSet<string>> factor_intersection_results { get; set; }
            public Dictionary<string, Interval> interval_intersection_results { get; set; }
        }

        static public MRBoolean_Intersection MRBooleanIntersection(MRBooleanExpression reference_mrbool
                                                                , MRBooleanExpression compare_mrbool
                                                                )
        {
            MRBoolean_Intersection intersection_results = new MRBoolean_Intersection();
            Dictionary<string, HashSet<string>> factor_intersection = new Dictionary<string, HashSet<string>>();
            Dictionary<string, Interval> interval_intersection = new Dictionary<string, Interval>();

            factor_intersection = MultiDFactorIntersection(reference_mrbool.CategoricalPairs
                                                           , compare_mrbool.CategoricalPairs);

            interval_intersection = MultiDIntervalIntersection(reference_mrbool.NumericPairs
                                                               , compare_mrbool.NumericPairs);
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


                for (int i = result_set.Count() - 1; i > -1 ; i--)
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



        static public Dictionary<string, Interval> MultiDIntervalIntersection(Dictionary<string, Interval> reference_multid_interval
                                                                            , Dictionary<string, Interval> compare_multid_interval
                                                                            )
        {

            Dictionary<string, Interval> intersect_result = new Dictionary<string, Interval>();
            Dictionary<string, Interval> higher_dim_interval = new Dictionary<string, Interval>();
            Dictionary<string, Interval> lower_dim_interval = new Dictionary<string, Interval>();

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


        static public Dictionary<Dictionary<string, HashSet<string>>, List<Dictionary<string, Interval>>> CollectIntervalsIntersectingFactors(Dictionary<string, HashSet<string>> factor_combo
                                                                                                            ,List<MRBooleanExpression> tiers_with_intervals)
        {
            Dictionary<Dictionary<string, HashSet<string>>, List<Dictionary<string, Interval>>> collected_intervals = new Dictionary<Dictionary<string, HashSet<string>>, List<Dictionary<string, Interval>>>();

            foreach(MRBooleanExpression tier in tiers_with_intervals)
            {
                Dictionary<string, HashSet<string>> factor_intersection = new Dictionary<string, HashSet<string>>();

                if (factor_combo.Count > 0 && tier.CategoricalPairs.Count > 0)
                {
                    factor_intersection = MultiDFactorIntersection(factor_combo
                                                                   , tier.CategoricalPairs);

                    if (factor_intersection.Count == 0 || factor_intersection.Any(combo => combo.Value == null))
                    {
                        continue;
                    }
                }
                if (collected_intervals.ContainsKey(tier.CategoricalPairs))
                {
                    collected_intervals[tier.CategoricalPairs].Add(tier.NumericPairs);
                }
                else
                {
                    collected_intervals.Add(tier.CategoricalPairs, new List<Dictionary<string, Interval>> { tier.NumericPairs} );
                }
            }
            return collected_intervals;
        }


        

        static public Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> CollectFactorsIntersectingIntervals(Dictionary<string, Interval> interval_combo
                                                                                                                                                , List<MRBooleanExpression> tiers_with_factors)
        {
            Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> collected_factors = new Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>>();

            foreach (MRBooleanExpression tier in tiers_with_factors)
            {
                Dictionary<string, Interval> interval_intersection = new Dictionary<string, Interval>();
                interval_intersection = MultiDIntervalIntersection(interval_combo
                                                                    , tier.NumericPairs);

                multid_interval interval_intersection_2 = new multid_interval(interval_intersection);

                List<multid_interval> existing_keys = new List<multid_interval>(collected_factors.Keys.ToList());
                
                if (interval_intersection.Count == 0 || interval_intersection.Any(combo => combo.Value == null))
                {
                    continue;
                }
                if (collected_factors.Keys.Any(interval => interval.Equals(interval_intersection_2)))
                {
                    collected_factors[interval_intersection_2].Add(tier.CategoricalPairs);
                }
                else
                {
                    collected_factors.Add(interval_intersection_2, new List<Dictionary<string, HashSet<string>>> { tier.CategoricalPairs });
                }
            }
            return collected_factors;
        }


        public class IntersectionResult
        {
            public Dictionary<string, Interval> Interval_1 { get; set; }
            public Dictionary<string, Interval> Interval_2 { get; set; }
            public Dictionary<string, Interval> Intersection_Result { get; set; }
        }

        static public List<IntersectionResult> MultiDimensionFindAllIntersections(List<Dictionary<string, Interval>> MultiD_Interval_List)
        {
            List<IntersectionResult> Result = new List<IntersectionResult>();

            for (int i = 0; i < MultiD_Interval_List.Count() - 1; i++)
            {
                for (int j = i + 1; j < MultiD_Interval_List.Count(); j++)
                {
                    Dictionary<string, Interval> intersect_result = MultiDIntervalIntersection(MultiD_Interval_List[i]
                                                                                               , MultiD_Interval_List[j]);

                    if (intersect_result.Count > 0)
                    {
                        IntersectionResult loop_record = new IntersectionResult();
                        loop_record.Interval_1 = MultiD_Interval_List[i];
                        loop_record.Interval_2 = MultiD_Interval_List[j];
                        loop_record.Intersection_Result = intersect_result;
                        Result.Add(loop_record);
                    }
                }
            }
            return Result;
        }

        static public List<Dictionary<string, Interval>> MultiDimensionDisjointUnion(Dictionary<string, Interval> reference_multid_interval
                                                                                     , Dictionary<string, Interval> compare_multid_interval
                                                                                     )
        {

            List<Dictionary<string, Interval>> union_result = new List<Dictionary<string, Interval>>();

            Dictionary<string, Interval> higher_dim_interval = new Dictionary<string, Interval>();
            Dictionary<string, Interval> lower_dim_interval = new Dictionary<string, Interval>();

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
            if(higher_dim_interval.Count == lower_dim_interval.Count)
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
                    if(union_holder.Count > 1)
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

            List<Dictionary<string, Interval>> result_holder_list = new List<Dictionary<string, Interval>>();

            if (disjoint_union_result != null)
            {
                int union_result_n = result_holder[disjoint_union_result].Count;
                for(int i = 0; i < union_result_n; i++)
                {
                    result_holder_list.Add(new Dictionary<string, Interval>());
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
                result_holder_list.Add(new Dictionary<string, Interval>());
                foreach (string numeric_var in lower_dim_interval.Keys)
                {
                    result_holder_list[0].Add(numeric_var, result_holder[numeric_var][0]);
                }
            }


            union_result = result_holder_list;
            return union_result;
        }

        static public List<Dictionary<string, Interval>> findFirstUnion(List<Dictionary<string, Interval>> interval_list)
        {
            List<Dictionary<string, Interval>> all_union_results = new List<Dictionary<string, Interval>>(interval_list);

            for (int i = 0; i < interval_list.Count() - 1; i++)
            {
                for (int j = i + 1; j < interval_list.Count(); j++)
                {
                    List<Dictionary<string, Interval>> union_result = MultiDimensionDisjointUnion(interval_list[i]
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

        static public List<Dictionary<string, Interval>> findAllUnions(List<Dictionary<string, Interval>> interval_list)
        {

            List<Dictionary<string, Interval>> firstUnion = new List<Dictionary<string, Interval>>(findFirstUnion(interval_list));
            if (firstUnion.Count == interval_list.Count)
            {
                return firstUnion;
            }
            if (firstUnion.Count == interval_list.Count - 1)
            {
                return findAllUnions(firstUnion);
            }
            List<Dictionary<string, Interval>> return_holder = new List<Dictionary<string, Interval>>();
            return return_holder;
        }


        static public Dictionary<string, HashSet<Interval>> ConstructSmallestRightClosed1DIntervals(List<Dictionary<string, Interval>> multid_interval_list)
        {
            Dictionary<string, List<object>> all_cutpoints = new Dictionary<string, List<object>>();
            Dictionary<string, List<object>> all_cutpoints_distinct = new Dictionary<string, List<object>>();
            Dictionary<string, HashSet<Interval>> smallest_intervals = new Dictionary<string, HashSet<Interval>>();

            foreach (Dictionary<string, Interval> multid_interval in multid_interval_list)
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
            int_result.intervals = MultiDIntervalIntersection(ref_test
                                                             ,com_test);
            return int_result;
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

        static public List<Dictionary<string, HashSet<string>>> Compare_Two_Sub_Tiers_down_keep(List<Dictionary<string, HashSet<string>>> matched
                                                                                          , List<Dictionary<string, HashSet<string>>> remaining)
        {

            List<Dictionary<string, HashSet<string>>> result_set = new List<Dictionary<string, HashSet<string>>>();

            foreach (Dictionary<string, HashSet<string>> initial_tier in matched)
            {

                result_set.AddRange(remaining.Where(item => item.Count <= initial_tier.Count &&
                                            item.Keys.All(init => initial_tier.ContainsKey(init) &&
                                                                  initial_tier[init].SetEquals(item[init]))));

            }
            return result_set.Distinct().ToList();
        }

        static public List<Dictionary<string, HashSet<string>>> Compare_Two_Sub_Tiers_up_keep(List<Dictionary<string, HashSet<string>>> matched
                                                                                          , List<Dictionary<string, HashSet<string>>> remaining)
        {

            List<Dictionary<string, HashSet<string>>> result_set = new List<Dictionary<string, HashSet<string>>>();

            foreach (Dictionary<string, HashSet<string>> initial_tier in matched)
            {

                result_set.AddRange(remaining.Where(item => item.Count > initial_tier.Count &&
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

        
        //Apply the above functions:
        // Checking the numeric values
        public class numeric_results
        {
            public List<IntersectionResult> intersecting_intervals { get; set; }
            public List<Dictionary<string, Interval>> uncovered_intervals { get; set; }
            public List<MRBooleanExpression> higher_dim_factor_combos_with_issues { get; set; }
        }

        static public Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> Validate_Numeric(List<MRBooleanExpression> Rule_For_Validation)
        {
            Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> result_set = new Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>>();

            //Objects from the rule: "real" in that the intervals and/or factor combos come right from the ruleset, 
            // they are not constructed (like the intervals defined below)
            List<MRBooleanExpression> tiers_with_intervals = new List<MRBooleanExpression>();
            tiers_with_intervals = Rule_For_Validation.Where(item => item.NumericPairs.Count > 0).ToList();
            //Just the factor combos that have intervals
            List<MRBooleanExpression> tiers_with_intervals_removed = MRExpressionList_ReduceFiltersByType(tiers_with_intervals);

            tiers_with_intervals_removed = BoolParamToCatParam(tiers_with_intervals_removed);
            tiers_with_intervals_removed = tiers_with_intervals_removed.OrderByDescending(item => item.CategoricalPairs.Count).ToList();

            List<Dictionary<string, HashSet<string>>> covered_tiers = new List<Dictionary<string, HashSet<string>>>();

            // For each factor combo, e.g., ABO_Compat == 'I' & cand_group == 'LAS'
            // determine that the intervals present are complete and disjoint
            foreach (MRBooleanExpression factor_combo in tiers_with_intervals_removed)
            {
                // Blank objects
                FactorComboIntervalTiers interval_collection_holder = new FactorComboIntervalTiers();
                List<Dictionary<string, Interval>> intervals_per_factor_combo = new List<Dictionary<string, Interval>>();
                List<IntersectionResult> intersections_between_tiers = new List<IntersectionResult>();
                List<IntersectionResult> intersections_between_constructed_intervals = new List<IntersectionResult>();

                List<Dictionary<string, Interval>> uncovered_multid_intervals_smallest = new List<Dictionary<string, Interval>>();
                List<Dictionary<string, Interval>> uncovered_multid_intervals = new List<Dictionary<string, Interval>>();
                interval_collection_holder = CollectMultiDIntervalsForFactorCombo(factor_combo, tiers_with_intervals);

                Dictionary<Dictionary<string, HashSet<string>>, List<Dictionary<string, Interval>>> intersecting_factors = new Dictionary<Dictionary<string, HashSet<string>>, List<Dictionary<string, Interval>>>();
                intersecting_factors = CollectIntervalsIntersectingFactors(factor_combo.CategoricalPairs, tiers_with_intervals);

                Dictionary<string, HashSet<Interval>> smallest_1d_intervals = new Dictionary<string, HashSet<Interval>>();
                List<Dictionary<string, HashSet<Interval>>> all_multid_interval_combos = new List<Dictionary<string, HashSet<Interval>>>();
                List<Dictionary<string, Interval>> all_multid_interval_combos_list = new List<Dictionary<string, Interval>>();

                if (intersecting_factors.Keys.All(item =>  item.Count <= factor_combo.CategoricalPairs.Count))
                {
                    foreach(Dictionary<string, HashSet<string>> combo in intersecting_factors.Keys)
                    {
                        intervals_per_factor_combo.AddRange(intersecting_factors[combo]);
                    }
                    
                    smallest_1d_intervals = ConstructSmallestRightClosed1DIntervals(intervals_per_factor_combo);

                    all_multid_interval_combos = GetCartesianProduct(smallest_1d_intervals);

                    //this is not doing any meaningful operation. Just a transformation from Dictionary<string,HashSet<Interval>> -> Dictionary<string, Interval>
                    //by construction the HashSet<Interval> only has a single element, so its type can be simplified
                    List<Dictionary<string, Interval>> outer_list_holder = new List<Dictionary<string, Interval>>();
                    foreach (Dictionary<string, HashSet<Interval>> multi_interval in all_multid_interval_combos)
                    {
                        Dictionary<string, Interval> list_holder = new Dictionary<string, Interval>();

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
                    foreach (Dictionary<string, Interval> constructed_multid_interval in all_multid_interval_combos_list)
                    {
                        List<Dictionary<string, Interval>> decomposed_multid_interval = DecomposeRightCloseMultiDInterval(constructed_multid_interval);

                        List<Dictionary<string, Interval>> all_tiers_plus_constructed = new List<Dictionary<string, Interval>>();
                        all_tiers_plus_constructed.AddRange(intervals_per_factor_combo);
                        all_tiers_plus_constructed.AddRange(decomposed_multid_interval);

                        List<IntersectionResult> intersection_holder = MultiDimensionFindAllIntersections(all_tiers_plus_constructed);
                        //again, no operations happening, just manipulating the type
                        List<Dictionary<string, Interval>> intersection_intervals = intersection_holder.Select(item => item.Intersection_Result).ToList();
                        intersection_intervals.RemoveAll(item => item.Keys.All(key => item[key] == null));

                        List<Dictionary<string, Interval>> remaining_decomposed_intervals = new List<Dictionary<string, Interval>>();

                        //for each smallest element of the decomposed consturcted interval, check that it is covered in the tiers
                        // this happens per dimension
                        foreach (Dictionary<string, Interval> decomposed_component in decomposed_multid_interval)
                        {
                            bool interval_covered = false;

                            foreach (Dictionary<string, Interval> covered_interval in intersection_intervals)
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
                        covered_tiers.Add(factor_combo.CategoricalPairs);
                    }
                }
                else
                {
                    List<Dictionary<string, HashSet<string>>> higher_dim_factors = new List<Dictionary<string, HashSet<string>>>();

                    foreach(Dictionary<string, HashSet<string>> factor_tier in intersecting_factors.Keys)
                    {
                        if(factor_tier.Count > factor_combo.CategoricalPairs.Count)
                        {
                            higher_dim_factors.Add(factor_tier);
                        }
                    }

                    List<Dictionary<string, HashSet<string>>> covered_higher_dim = new List<Dictionary<string, HashSet<string>>>();

                    int covered_higher_dim_n = 0;

                    foreach(Dictionary<string, HashSet<string>> fact_comb in higher_dim_factors)
                    {
                        foreach(Dictionary<string, HashSet<string>> covered_comb in covered_tiers)
                        {
                            Dictionary<string, HashSet<string>> holder = MultiDFactorIntersection(fact_comb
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
                        covered_tiers.Add(factor_combo.CategoricalPairs);
                    }
                    else
                    {
                        result_set.Add(factor_combo, null);
                    }
                }









               //if (interval_collection_holder.expressions_at_higher_tier.Count == 0)
               //{
               //
               //    intervals_per_factor_combo = interval_collection_holder.intervals_at_or_below_tier;
               //
               //    intersections_between_tiers.AddRange(MultiDimensionFindAllIntersections(intervals_per_factor_combo));
               //
               //    //Dictionary<string, HashSet<Interval>> smallest_1d_intervals = new Dictionary<string, HashSet<Interval>>();
               //    smallest_1d_intervals = ConstructSmallestRightClosed1DIntervals(intervals_per_factor_combo);
               //
               //    //List<Dictionary<string, HashSet<Interval>>> all_multid_interval_combos = new List<Dictionary<string, HashSet<Interval>>>();
               //    all_multid_interval_combos = GetCartesianProduct(smallest_1d_intervals);
               //
               //   // List<Dictionary<string, Interval>> all_multid_interval_combos_list = new List<Dictionary<string, Interval>>();
               //
               //    //this is not doing any meaningful operation. Just a transformation from Dictionary<string,HashSet<Interval>> -> Dictionary<string, Interval>
               //    //by construction the HashSet<Interval> only has a single element, so its type can be simplified
               //    List<Dictionary<string, Interval>> outer_list_holder = new List<Dictionary<string, Interval>>();
               //    foreach (Dictionary<string, HashSet<Interval>> multi_interval in all_multid_interval_combos)
               //    {
               //        Dictionary<string, Interval> list_holder = new Dictionary<string, Interval>();
               //
               //        foreach (string num_var in multi_interval.Keys)
               //        {
               //            list_holder.Add(num_var, multi_interval[num_var].ToList()[0]);
               //
               //        }
               //        outer_list_holder.Add(list_holder);
               //    }
               //    all_multid_interval_combos_list.AddRange(outer_list_holder);
               //
               //    //This intersection check should be returned if there are intersections between the tiers
               //    //isn't used at the moment
               //    intersections_between_constructed_intervals.AddRange(MultiDimensionFindAllIntersections(all_multid_interval_combos_list));
               //
               //    //Now, for a given factor combo we have:
               //    // - tiers from the ruleset
               //    // - the dimension space implied by the tiers described in the smallest intervals: this is complete, i.e. all dimensions are covered for (-inf, inf)
               //    foreach (Dictionary<string, Interval> constructed_multid_interval in all_multid_interval_combos_list)
               //    {
               //        List<Dictionary<string, Interval>> decomposed_multid_interval = DecomposeRightCloseMultiDInterval(constructed_multid_interval);
               //
               //        List<Dictionary<string, Interval>> all_tiers_plus_constructed = new List<Dictionary<string, Interval>>();
               //        all_tiers_plus_constructed.AddRange(intervals_per_factor_combo);
               //        all_tiers_plus_constructed.AddRange(decomposed_multid_interval);
               //
               //        List<IntersectionResult> intersection_holder = MultiDimensionFindAllIntersections(all_tiers_plus_constructed);
               //        //again, no operations happening, just manipulating the type
               //        List<Dictionary<string, Interval>> intersection_intervals = intersection_holder.Select(item => item.Intersection_Result).ToList();
               //
               //        List<Dictionary<string, Interval>> remaining_decomposed_intervals = new List<Dictionary<string, Interval>>();
               //
               //        //for each smallest element of the decomposed consturcted interval, check that it is covered in the tiers
               //        // this happens per dimension
               //        foreach (Dictionary<string, Interval> decomposed_component in decomposed_multid_interval)
               //        {
               //            bool interval_covered = false;
               //
               //            foreach (Dictionary<string, Interval> covered_interval in intersection_intervals)
               //            {
               //                bool dimension_covered = false;
               //                int dimension_n_covered = 0;
               //                foreach (string num_var in decomposed_component.Keys)
               //                {
               //                    dimension_covered = decomposed_component[num_var].IsEqual(covered_interval[num_var]);
               //                    if (dimension_covered)
               //                    {
               //                        dimension_n_covered++;
               //                    }
               //                }
               //
               //                if (dimension_n_covered.Equals(decomposed_component.Count))
               //                {
               //                    interval_covered = true;
               //                    break;
               //                }
               //            }
               //            if (!interval_covered)
               //            {
               //                remaining_decomposed_intervals.Add(decomposed_component);
               //            }
               //        }
               //
               //        if (remaining_decomposed_intervals.Count > 0)
               //        {
               //            uncovered_multid_intervals_smallest.AddRange(remaining_decomposed_intervals);
               //        }
               //    }
               //
               //    if (uncovered_multid_intervals_smallest.Count > 0)
               //    {
               //        uncovered_multid_intervals.AddRange(findAllUnions(uncovered_multid_intervals_smallest));
               //    }
               //
               //    numeric_results result_holder = new numeric_results();
               //    result_holder.intersecting_intervals = intersections_between_tiers;
               //    result_holder.uncovered_intervals = uncovered_multid_intervals;
               //    if (uncovered_multid_intervals.Count > 0 || intersections_between_tiers.Count > 0)
               //    {
               //        result_set.Add(factor_combo, result_holder);
               //    }
               //    else
               //    {
               //        covered_tiers.Add(factor_combo);
               //    }
               //}
               //else if (interval_collection_holder.expressions_at_higher_tier.All(item => covered_tiers.Contains(item)))
               //{
               //    covered_tiers.Add(factor_combo);
               //}
               //else
               //{
               //    numeric_results result_holder = new numeric_results();
               //    result_holder.higher_dim_factor_combos_with_issues.AddRange(interval_collection_holder.expressions_at_higher_tier);
               //}
            }
            return result_set;
        }

        
        static public Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> Validate_Categorical(List<MRBooleanExpression> rule_for_validation
                                                                                                         , Dictionary<string, HashSet<string>> RequiredFieldsList)
        {
            Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> results = new Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>>();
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
                    Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> testing = CollectFactorsIntersectingIntervals(numeric_tier.NumericPairs
                                                                                                                                                      , rule_for_validation);

                    List<Dictionary<string, HashSet<string>>> category_only_list = new List<Dictionary<string, HashSet<string>>>();

                    List<string> cat_column_names = new List<string>();

                    foreach(multid_interval key in testing.Keys.ToList())
                    {
                        category_only_list.AddRange(testing[key]);

                        foreach (Dictionary<string, HashSet<string>> factor_combo in testing[key])
                        {
                            cat_column_names.AddRange(factor_combo.Keys.ToList());
                        }
                    }

                    cat_column_names = cat_column_names.Distinct().ToList();
                    category_only_list = category_only_list.Distinct().ToList();

                    List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_field_levels_present.Where(item => cat_column_names.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value));

                    //category_only_tiers = BoolParamToCatParam(category_only_tiers);

                    //List<Dictionary<string, HashSet<string>>> category_only_list = CategoricalPairsToList(category_only_tiers);

                  //  List<Dictionary<string, HashSet<string>>> multi_allocated = Compare_Sub_Tiers(category_only_list);
                    List<Dictionary<string, HashSet<string>>> un_allocated = Compare_Two_Sub_Tiers_up(category_only_list, all_level_combos);
                    List<Dictionary<string, HashSet<string>>> removed_combos = Compare_Two_Sub_Tiers_keep(category_only_list, all_level_combos);
                    un_allocated = Compare_Two_Sub_Tiers_down(removed_combos, un_allocated);
                    
                    //      results.Add("Multi Allocated", multi_allocated);
                    if (un_allocated.Count > 0)
                    {
                        multid_interval interval_holder = new multid_interval(numeric_tier.NumericPairs);
                        results.Add(interval_holder, un_allocated);
                    }
                }
            }

            return results;
            
        }

        public class Validation_Results
        {
            public List<MRBoolean_Intersection_Result> Intersecting_Tiers { get; set; }
            public Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> Incomplete_Intervals { get; set; }
            public Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> Incomplete_Factors { get; set; }
        }

        static public Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          , Dictionary<string, HashSet<string>> Required_Field_List) {
            var results = new Validation_Results();

            List<MRBoolean_Intersection_Result> intersecting_tiers = find_all_intersecting_tiers(BoolParamToCatParam(Long_Rule_Set));

            if(intersecting_tiers.Count > 0)
            {

                foreach(MRBoolean_Intersection_Result intersect_result in intersecting_tiers)
                {
                    
                }
            }

            results.Intersecting_Tiers = find_all_intersecting_tiers(BoolParamToCatParam(Long_Rule_Set));
            results.Incomplete_Intervals = Validate_Numeric(BoolParamToCatParam(Long_Rule_Set));
            results.Incomplete_Factors = Validate_Categorical(BoolParamToCatParam(Long_Rule_Set)
                                                               , Required_Field_List);
            return results;
        }


        static public string Factor_Combo_To_string(Dictionary<string, HashSet<string>> factor_combo)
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

            out_string += Factor_Combo_To_string(MRBool_expression.CategoricalPairs);
            if (!out_string.Equals(""))
            {
                out_string += " && ";
            }
            int string_length = out_string.Length;

            out_string += Bool_Combo_To_string(MRBool_expression.BooleanPairs);
            if (!string_length.Equals(out_string.Length))
            {
                out_string += " && ";
            }
            out_string += Interval_Combo_To_string(MRBool_expression.NumericPairs);

            return out_string;
        }

        static public string Incomplete_Factors_To_String(Dictionary<multid_interval, List<Dictionary<string, HashSet<string>>>> Incomplete_Factors)
        {
            string out_string = "There are incomplete factor combinations:\n";

            foreach(multid_interval interval_key in Incomplete_Factors.Keys)
            {
                out_string += "    For the interval: " + Interval_Combo_To_string(interval_key.intervals) + "\n";
                foreach(Dictionary<string, HashSet<string>> factor_combos in Incomplete_Factors[interval_key])
                {
                    out_string += "        " + Factor_Combo_To_string(factor_combos) + "\n";
                }
            }
            return out_string;
        }

        static public string Incomplete_Intervals_To_String(Dictionary<MRBooleanExpression, List<Dictionary<string, Interval>>> Incomplete_Intervals)
        {
            string out_string = "There are incomplete intervals:\n";

            foreach (MRBooleanExpression factor_key in Incomplete_Intervals.Keys)
            {
                out_string += "    For the factor combination: " + Factor_Combo_To_string(factor_key.CategoricalPairs) + "\n";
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

                string tester = MRBoolExp_To_String(long_expression_list_OR[3]);

                results_list.Add(rule_class.Name
                                 , Validate_Ruleset(long_expression_list_OR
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