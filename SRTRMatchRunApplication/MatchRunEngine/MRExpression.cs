using System;
using NCalc;
using NCalc.Domain;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Data;
using GenericParsing;
using Serilog;

namespace MatchRunEngine
{
    /// <summary>
    /// Holds math expressions, finds undefined arguments,
    /// and supplies a member function Calculate() to
    /// evaluate the expression
    /// </summary>
    /// 
    public abstract class MRExpression
    {
        public enum NegationEnum { negated, not_negated }
        public Expression ParserExpression { get; set; }
        protected HashSet<string> SubExpressions { get; private set; }
        public Dictionary<string, DataType?> FieldRefs { get; protected set; }
        public Dictionary<string, NegationEnum> BooleanPairs { get; protected set; }
        public Dictionary<string, (bool needs_validation, HashSet<string> levels)> CategoricalPairs { get; protected set; }
        public Dictionary<string, Interval> NumericPairs { get; protected set; }

        protected T evaluate<T>(DataClasses.DonorClass Donor
                                , DataClasses.CandidateClass Candidate
                                , Dictionary<string, IField> Fields
                                , bool CheckForCorrectType = false)
        {
            HashSet<string> CandsWithNulls = new HashSet<string>();
            return evaluate<T>(Donor, Candidate, Fields, null, ref CandsWithNulls, CheckForCorrectType);
        }

        /// <summary>
        /// Evaluates a mathematical expression
        /// and returns the result as a boolean or a double
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="Donor"></param>
        /// <param name="Candidate"></param>
        /// <param name="CheckForErrors"></param>
        /// <returns> Returns a boolean when called by an MRBooleanExpression object 
        /// and returns a double when called by an MRNumericExpression object </returns>
        protected T evaluate<T>(DataClasses.DonorClass Donor
                                , DataClasses.CandidateClass Candidate
                                , Dictionary<string, IField> Fields
                                , List<DataClasses.CandidateClass> GroupForSorting
                                , ref HashSet<string> CandsWithNulls
                                , bool CheckForCorrectType = false)
        {
            List<string> column_names = new List<string>();

            // define all the parameters in the expression
            foreach (string param in FieldRefs.Keys)
            {
                // fill in all values with a 1 just to find what return type it has (bool or numeric)
                if (CheckForCorrectType)
                {
                    ParserExpression.Parameters[param] = 1;
                    continue;
                }

                if (!Fields.ContainsKey(param))
                {
                    throw new Exception("Field not defined: " + param);
                }

                IField current_field = Fields[param];

                // create key to look up in dictionary
                Type fieldtype = current_field.GetType();
                string key = string.Join(MRFunction.delimiter, new string[] { param, Candidate?.id, Donor?.id });
                if (fieldtype.Equals(typeof(AggrField)))
                    key = string.Join(MRFunction.delimiter, new string[] { param, "_aggr_", Donor?.id });

                if (MRFunction.CandDonValues.TryGetValue(key, out object result))
                    ParserExpression.Parameters[param] = result;
                else
                {
                    if (fieldtype.Equals(typeof(InputField)))
                    {
                        InputField my_field = current_field as InputField;
                        InputFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(ExpressionField)))
                    {
                        ExpressionField my_field = current_field as ExpressionField;
                        ExpressionFieldEval(param, my_field, ref CandsWithNulls);
                    }
                    else if (fieldtype.Equals(typeof(LookupField)))
                    {
                        LookupField my_field = current_field as LookupField;
                        LookupFieldEval(param, my_field, ref CandsWithNulls);
                    }
                    else if (fieldtype.Equals(typeof(HLACheckField)))
                    {
                        HLACheckField my_field = current_field as HLACheckField;
                        HLACheckFieldEval(param, my_field);
                    }
                    else
                    {
                        AggrField my_field = current_field as AggrField;
                        AggrFieldEval(param, my_field, ref CandsWithNulls);
                    }

                    MRFunction.CandDonValues.Add(key, ParserExpression.Parameters[param]);
                }
                // log the resuls of the evaluation
                var evalresults = new { cand_id = Candidate?.id, don_id = Donor?.id, field = param, value = ParserExpression.Parameters[param] };
                Log.Debug("Parameter evaluation results {@evalresults}", evalresults);
            }

            MRExpression new_expression;

            // null handling
            if (!CheckForCorrectType && ParserExpression.Parameters.ContainsValue(null))
            {
                Dictionary<string, object> values_to_replace = new Dictionary<string, object>();

                string expression_string = ParserExpression.ParsedExpression.ToString().Replace("[", "").Replace("]", "");

                foreach (KeyValuePair<string, object> entry in ParserExpression.Parameters)
                {
                    if (entry.Value == null)
                    {
                        if (this is MRBooleanExpression)
                        {
                            foreach (string subexp in SubExpressions)
                            {
                                MRBooleanExpression temp_exp = new MRBooleanExpression(subexp);

                                if (temp_exp.ParserExpression.Parameters.ContainsKey(entry.Key))
                                {
                                    string subexp_trimmed = subexp.Replace("[", "").Replace("]", "");
                                    if (subexp_trimmed.Contains("!="))
                                        expression_string = expression_string.Replace(subexp_trimmed, "1");
                                    else expression_string = expression_string.Replace(subexp_trimmed, "0");
                                }
                            }
                        }

                        else
                        {
                            if (FieldRefs[entry.Key] == DataType.boolean) values_to_replace.Add(entry.Key, false);
                            else if (FieldRefs[entry.Key] == DataType.categorical) values_to_replace.Add(entry.Key, "");
                            else values_to_replace.Add(entry.Key, double.NaN);
                        }
                    }
                }

                Dictionary<string, object> old_parameters = ParserExpression.Parameters;

                if (this is MRBooleanExpression) new_expression = new MRBooleanExpression(expression_string);
                else if (this is MRCategoricalExpression) new_expression = new MRCategoricalExpression(expression_string);
                else new_expression = new MRNumericExpression(expression_string);

                new_expression.ParserExpression.Parameters = old_parameters;

                foreach (KeyValuePair<string, object> entry in values_to_replace)
                {
                    new_expression.ParserExpression.Parameters[entry.Key] = values_to_replace[entry.Key];
                }
            }
            else new_expression = this;

