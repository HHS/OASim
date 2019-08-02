using System;
using System.Collections.Generic;
using System.Linq;
using MatchRunEngine;

namespace MatchRunEngine
{
    public static class ValidationFunctions
    {
        public static List<MRBooleanExpression> MRExpressionList_SelectFiltersByName(List<MRBooleanExpression> input_list
                                                                                     ,string field_name)
        {
            List<MRBooleanExpression> filtered_expression_list = input_list.Where(expression => expression.FieldNames.Contains(field_name)).
                                                                            Select(expression => new MRBooleanExpression(expression)).ToList();
            return filtered_expression_list;
        }

        static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByName(List<MRBooleanExpression> input_list
                                                                                     ,string field_name)
        { 
            List<MRBooleanExpression> reduced_expression_list = input_list.Select(expression => new MRBooleanExpression(expression)).ToList();

            reduced_expression_list.ForEach(expression =>
            {
                expression.NumericPairs.Remove(field_name);
                expression.CategoricalPairs.Remove(field_name);
                expression.BoolFieldNames.Remove(field_name);
                expression.FieldNames.Remove(field_name);
            });
            reduced_expression_list = reduced_expression_list.Distinct().ToList();

            return reduced_expression_list;
        }

        static public Dictionary<MRBooleanExpression, List<Interval>> CollectIntervalPerExpression(List<MRBooleanExpression> reduced_list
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

                CD_bool_dictionary.Add("Complete", Interval.IsComplete(Interval.Union(collected_intervals[expression])));
                CD_bool_dictionary.Add("Disjoint", Interval.AllAreDisjoint(collected_intervals[expression]));

                CD_Dictionary.Add(expression
                                  ,CD_bool_dictionary);
            }
            return CD_Dictionary;
        }


        static public Dictionary<MRBooleanExpression, Dictionary<string, bool>> Validate_Intervals(List<MRBooleanExpression> Allocation_List
                                                                                                   ,string interval_name)
        {
            List<MRBooleanExpression> selected_tester = MRExpressionList_SelectFiltersByName(Allocation_List
                                                                            , interval_name);

            List<MRBooleanExpression> reduced_tester = MRExpressionList_ReduceFiltersByName(selected_tester
                                                                                            , interval_name);

            Dictionary<MRBooleanExpression, List<Interval>> reduced_intervals_tester = CollectIntervalPerExpression(reduced_tester
                                                                                                                  , selected_tester
                                                                                                                , interval_name);

            Dictionary<MRBooleanExpression, Dictionary<string, bool>> intervals_CAD = IsCompleteAndDisjoint(reduced_intervals_tester);

            
            foreach (MRBooleanExpression expression in intervals_CAD.Keys.ToList()) {
         
                if (intervals_CAD[expression].All(item => item.Value == true)){
                    intervals_CAD.Remove(expression);
                }
            }

            return intervals_CAD;
        }


        static public Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> Validate_Numeric(List<MRBooleanExpression> Rule_validate)
        {

            List<MRBooleanExpression> categorical_columns_removed = MRExpressionList_ReduceFiltersByType(Rule_validate
                                                                                                         ,"Categorical");

            List<string> numeric_column_names = GetNumericColumnNames(categorical_columns_removed);
            
            Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> numeric_valid = new Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>>();

            foreach (string field_name in numeric_column_names)
            {

                numeric_valid.Add(field_name
                                  , Validate_Intervals(Rule_validate
                                                      , field_name));
            }
            return numeric_valid;
        }

