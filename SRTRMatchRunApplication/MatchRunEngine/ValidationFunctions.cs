using System;
using System.Collections.Generic;
using MatchRunEngine;

static class ValidationFunctions
{
    static List<MRBooleanExpression> MRExpressionList_SelectElementsByName(List<MRBooleanExpression> input_list
                                                                    ,string field_name)
	{
        List<MRBooleanExpression> filtered_expression_list = new List<MRBooleanExpression>(input_list);

        //filter the list of expressions to only those with the given field name

        return filtered_expression_list;
	}

    static List<MRBooleanExpression> MRExpressionList_ReduceFiltersByName(List<MRBooleanExpression> input_list
                                                                    , string field_name)
    {
        List<MRBooleanExpression> reduced_expression_list = new List<MRBooleanExpression>(input_list);

        //reduced_expression_list.ForEach(item => item.FieldNames.Remove(field_name));
        //reduced_expression_list.ForEach(item => item.NumericPairs.Remove(field_name));
        //reduced_expression_list.ForEach(item => item.CategoricalPairs.Remove(field_name));

        return reduced_expression_list;
    }
}