            // this will catch type mismatches that shouldn't exist
            // i.e. an MRBooleanExpression trying to return a 1/0 instead of true/false
            // or an MRCategoricalExpression trying to return a char instead of a string
            // or an MRNumericExpression trying to return an int instead of a double
            if (typeof(T) == typeof(bool) && !(new_expression.ParserExpression.Evaluate() is bool))
                return (T)(object)Convert.ToBoolean(new_expression.ParserExpression.Evaluate());
            if (typeof(T) == typeof(string) && !(new_expression.ParserExpression.Evaluate() is string))
                return (T)(object)Convert.ToString(new_expression.ParserExpression.Evaluate());
            if (typeof(T) == typeof(double) && !(new_expression.ParserExpression.Evaluate() is double))
                return (T)(object)Convert.ToDouble(new_expression.ParserExpression.Evaluate());

            return (T)new_expression.ParserExpression.Evaluate();

            // evaluate a boolean derived field
            void ExpressionFieldEval(string param, ExpressionField my_field, ref HashSet<string> cands_with_nulls)
            {
                if (my_field.Expression is MRBooleanExpression)
                    ParserExpression.Parameters[param] = (my_field.Expression as MRBooleanExpression).Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
                else if (my_field.Expression is MRCategoricalExpression)
                    ParserExpression.Parameters[param] = (my_field.Expression as MRCategoricalExpression).Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
                else ParserExpression.Parameters[param] = (my_field.Expression as MRNumericExpression).Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
            }

            // evaluate a field with a table lookup
            void LookupFieldEval(string param, LookupField my_field, ref HashSet<string> cands_with_nulls)
            {
                MRCategoricalExpression NameExp;
                object result;

                DataTable my_table = my_field.Table.Values;

                column_names = my_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
                column_names.Remove(my_field.Column);

                // find the correct values for the given candidate/donor parameters
                List<object> EvaluatedRow = new List<object>();
                foreach (string name in column_names)
                {
                    NameExp = new MRCategoricalExpression(name);
                    result = NameExp.Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
                    if (result == null) throw new ArgumentException("could not evaluate column in table: " + name);
                    EvaluatedRow.Add(result.ToString().Trim(' ') as object);
                }

                // find where the corresponding row exists in the table
                DataRow FindRow;
                object[] RowArray = EvaluatedRow.ToArray();
                if (RowArray.Length == my_table.PrimaryKey.Length)
                    FindRow = my_table.Rows.Find(RowArray);
                else throw new ArgumentException("Could not find row in datatable corresponding to given data - perhaps a problem with the primary keys");

                string TableResult;
                if (FindRow != null)
                    TableResult = FindRow[my_field.Column] as string;
                else throw new ArgumentException("No row in table associated with given data");

                ParserExpression.Parameters[param] = TableResult;
            }

            // evaluate a field that exists in one of the donor/candidate numeric/categorical dictionaries
            void InputFieldEval(string param, InputField my_field)
            {
                if (my_field.Source == InputSource.candidate)
                {
                    if (my_field.Type == DataType.boolean)
                    {
                        ParserExpression.Parameters[param] = Candidate.BooleanValues[param];
                        return;
                    }
                    if (my_field.Type == DataType.categorical)
                    {
                        ParserExpression.Parameters[param] = Candidate.CategoricalValues[param];
                        return;
                    }
                    if (my_field.Type == DataType.numeric)
                    {
                        ParserExpression.Parameters[param] = Candidate.NumericValues[param];
                        return;
                    }
                    else throw new ArgumentException("Field was not given a value type: " + my_field.Name);
                }

                if (my_field.Source == InputSource.donor)
                {
                    if (my_field.Type == DataType.boolean)
                    {
                        ParserExpression.Parameters[param] = Donor.BooleanValues[param];
                        return;
                    }
                    if (my_field.Type == DataType.categorical)
                    {
                        ParserExpression.Parameters[param] = Donor.CategoricalValues[param];
                        return;
                    }
                    if (my_field.Type == DataType.numeric)
                    {
                        ParserExpression.Parameters[param] = Donor.NumericValues[param];
                        return;
                    }
                    else throw new ArgumentException("Field was not given a value type: " + my_field.Name);
                }

                throw new ArgumentException("Field was not given an input source: " + my_field.Name);
            }