    static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByType(List<MRBooleanExpression> input_list
                                                                                     , string field_type = "Numeric")
        {
            //List<MRBooleanExpression> reduced_expression_list = new List<MRBooleanExpression>();
            List<MRBooleanExpression> reduced_expression_list = input_list.Select(expression => new MRBooleanExpression(expression)).ToList();

            foreach (MRBooleanExpression expression in reduced_expression_list) {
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
                    ICollection<string> BooleanNames = expression.BoolFieldNames;
                    expression.FieldNames.RemoveWhere(qqq => BooleanNames.Contains(qqq));
                    expression.BoolFieldNames.Clear();
                }
            }
            return reduced_expression_list.Distinct().ToList();
        }


        static public List<string> GetNumericColumnNames(List<MRBooleanExpression> numeric_reduced)
        {
            List<string> numeric_column_names = new List<string>();

            foreach (MRBooleanExpression num_tiers in numeric_reduced)
            {

                numeric_column_names.AddRange(num_tiers.NumericPairs.Keys);
            }

            return numeric_column_names.Distinct().ToList();
        }

        static public Dictionary<string, HashSet<string>> GetAllCategoricalFieldsLevels(List<MRBooleanExpression> input_list
                                                                                  , List<(string, HashSet<string>)> AllFieldsList)
        {

            Dictionary<string, HashSet<string>> CategoricalValues = new Dictionary<string, HashSet<string>>();

            List<string> cat_names = input_list.SelectMany(item => item.CategoricalPairs.Keys).
                                                Distinct().ToList();

            List<string> bool_names = input_list.SelectMany(item => item.BoolFieldNames).
                                                 Distinct().ToList();

            CategoricalValues = AllFieldsList.Where(item => cat_names.Any(names => names.Equals(item.Item1))).
                                               ToDictionary(item =>  item.Item1, item=> item.Item2);

            foreach (string logical_name in bool_names) {
           
                CategoricalValues[logical_name]= new HashSet<string> { "true", "false" };
           
            };

            return CategoricalValues;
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


        static public List<MRBooleanExpression> BoolParamToCatParam(List<MRBooleanExpression> expressions
                                                                    ,bool Add_Value = true) {

            foreach (MRBooleanExpression expression in expressions)
            {
                if (expression.BoolFieldNames.Count > 0)
                {
                    foreach (string bool_name in expression.BoolFieldNames.ToList())
                    {
                        if (Add_Value)
                        {
                            expression.CategoricalPairs.Add(bool_name, new HashSet<string> { "true" });
                        }
                        else {
                            expression.CategoricalPairs.Remove(bool_name);
                        }
                    }
                }
            }
            return expressions; 
        }

        static public List<Dictionary<string, HashSet<string>>> ExtractCategoricalPairs(List<MRBooleanExpression> MRB_list) {

            List<Dictionary<string, HashSet<string>>> cat_pairs_return = new List<Dictionary<string, HashSet<string>>>();
            foreach (MRBooleanExpression expression in MRB_list) {
                cat_pairs_return.Add(expression.CategoricalPairs);
            }
            return cat_pairs_return;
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

                //multi_combos.AddRange(compare_tiers.Where(dict => dict.Count > initial_tier.Count &&
                //                                              initial_tier.Keys.All(init => dict.ContainsKey(init) &&
                //                                                                            dict[init].SetEquals(initial_tier[init]))));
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

                //multi_combos.AddRange(compare_tiers.Where(dict => dict.Count > initial_tier.Count &&
                //                                              initial_tier.Keys.All(init => dict.ContainsKey(init) &&
                //                                                                            dict[init].SetEquals(initial_tier[init]))));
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

                //multi_combos.AddRange(compare_tiers.Where(dict => dict.Count > initial_tier.Count &&
                //                                              initial_tier.Keys.All(init => dict.ContainsKey(init) &&
                //                                                                            dict[init].SetEquals(initial_tier[init]))));
            }
            return result_set.Distinct().ToList();
        }


        static public List<Dictionary<string, HashSet<string>>> GetUncoveredCombos(List<MRBooleanExpression> rule_validation
                                                                                   , List<(string, HashSet<string>)> RequiredFieldsList)
        {
            List<MRBooleanExpression> numeric_columns_removed = MRExpressionList_ReduceFiltersByType(rule_validation
                                                                                                         , "Numeric");
            
            Dictionary<string, HashSet<string>> all_cat_fields_levels = GetAllCategoricalFieldsLevels(numeric_columns_removed
                                                                                                       ,RequiredFieldsList);

            List<Dictionary<string, HashSet<string>>> all_level_combos = FindAllFactorCombos(all_cat_fields_levels);

            List<Dictionary<string, HashSet<string>>> all_las_level_combos = new List<Dictionary<string, HashSet<string>>> ();

            //all_las_level_combos.AddRange(all_level_combos.Where(item => item.Keys.Contains("cand_group"));


            List<Dictionary<string, HashSet<string>>> remaining_combos = new List<Dictionary<string, HashSet<string>>>(all_level_combos);
            List<Dictionary<string, HashSet<string>>> matching_combos = new List<Dictionary<string, HashSet<string>>>();
            
            List <MRBooleanExpression> remaining_categorical_tiers = new List<MRBooleanExpression>(numeric_columns_removed);

            List<Dictionary<string, HashSet<string>>> numeric_columns_removed_2 = new List<Dictionary<string, HashSet<string>>>(ExtractCategoricalPairs(BoolParamToCatParam(numeric_columns_removed)));


            foreach (Dictionary<string, HashSet<string>> expression in numeric_columns_removed_2)
            {

               remaining_combos.RemoveAll(item => item.Count.Equals(expression.Count) &&
                                                  item.Keys.All(key => expression.ContainsKey(key)
                                                                && item[key].SetEquals(expression[key].Distinct().Select(x => x.Trim('\''))
                                                                ))
                                           );
                
                int match_n = matching_combos.Count;

                matching_combos.AddRange(all_level_combos.Where(item => item.Count.Equals(expression.Count) &&
                                                              item.Keys.All(key => expression.ContainsKey(key)
                                                                            && item[key].SetEquals(expression[key].Distinct().Select(x => x.Trim('\''))
                                                                            ))
                                                       ));
              //  if (!match_n.Equals(matching_combos.Count))
              //  {
              //      remaining_categorical_tiers.Remove(expression);
              //  }
            }



            List<Dictionary<string, HashSet<string>>> multi_allocated = Compare_Sub_Tiers(numeric_columns_removed_2);
            List<Dictionary<string, HashSet<string>>> un_allocated = Compare_Two_Sub_Tiers_up(matching_combos, remaining_combos);
            List<Dictionary<string, HashSet<string>>> removed_combos = Compare_Two_Sub_Tiers_keep(matching_combos, remaining_combos);
            List<Dictionary<string, HashSet<string>>> un_allocated2 = Compare_Two_Sub_Tiers_down(removed_combos, un_allocated);



            return un_allocated2;
        }
    }
}