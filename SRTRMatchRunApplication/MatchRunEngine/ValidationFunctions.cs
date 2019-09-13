using System;
using System.Collections.Generic;
using System.Text;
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
                                                                                        , List<(string, HashSet<string>)> AllFieldsList)
        {

            Dictionary<string, HashSet<string>> CategoricalValues = new Dictionary<string, HashSet<string>>();

            List<string> cat_names = input_list.SelectMany(item => item.CategoricalPairs.Keys).
                                                Distinct().ToList();

            CategoricalValues = AllFieldsList.Where(item => cat_names.Any(names => names.Equals(item.Item1))).
                                               ToDictionary(item => item.Item1, item => item.Item2);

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

        static public Dictionary<string, Interval> MutiDimensionIntersection(Dictionary<string, Interval> reference_tier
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
                                            , new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity
                                                         , double.PositiveInfinity, Interval.EndTypeEnum.open));
                    }
                }
                //If the intersection in any dimension is empty the multi-dim intersection is empty
                if (intersect_result.Values.Any(item => item.IsEmpty())) {
                    intersect_result = new Dictionary<string, Interval>();
                }
            }
            return intersect_result;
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
                ,{ "D", new Interval(Interval.EndTypeEnum.closed, 505, 517, Interval.EndTypeEnum.open)}
                ,{ "E", new Interval(Interval.EndTypeEnum.closed, 50, 60, Interval.EndTypeEnum.open)}
                };

            multid_interval int_result = new multid_interval();
            int_result.intervals = MutiDimensionIntersection(ref_test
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

        static public List<Dictionary<string, HashSet<string>>> GetCartesianProduct(Dictionary<string, HashSet<string>> input_dictionary) {

            List<IEnumerable<string>> combo_Tester = input_dictionary.Select(item => item.Value).CartesianProduct().ToList();
            List<Dictionary<string, HashSet<string>>> output_list = new List<Dictionary<string, HashSet<string>>>();

            foreach (IEnumerable<string> combo in combo_Tester) {
                int i = 0;
                Dictionary<string, HashSet<string>> output_dictionary = new Dictionary<string, HashSet<string>>();

                foreach (string key in input_dictionary.Keys) {
                    HashSet<string> output_hashset = new HashSet<string>();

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

        static public Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> Validate_Numeric(List<MRBooleanExpression> Rule_validate)
        {

            List<string> numeric_column_names = MRExpressionList_GetNumericColumnNames(Rule_validate);

            Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> numeric_valid = new Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>>();

            foreach (string field_name in numeric_column_names)
            {

                numeric_valid.Add(field_name
                                  , Validate_Intervals(Rule_validate
                                                      , field_name));
            }
            return numeric_valid;
        }

        //
        static public Dictionary<string, List<Dictionary<string, HashSet<string>>>> Validate_Categorical(List<MRBooleanExpression> rule_for_validation
                                                                                                         ,List<(string, HashSet<string>)> RequiredFieldsList)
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

            public Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> Numeric_Results { get; set; }
            public Dictionary<string, List<Dictionary<string, HashSet<string>>>> Categorical_Results { get; set; }

        }

        static public Validation_Results Validate_Ruleset(List<MRBooleanExpression> Long_Rule_Set
                                                          ,List<(string, HashSet<string>)> Required_Field_List) {

            

            var results = new Validation_Results();

            results.Numeric_Results = Validate_Numeric(Long_Rule_Set);
            results.Categorical_Results = Validate_Categorical(Long_Rule_Set
                                                               , Required_Field_List);

            return results;
        }

        static public Dictionary<string, Validation_Results> Validate_Policy_File(PolicyClass Entire_Policy
                                                                                  , List<(string, HashSet<string>)> Required_Field_List) {

            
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