            void HLACheckFieldEval(string param, HLACheckField my_field)
            {
                if (my_field.NumEquivalencies.ContainsKey((Donor?.id, Candidate?.id)))
                    ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.id, Candidate?.id)];
                else ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.id, "default")];
            }

            void AggrFieldEval(string param, AggrField my_field, ref HashSet<string> cands_with_nulls)
            {
                List<double> results = new List<double>();

                foreach (DataClasses.CandidateClass cand in GroupForSorting)
                    results.Add(my_field.Expression.Evaluate(Donor, cand, Fields, GroupForSorting, ref cands_with_nulls));

                results.Sort();

                if (my_field.Type == AggrFieldDescriptor.AgrrType.max)
                    ParserExpression.Parameters[param] = results.Max();
                else if (my_field.Type == AggrFieldDescriptor.AgrrType.mean)
                    ParserExpression.Parameters[param] = results.Average();
                else if (my_field.Type == AggrFieldDescriptor.AgrrType.median)
                    ParserExpression.Parameters[param] = results[Convert.ToInt32(Math.Ceiling(Convert.ToDouble(results.Count / 2)))]; // median will be defined as the lower of the two midpoints in a list with an even number of entries
                else if (my_field.Type == AggrFieldDescriptor.AgrrType.min)
                    ParserExpression.Parameters[param] = results.Min();
                else if (my_field.Type == AggrFieldDescriptor.AgrrType.sum)
                    ParserExpression.Parameters[param] = results.Sum();
                else throw new Exception("aggregate type not defined: " + my_field.Type.ToString());
            }
        }

        /// <summary>
        /// Checks if the expression is of the expected form - a logical
        /// expression for MRBooleanExpression or a numeric expression
        /// for MRNumericExpression
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <param name="type"></param>
        protected void CheckForCorrectType(string ExpressionString, DataType type)
        {
            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);

            // cannot check the return type of an if function
            if (exp.GetType() == typeof(Function) && (exp as Function).Identifier.ToString().Trim('[', ']') == "if")
            {
                return;
            }

            object result = evaluate<object>(null, null, null, true);

            if (type == DataType.boolean)
            {
                // the second condition in the if statement below allows a stand-alone boolean to pass this test
                // since the stand-alone boolean will evaluate to 1
                if (!(result is bool) && !(Convert.ToInt32(result) == 1) && !(Convert.ToInt32(result) == 0))
                {
                    throw new ArgumentException("Expected a logical expression and didn't get it: " + ExpressionString);
                }
            }

            else if (type == DataType.categorical)
            {
                // an MRCategoricalExpression should just be a single identifier
                // so in this case, it should always return 1
                if (!(Convert.ToInt32(result) == 1) && !(Convert.ToInt32(result) == 0))
                {
                    throw new ArgumentException("Expected a categorical expression and didn't get it: " + ExpressionString);
                }
            }

            else // type = DataType.numeric
            {
                // check if the numeric expression returns a number (could be int, double, float, etc., but it should be able to be parsed as a double)
                if (!double.TryParse(Convert.ToString(result), out double n))
                {
                    throw new ArgumentException("Expected a numeric expression and didn't get it: " + ExpressionString);
                }
            }
        }

        // class adapted from https://www.codeproject.com/Articles/18880/State-of-the-Art-Expression-Evaluation
        // that allows the code to extract the undefined parameters from an NCalc expression
        public class ParameterExtractionVisitor : LogicalExpressionVisitor
        {
            public HashSet<string> Parameters = new HashSet<string>();

            public override void Visit(Identifier function)
            {
                //Parameter - add to list
                Parameters.Add(function.Name);
            }

            public override void Visit(UnaryExpression expression)
            {
                string exp_string = (expression as UnaryExpression).Expression.ToString().Trim('[', ']');
                LogicalExpression exp = Expression.Compile(exp_string, false);
                ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
                exp.Accept(visitor);
                Parameters = new HashSet<string>(Parameters.Concat(visitor.Parameters));
            }

            public override void Visit(BinaryExpression expression)
            {
                //Visit left and right
                expression.LeftExpression.Accept(this);
                expression.RightExpression.Accept(this);
            }

            public override void Visit(TernaryExpression expression)
            {
                //Visit left, right and middle
                expression.LeftExpression.Accept(this);
                expression.RightExpression.Accept(this);
                expression.MiddleExpression.Accept(this);
            }

            public override void Visit(Function function)
            {
                foreach (var expression in function.Expressions)
                {
                    expression.Accept(this);
                }
            }

            public override void Visit(LogicalExpression expression)
            {
                expression.Accept(this);
            }

            public override void Visit(ValueExpression expression)
            {

            }
        }

        /// <summary>
        /// Acts as the constructor for the two different MRExpression derived classes
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <param name="type"></param>
        protected void DeclareProperties(string ExpressionString
                                        , DataType type)
        {
            SubExpressions = new HashSet<string>();
            FieldRefs = new Dictionary<string, DataType?>();
            BooleanPairs = new Dictionary<string, NegationEnum>();
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            NumericPairs = new Dictionary<string, Interval>();

            ParserExpression = new Expression(ExpressionString);
            // check if it follows NCalc expression syntax
            if (ParserExpression.HasErrors())
                throw new ArgumentException("Invalid syntax in mathematical expression: " + ExpressionString);

            // find the undefined parameters in the NCalc expression
            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);
            foreach (string param in visitor.Parameters) FieldRefs.Add(param, null);

            // make sure the expression is logical for MRBooleanExpression 
            // or numeric for MRNumericExpression
            CheckForCorrectType(ExpressionString, type);

            // find the types and levels associated with the different field names in the expression
            FindFieldTypesAndLevels(ExpressionString);
        }

        protected void AddToFieldRefs(string name, DataType? data_type)
        {
            if (FieldRefs.ContainsKey(name))
            {
                if (FieldRefs[name] != null && FieldRefs[name] != data_type)
                {
                    throw new Exception("field cannot be treated as two different types: " + name);
                }
                FieldRefs[name] = data_type;
            }
            else throw new Exception("expression not parsed correctly: " + ParserExpression?.ParsedExpression?.ToString());
        }

        protected void FindFieldTypesAndLevels(string ExpressionString)
        {
            if (ExpressionString.Trim('[', ']', '(', ')') == "True")
                ExpressionString = "true";
            else if (ExpressionString.Trim('[', ']', '(', ')') == "False")
                ExpressionString = "false";

            LogicalExpression expression = Expression.Compile(ExpressionString, false);

            Type expression_type = expression.GetType();

            // check if it's a stand-alone field name
            if (expression_type == typeof(Identifier))
            {
                SubExpressions.Add(expression.ToString());
                if (this is MRBooleanExpression)
                {
                    AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.boolean);
                    AddBooleanToDictionary(ExpressionString.Trim('[', ']'), NegationEnum.not_negated);
                }
                else if (this is MRNumericExpression) AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.numeric);
                else AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.categorical);
            }

            // a UnaryExpression should only show up if it's a negated stand-alone boolean
            else if (expression_type == typeof(UnaryExpression))
            {
                string UnaryExpressionString = (expression as UnaryExpression).Expression.ToString().Trim('[', ']');
                if ((expression as UnaryExpression).Expression.GetType() == typeof(Identifier))
                    AddBooleanToDictionary(UnaryExpressionString, NegationEnum.negated);
                FindFieldTypesAndLevels(UnaryExpressionString);
            }

            else if (expression_type == typeof(Function))
            {
                List<LogicalExpression> parameters = (expression as Function).Expressions.ToList();

                if ((expression as Function).Identifier.ToString().Trim('[', ']') == "if")
                {
                    if (parameters[0].GetType() == typeof(Identifier))
                    {
                        AddToFieldRefs(parameters[0].ToString().Trim('[', ']'), DataType.boolean);
                        parameters.Remove(parameters[0]);
                    }
                }

                foreach (LogicalExpression param in parameters)
                {
                    FindFieldTypesAndLevels(param.ToString());
                }
            }

            else if (expression_type == typeof(BinaryExpression))
            {
                LogicalExpression LeftExp = (expression as BinaryExpression).LeftExpression;
                LogicalExpression RightExp = (expression as BinaryExpression).RightExpression;
                Type LeftExpType = LeftExp.GetType();
                Type RightExpType = RightExp.GetType();
                string expression_operator = (expression as BinaryExpression).Type.ToString().Trim();

                bool should_go_into_dictionary = false;
                bool both_are_identifiers = false;
                bool is_numeric_expression = false;
                bool is_numeric_comparison = expression_operator == "Greater" || expression_operator == "GreaterOrEqual" || expression_operator == "Lesser" || expression_operator == "LesserOrEqual";
                bool is_complicated_numeric_comparison = false;

                if ((LeftExpType == typeof(Identifier) && RightExpType == typeof(ValueExpression) || LeftExpType == typeof(ValueExpression) && RightExpType == typeof(Identifier)) && expression_operator != "Plus" && expression_operator != "Minus" && expression_operator != "Times" && expression_operator != "Div" && expression_operator != "And" && expression_operator != "Or")
                {
                    should_go_into_dictionary = true;
                }
                if (LeftExpType == typeof(Identifier) && RightExpType == typeof(Identifier) && FieldRefs.ContainsKey(LeftExp.ToString().Trim('[', ']')) && FieldRefs.ContainsKey(RightExp.ToString().Trim('[', ']')) && expression_operator != "And" && expression_operator != "Or")
                {
                    if (expression_operator == "Plus" || expression_operator == "Minus" || expression_operator == "Times" || expression_operator == "Div")
                    {
                        is_numeric_expression = true;
                    }
                    else
                    {
                        should_go_into_dictionary = true;
                    }
                    both_are_identifiers = true;
                }
                if (is_numeric_comparison && (LeftExpType != typeof(Identifier) && LeftExpType != typeof(ValueExpression) || RightExpType != typeof(Identifier) && RightExpType != typeof(ValueExpression)))
                {
                    is_complicated_numeric_comparison = true;
                }

                if (is_complicated_numeric_comparison)
                {
                    SubExpressions.Add(expression.ToString());
                    ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
                    expression.Accept(visitor);
                    foreach (string param in visitor.Parameters) FieldRefs[param] = DataType.numeric;
                    // still need to add to this because it won't work if one or both sides of the inequality have an if function
                }

                else if (is_numeric_expression && both_are_identifiers)
                {
                    SubExpressions.Add(expression.ToString());
                    AddToFieldRefs(LeftExp.ToString().Trim('[', ']'), DataType.numeric);
                    AddToFieldRefs(RightExp.ToString().Trim('[', ']'), DataType.numeric);
                }

                else if (should_go_into_dictionary)
                {
                    SubExpressions.Add(expression.ToString());
                    string IdentifierString;
                    string ValueString;
                    if (LeftExp.GetType() == typeof(Identifier))
                    {
                        IdentifierString = LeftExp.ToString().Trim('[', ']');
                        ValueString = RightExp.ToString().Trim('[', ']');
                    }
                    else
                    {
                        IdentifierString = RightExp.ToString().Trim('[', ']');
                        ValueString = LeftExp.ToString().Trim('[', ']');
                    }

                    DataType? data_type = null;

                    if (expression_operator == "Equal" || expression_operator == "NotEqual")
                    {
                        data_type = DataType.categorical;
                        AddCategoricalToDictionary(IdentifierString, (expression_operator == "Equal", ValueString));
                        if (both_are_identifiers) AddCategoricalToDictionary(ValueString, (expression_operator == "Equal", IdentifierString));
                    }
                    else if (is_numeric_comparison)
                    {
                        data_type = DataType.numeric;
                        AddNumericToDictionary(IdentifierString, expression_operator, ValueString, IdentifierString == LeftExp.ToString().Trim('[', ']'));
                        if (both_are_identifiers) AddNumericToDictionary(ValueString, expression_operator, IdentifierString, ValueString == LeftExp.ToString().Trim('[', ']'));
                    }

                    AddToFieldRefs(IdentifierString, data_type);
                    if (both_are_identifiers) AddToFieldRefs(ValueString, data_type);
                }

                else
                {
                    FindFieldTypesAndLevels(LeftExp.ToString());
                    FindFieldTypesAndLevels(RightExp.ToString());
                }
            }

            void AddBooleanToDictionary(string key, NegationEnum value)
            {
                if (!BooleanPairs.ContainsKey(key))
                {
                    BooleanPairs.Add(key, value);
                }
            }

            void AddCategoricalToDictionary(string key, (bool, string) value)
            {
                if (!CategoricalPairs.ContainsKey(key))
                {
                    CategoricalPairs.Add(key, (value.Item1, new HashSet<string> { value.Item2 }));
                }
                else
                {
                    CategoricalPairs[key].levels.Add(value.Item2);
                    if (CategoricalPairs[key].needs_validation) CategoricalPairs[key] = (value.Item1, CategoricalPairs[key].levels);
                }
            }

            void AddNumericToDictionary(string key, string comparison_operator, object endpoint, bool key_is_left_exp)
            {
                bool endpoint_is_number = double.TryParse(endpoint as string, out double endpoint_value);

                // check if the endpoint is an actual number or a valid parameter
                if (!endpoint_is_number && !FieldRefs.ContainsKey(endpoint as string))
                    throw new ArgumentException("unparsable value in expression: " + ParserExpression?.ParsedExpression?.ToString());

                if (endpoint_is_number) endpoint = endpoint_value;

                if (!key_is_left_exp)
                {
                    if (comparison_operator == "Greater") comparison_operator = "Lesser";
                    else if (comparison_operator == "GreaterOrEqual") comparison_operator = "LesserOrEqual";
                    else if (comparison_operator == "Lesser") comparison_operator = "Greater";
                    else comparison_operator = "GreaterOrEqual";
                }

                Interval interval;

                if (!NumericPairs.ContainsKey(key)) interval = new Interval(Interval.EndTypeEnum.open, double.NegativeInfinity, double.PositiveInfinity, Interval.EndTypeEnum.open);
                else interval = NumericPairs[key];

                if (comparison_operator == "Greater")
                {
                    interval.LeftType = Interval.EndTypeEnum.open;
                    interval.Minimum = endpoint;
                }
                else if (comparison_operator == "GreaterOrEqual")
                {
                    interval.LeftType = Interval.EndTypeEnum.closed;
                    interval.Minimum = endpoint;
                }
                else if (comparison_operator == "Lesser")
                {
                    interval.Maximum = endpoint;
                    interval.RightType = Interval.EndTypeEnum.open;
                }
                else
                {
                    interval.Maximum = endpoint;
                    interval.RightType = Interval.EndTypeEnum.closed;
                }

                if (!NumericPairs.ContainsKey(key)) NumericPairs.Add(key, interval);
                else NumericPairs[key] = interval;
            }
        }

        protected void CheckFieldTypes()
        {
            if (FieldRefs.ContainsValue(null))
            {
                string UndefinedFields = "";
                foreach (KeyValuePair<string, DataType?> element in FieldRefs)
                {
                    if (element.Value == null) UndefinedFields += element.Key + ", ";
                }
                UndefinedFields = UndefinedFields.Remove(UndefinedFields.Length - 2);
                throw new Exception("type could not be identified for field(s): " + UndefinedFields);
            }
        }
    }

    public class MRBooleanExpression : MRExpression
    {
        private HashSet<MRBooleanExpression> ExpressionsSplitByOrs { get; set; }

        public MRBooleanExpression(string ExpressionString)
        {
            ExpressionsSplitByOrs = new HashSet<MRBooleanExpression>();
            DeclareProperties(ExpressionString, DataType.boolean);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
        }

        public MRBooleanExpression(MRBooleanExpression existing_Expression)
        {
            BooleanPairs = new Dictionary<string, NegationEnum>(existing_Expression.BooleanPairs);
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>(existing_Expression.CategoricalPairs);
            NumericPairs = new Dictionary<string, Interval>(existing_Expression.NumericPairs);
            FieldRefs = new Dictionary<string, DataType?>(existing_Expression.FieldRefs);
        }


        public bool Evaluate(DataClasses.DonorClass Donor
                             , DataClasses.CandidateClass Candidate
                             , Dictionary<string, IField> Fields
                             , List<DataClasses.CandidateClass> GroupForSorting
                             , ref HashSet<string> CandsWithNulls)
        {
            var result = evaluate<bool>(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = Candidate?.id, don_id = Donor?.id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }

        /// <summary>
        /// checks if two expressions have the same field names in them, 
        /// i.e. if just the contents of the FieldNames properties are equal
        /// </summary>
        /// <param name="expression"></param>
        /// <returns></returns>
        public bool IsEqual_WithoutValues(MRBooleanExpression expression)
        {
            return new HashSet<string>(FieldRefs.Keys).SetEquals(new HashSet<string>(expression.FieldRefs.Keys));
        }

        /// <summary>
        /// checks if all the field names with their values are equal, 
        /// i.e. if all the contents of FieldNames, BoolFieldNames, 
        /// CategoricalPairs, and NumericPairs are equal
        /// </summary>
        /// <param name="expression"></param>
        /// <returns></returns>
        public bool IsEqual_WithValues(MRBooleanExpression expression)
        {
            // checks that the contents of FieldNames are equal
            if (!IsEqual_WithoutValues(expression))
                return false;

            // checks that the two BooleanPairs have the same length
            if (BooleanPairs.Count != expression.BooleanPairs.Count)
                return false;

            // checks that the two CategoricalPairs have the same length
            if (CategoricalPairs.Count != expression.CategoricalPairs.Count)
                return false;

            // checks that the two NumericPairs have the same length
            if (NumericPairs.Count != expression.NumericPairs.Count)
                return false;

            foreach (string key in FieldRefs.Keys)
            {
                if (!expression.FieldRefs.ContainsKey(key))
                    return false;
                if (!FieldRefs[key].Equals(expression.FieldRefs[key]))
                    return false;
            }

            // checks that the two BooleanPairs have the same keys
            // with the same values
            foreach (string key in BooleanPairs.Keys)
            {
                if (!expression.BooleanPairs.ContainsKey(key))
                    return false;
                if (!BooleanPairs[key].Equals(expression.BooleanPairs[key]))
                    return false;
            }

            List<string> cat_keys = CategoricalPairs.Keys.ToList();

            // checks that the two CategoricalPairs have the same keys
            // with the same values
            foreach (string key in cat_keys)
            {
                if (!expression.CategoricalPairs.ContainsKey(key))
                    return false;
                if (!CategoricalPairs[key].needs_validation.Equals(expression.CategoricalPairs[key].needs_validation))
                    return false;
                if (!CategoricalPairs[key].levels.SetEquals(expression.CategoricalPairs[key].levels))
                    return false;
            }

            List<string> num_keys = NumericPairs.Keys.ToList();

            // checks that the two NumericPairs have the same keys
            // with the same values
            foreach (string key in num_keys)
            {
                if (!expression.NumericPairs.ContainsKey(key))
                    return false;
                if (!NumericPairs[key].IsEqual(expression.NumericPairs[key]))
                    return false;
            }

            return true;
        }

        public bool Equals(MRBooleanExpression expression)
        {
            return IsEqual_WithValues(expression);
        }

        public override bool Equals(object obj)
        {
            if (obj.GetType() != GetType())
                return false;
            return Equals(obj as MRBooleanExpression);
        }

        // returns hashcode for an MRBooleanExpression object - 
        // ignores original order in list/dictionary properties, just as the Equals method ignores it
        public override int GetHashCode()
        {
            return HashCodeForHashSet(new HashSet<string>(FieldRefs.Keys)) ^ HashCodeForBoolDictionary(BooleanPairs) ^ HashCodeForCatDictionary(CategoricalPairs) ^ HashCodeForNumDictionary(NumericPairs);

            int HashCodeForHashSet(HashSet<string> my_strings)
            {
                int hash = 17;
                List<string> list_strings = my_strings.ToList();
                list_strings.Sort();
                foreach (string my_string in list_strings)
                {
                    hash = hash * 31 + my_string.GetHashCode();
                }
                return hash;
            }

            int HashCodeForBoolDictionary(Dictionary<string, NegationEnum> bool_pairs)
            {
                int hash = 17;
                List<string> keys = bool_pairs.Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + bool_pairs[key].GetHashCode();
                }
                return hash;
            }

            int HashCodeForCatDictionary(Dictionary<string, (bool, HashSet<string>)> cat_pairs)
            {
                int hash = 17;
                List<string> keys = cat_pairs.Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + HashCodeForHashSet(cat_pairs[key].Item2);
                }
                return hash;
            }

            int HashCodeForNumDictionary(Dictionary<string, Interval> num_pairs)
            {
                int hash = 17;
                List<string> keys = num_pairs.Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + num_pairs[key].GetHashCode();
                }
                return hash;
            }
        }

        public bool SubExpressionEquals(MRBooleanExpression expression, string omited_field_name)
        {
            MRBooleanExpression reduced_holder = new MRBooleanExpression(this);

            reduced_holder.NumericPairs.Remove(omited_field_name);
            reduced_holder.CategoricalPairs.Remove(omited_field_name);
            reduced_holder.BooleanPairs.Remove(omited_field_name);
            reduced_holder.FieldRefs.Remove(omited_field_name);

            return reduced_holder.IsEqual_WithValues(expression);
        }

        /// <summary>
        /// Gets the ExpressionsSplitByOrs property
        /// by either creating it if it doesn't already exist
        /// or simply returning it if it does exist
        /// </summary>
        /// <returns>Returns HashSet of MRBooleanExpressions</returns>
        public HashSet<MRBooleanExpression> GetExpressionsSplitByOrs()
        {
            if (ExpressionsSplitByOrs?.Count == 0)
            {
                string saved_expression = "";
                HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
                CallOrSplitter(this, ref saved_expression, ref expressions);
            }
            return ExpressionsSplitByOrs;
        }

        /// <summary>
        /// Calls the OrSplitter function and recurses
        /// until it has a hashset of MRBooleanExpressions
        /// where none of them contain an "or"
        /// </summary>
        /// <param name="expression"></param>
        /// <param name="saved_expression"></param>
        /// <param name="expressions"></param>
        /// <param name="length"></param>
        public static void CallOrSplitter(MRBooleanExpression expression
                                          , ref string saved_expression
                                          , ref HashSet<MRBooleanExpression> expressions
                                          , int? length = null)
        {
            if (expressions.Count == 0)
            {
                string my_string = null;
                OrSplitter(expression, ref saved_expression, ref expressions, ref my_string);
            }
            else
            {
                HashSet<MRBooleanExpression> old_expressions = expressions;
                HashSet<MRBooleanExpression> new_expressions = new HashSet<MRBooleanExpression>();
                int i = 0;
                while (i < old_expressions.Count)
                {
                    expressions = new HashSet<MRBooleanExpression>();
                    MRBooleanExpression exp = old_expressions.ElementAt(i);
                    if (!exp.ParserExpression.ParsedExpression.ToString().Contains(" or "))
                    {
                        new_expressions.Add(exp);
                        i++;
                        continue;
                    }
                    saved_expression = "";
                    string my_string = null;
                    OrSplitter(exp, ref saved_expression, ref expressions, ref my_string);
                    new_expressions.UnionWith(expressions);
                    i++;
                }

                expressions = new_expressions;

                if (length == expressions.Count)
                {
                    expression.ExpressionsSplitByOrs = expressions;
                    return;
                }
            }

            CallOrSplitter(expression, ref saved_expression, ref expressions, expressions.Count);
        }

        protected static void temp_orsplitter(MRBooleanExpression mr_expression)
        {
            HashSet<MRBooleanExpression> split_expressions = new HashSet<MRBooleanExpression>();

            LogicalExpression expression = Expression.Compile(mr_expression.ParserExpression.ParsedExpression.ToString(), false);

            Type expression_type = expression.GetType();

            if (expression_type == typeof(Identifier) || expression_type == typeof(ValueExpression))
            {
                split_expressions.Add(mr_expression);
                return;
            }

            if (expression_type == typeof(UnaryExpression))
            {

            }
        }

        /// <summary>
        /// Takes in an MRBooleanExpression and 
        /// expands it into multiple MRBooleanExpressions 
        /// to get rid of the or's
        /// </summary>
        /// <param name="expression"></param>
        /// <param name="saved_expression"></param>
        /// <param name="expressions"></param>
        /// <param name="old_mathematical_type"></param>
        protected static void OrSplitter(MRBooleanExpression expression
                                        , ref string saved_expression
                                        , ref HashSet<MRBooleanExpression> expressions
                                        , ref string old_mathematical_type)
        {
            Expression ParserExpression = expression.ParserExpression;
            LogicalExpression log_exp = Expression.Compile(ParserExpression.ParsedExpression.ToString(), false);

            if (log_exp.GetType() == typeof(UnaryExpression))
            {
                MRBooleanExpression temp_exp = new MRBooleanExpression((log_exp as UnaryExpression).Expression.ToString());
                ParserExpression = temp_exp.ParserExpression;
                if ((log_exp as UnaryExpression).Type.ToString().Trim() == "Not")
                {
                    if (saved_expression != "not")
                    {
                        if (saved_expression == "")
                            saved_expression += "not";
                        else saved_expression += " and not ";
                    }
                }
                log_exp = (log_exp as UnaryExpression).Expression;
            }

            // if it has no subexpressions, 
            // then we don't need to keep splitting it,
            // so we can just add it to expressions and quit there
            if (!HasSubExpressions(log_exp))
            {
                expressions.Add(new MRBooleanExpression(saved_expression + log_exp.ToString()));
                return;
            }

            // if it doesn't contain any or's
            // we can add it to expressions and stop
            if (!log_exp.ToString().ToLower().Contains(" or ") && (old_mathematical_type == null || old_mathematical_type == "or"))
            {
                string mr_exp_string;
                if (saved_expression == "")
                {
                    mr_exp_string = log_exp.ToString();
                }
                else
                {
                    mr_exp_string = "(" + log_exp.ToString() + ")" + " and " + saved_expression;
                }
                expressions.Add(new MRBooleanExpression(mr_exp_string));
                return;
            }

            // split the expression into its left and right parts
            LogicalExpression left_exp = ((BinaryExpression)ParserExpression.ParsedExpression).LeftExpression;
            LogicalExpression right_exp = ((BinaryExpression)ParserExpression.ParsedExpression).RightExpression;

            string left_exp_string = left_exp.ToString();
            string right_exp_string = right_exp.ToString();

            MRBooleanExpression left_exp_mrexpression = new MRBooleanExpression(left_exp_string);
            MRBooleanExpression right_exp_mrexpression = new MRBooleanExpression(right_exp_string);

            // figure out its mathematical type (this will be "and" or "or") that connects the left_exp to the right_exp
            string mathematical_type = ((BinaryExpression)ParserExpression.ParsedExpression).Type.ToString().Trim().ToLower();

            bool already_added_left = false;
            bool already_added_right = false;

            // get any individual expressions at the ends of the expression that are split by or's
            // (that is, something like the "a" and "d" in "a || b && c || d")
            if (mathematical_type == "or" && old_mathematical_type == null && (!left_exp_string.Contains(" and ") || !right_exp_string.Contains(" and ")))
            {
                if (!left_exp_string.Contains(" and "))
                {
                    already_added_left = true;
                    expressions.Add(new MRBooleanExpression(saved_expression + left_exp_string));
                    OrSplitter(new MRBooleanExpression(saved_expression + right_exp_string), ref saved_expression, ref expressions, ref old_mathematical_type);
                    return;
                }
                else
                {
                    already_added_right = true;
                    expressions.Add(new MRBooleanExpression(saved_expression + right_exp_string));
                    OrSplitter(new MRBooleanExpression(saved_expression + left_exp_string), ref saved_expression, ref expressions, ref old_mathematical_type);
                    return;
                }
            }

            // save what the expression currently is
            string old_saved_expression = saved_expression;

            // if left_exp has subexpressions, then recurse
            // and split it into its more base expressions
            if (HasSubExpressions(left_exp) && !already_added_left)
            {
                if (mathematical_type == "and")
                {
                    if (saved_expression == "")
                    {
                        saved_expression = "(" + right_exp_string + ")";
                    }
                    else
                    {
                        saved_expression = "(" + right_exp_string + ")" + " and " + saved_expression;
                    }
                }
                old_mathematical_type = mathematical_type;
                OrSplitter(left_exp_mrexpression, ref saved_expression, ref expressions, ref old_mathematical_type);
                if (mathematical_type == "and" && left_exp_string.Contains(" or "))
                {
                    return;
                }
                if (mathematical_type == "and" || old_mathematical_type == "and")
                {
                    saved_expression = old_saved_expression;
                }
            }

            // if right_exp has subexpressions, then recurse
            // and split it into its more base expressions
            if (HasSubExpressions(right_exp) && !already_added_right)
            {
                if (mathematical_type == "and")
                {
                    if (saved_expression == "")
                    {
                        saved_expression = "(" + left_exp_string + ")";
                    }
                    else
                    {
                        saved_expression = "(" + left_exp_string + ")" + " and " + saved_expression;
                    }
                }
                old_mathematical_type = mathematical_type;
                OrSplitter(right_exp_mrexpression, ref saved_expression, ref expressions, ref old_mathematical_type);
                if (mathematical_type == "and" || old_mathematical_type == "and")
                {
                    saved_expression = old_saved_expression;
                }
            }

            // if mathematical_type == "or" and it's made it through the other checks
            // then it's ready to be added to the expressions hashset
            if (mathematical_type == "or")
            {
                if (!HasSubExpressions(left_exp) && !already_added_left)
                {
                    string mr_exp_string = null;
                    if (saved_expression == "")
                    {
                        mr_exp_string = "(" + left_exp_string + ")";
                    }
                    else
                    {
                        mr_exp_string = "(" + left_exp_string + ")" + " and " + saved_expression;
                    }
                    left_exp_mrexpression = new MRBooleanExpression(mr_exp_string);
                    expressions.Add(left_exp_mrexpression);
                }

                if (!HasSubExpressions(right_exp) && !already_added_right)
                {
                    string mr_exp_string = null;
                    if (saved_expression == "")
                    {
                        mr_exp_string = "(" + right_exp_string + ")";
                    }
                    else
                    {
                        mr_exp_string = "(" + right_exp_string + ")" + " and " + saved_expression;
                    }
                    right_exp_mrexpression = new MRBooleanExpression(mr_exp_string);
                    expressions.Add(right_exp_mrexpression);
                    if (old_mathematical_type != "or")
                    {
                        saved_expression = "";
                        return;
                    }
                }

                if (old_mathematical_type == "and")
                {
                    saved_expression = old_saved_expression;
                }
            }

            return;

            // find if an expression has subexpressions
            bool HasSubExpressions(LogicalExpression exp)
            {
                Type expression_type = exp.GetType();
                if (expression_type == typeof(UnaryExpression) || expression_type == typeof(Identifier) || expression_type == typeof(ValueExpression))
                    return false;

                MRBooleanExpression new_exp = new MRBooleanExpression(exp.ToString());
                string math_type = ((BinaryExpression)new_exp.ParserExpression.ParsedExpression).Type.ToString().Trim().ToLower();
                if (math_type != "or" && math_type != "and")
                    return false;

                return true;
            }
        }
    }

    public class MRCategoricalExpression : MRExpression
    {
        public MRCategoricalExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString, DataType.categorical);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRCategoricalExpression(string ExpressionString)
        {
            return new MRCategoricalExpression(ExpressionString);
        }

        public string Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , Dictionary<string, IField> Fields
                               , List<DataClasses.CandidateClass> GroupForSorting
                               , ref HashSet<string> CandsWithNulls)
        {
            var result = evaluate<string>(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = Candidate?.id, don_id = Donor?.id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }

    public class MRNumericExpression : MRExpression
    {
        public MRNumericExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString, DataType.numeric);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRNumericExpression(string ExpressionString)
        {
            return new MRNumericExpression(ExpressionString);
        }

        public double Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , Dictionary<string, IField> Fields
                               , List<DataClasses.CandidateClass> GroupForSorting
                               , ref HashSet<string> CandsWithNulls)
        {
            var result = evaluate<double>(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = Candidate?.id, don_id = Donor?.id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }
}
