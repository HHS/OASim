using System;
using System.Collections.Generic;
using System.Linq;
using MatchRunEngine;

namespace MatchRunEngine
{
    public static class ValidationFunctions
    {
        public static List<MRBooleanExpression> MRExpressionList_SelectFiltersByName(List<MRBooleanExpression> input_list
                                                                              , string field_name)
        {
            //List<MRBooleanExpression> filtered_expression_list = new List<MRBooleanExpression>(input_list);

            //filtered_expression_list.Where(expression => expression.FieldNames.Contains(field_name)).ToList();

            List<MRBooleanExpression> filtered_expression_list = input_list.Where(expression => expression.FieldNames.Contains(field_name)).
                                                Select(expression => new MRBooleanExpression(expression)).ToList();
            
            //filtered_expression_list = input_list.Select(expression =>  MRBooleanExpression(expression)).ToList();

            //filter the list of expressions to only those with the given field name using input_list.FieldNames


            return filtered_expression_list;
        }

        static public List<MRBooleanExpression> MRExpressionList_ReduceFiltersByName(List<MRBooleanExpression> input_list
                                                                              , string field_name)
        { 
            List<MRBooleanExpression> reduced_expression_list = input_list.Select(expression => new MRBooleanExpression(expression)).ToList();

            //reduced_expression_list = input_list;

            // reduced_expression_list.RemoveAll(expression => expression.FieldNames.Contains(field_name) ||
            //                                               expression.NumericPairs
            reduced_expression_list.ForEach(expression =>
            {
                expression.NumericPairs.Remove(field_name);
                expression.CategoricalPairs.Remove(field_name);
                expression.FieldNames.Remove(field_name);
            });
            reduced_expression_list = reduced_expression_list.Distinct().ToList();
            //reduced_expression_list.ForEach(item => item.CategoricalPairs.Remove(field_name));

            return reduced_expression_list;
        }

        static public Dictionary<MRBooleanExpression, List<Interval>> CollectIntervalPerExpression(List<MRBooleanExpression> reduced_list
                                                                                                   ,List<MRBooleanExpression> full_list
                                                                                                   ,string interval_name) {
            Dictionary<MRBooleanExpression, List<Interval>> intervals_per_expression = new Dictionary<MRBooleanExpression, List<Interval>>();

            foreach (MRBooleanExpression reduced_expressions in reduced_list)
            {

                //intervals_per_tier.Add(cat_tier.CandidateFilter, interval_tiers.Where(item => item.Equals(cat_tier)).ToList());//.SelectMany(qqq => qqq.CandidateFilter.NumericPairs.Select(www => www.Value)).ToList());
                intervals_per_expression.Add(reduced_expressions
                                       , full_list.Where(expression => expression.SubExpressionEquals(reduced_expressions, interval_name))
                                                      .SelectMany(qqq => qqq.NumericPairs.Where(zzz => zzz.Key == interval_name)
                                                                                                         .Select(www => www.Value))
                                  .ToList());
            }
            return intervals_per_expression;
        }

        static public Dictionary<MRBooleanExpression, Dictionary<string, bool>> IsCompleteAndDisjoint(Dictionary<MRBooleanExpression, List<Interval>> collected_intervals) {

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
                                                                                                    , string interval_name)
        {
            List<MRBooleanExpression> selected_tester = MRExpressionList_SelectFiltersByName(Allocation_List
                                                                            , interval_name);


            List<MRBooleanExpression> reduced_tester = MRExpressionList_ReduceFiltersByName(selected_tester
                                                                                            , interval_name);

            // List<MRBooleanExpression> subeq_tester = selected_tester.Where(expression => expression.SubExpressionEquals(reduced_tester[0], "cand_don_distance")).ToList();

            Dictionary<MRBooleanExpression, List<Interval>> reduced_intervals_tester = CollectIntervalPerExpression(reduced_tester
                                                                                                                  , selected_tester
                                                                                                                , interval_name);

            Dictionary<MRBooleanExpression, Dictionary<string, bool>> intervals_CAD = IsCompleteAndDisjoint(reduced_intervals_tester);
            return intervals_CAD;
        }
    }
}