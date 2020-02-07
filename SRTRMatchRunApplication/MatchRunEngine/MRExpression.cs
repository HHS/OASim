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
    /// and supplies a member function evaluate() to
    /// evaluate the expression
    /// </summary>
    public abstract class MRExpression
    {
        public enum NegationEnum { negated, not_negated }
        /// <summary>
        /// an NCalc Expression that stores the expression string
        /// and its related mathematical properties
        /// </summary>
        public Expression ParserExpression { get; set; }
        /// <summary>
        /// a hashset holding all of the smallest components
        /// of the expression, used for null handling
        /// </summary>
        protected HashSet<string> SubExpressions { get; private set; }
        /// <summary>
        /// a dictionary holding all of the field names mentioned in the
        /// expression together with their inferred data types (boolean,
        /// categorical, or numeric)
        /// </summary>
        public Dictionary<string, DataType?> FieldRefs { get; protected set; }
        /// <summary>
        /// a dictionary storing the boolean field names from the expression
        /// with the NegationEnum telling if the field was negated or not
        /// </summary>
        public Dictionary<string, NegationEnum> BooleanPairs { get; protected set; }
        /// <summary>
        /// a dictionary storing the categorical field names from the expression
        /// with their relevant information - the "needs_validation" value tells
        /// you if the categorical cannot be validated (that is, if it was
        /// written with a "not equals" comparison) and the "levels" hashset
        /// stores the levels mentioned for the categorical in the expression
        /// </summary>
        public Dictionary<string, (bool needs_validation, HashSet<string> levels)> CategoricalPairs { get; protected set; }
        /// <summary>
        /// a dictionary storing the numeric field names from the expression
        /// with their allowed numeric range
        /// </summary>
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
        /// and returns the result as a boolean, categorical, or double
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="Donor"></param>
        /// <param name="Candidate"></param>
        /// <param name="Fields"></param>
        /// <param name="GroupForSorting"></param>
        /// <param name="CandsWithNulls"></param>
        /// <param name="CheckForCorrectType"></param>
        /// <returns> Returns a boolean when called by an MRBooleanExpression object, 
        /// returns a string when called by an MRCategoricalExpression object, 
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
                Type fieldtype = current_field.GetType();

                if (MRFunction.CandDonValues.TryGetValue(current_field, Candidate?.id, Donor?.id, out object result))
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

                    MRFunction.CandDonValues.Add(current_field, Candidate?.id, Donor?.id, ParserExpression.Parameters[param]);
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

            // evaluate a derived field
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

            // evaluate an HLACheck field
            void HLACheckFieldEval(string param, HLACheckField my_field)
            {
                if (my_field.NumEquivalencies.ContainsKey((Donor?.id, Candidate?.id)))
                    ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.id, Candidate?.id)];
                else ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.id, "default")];
            }

            // evaluate a field that requires aggregation for calculation
            void AggrFieldEval(string param, AggrField my_field, ref HashSet<string> cands_with_nulls)
            {
                List<double> results = new List<double>();

                foreach (DataClasses.CandidateClass cand in GroupForSorting)
                    results.Add(my_field.Expression.Evaluate(Donor, cand, Fields, GroupForSorting, ref cands_with_nulls));

                results.Sort();

                if (my_field.Type == AggrFieldDescriptor.AggrType.max)
                    ParserExpression.Parameters[param] = results.Max();
                else if (my_field.Type == AggrFieldDescriptor.AggrType.mean)
                    ParserExpression.Parameters[param] = results.Average();
                else if (my_field.Type == AggrFieldDescriptor.AggrType.median)
                    ParserExpression.Parameters[param] = results[Convert.ToInt32(Math.Ceiling(Convert.ToDouble(results.Count / 2)))]; // median will be defined as the lower of the two midpoints in a list with an even number of entries
                else if (my_field.Type == AggrFieldDescriptor.AggrType.min)
                    ParserExpression.Parameters[param] = results.Min();
                else if (my_field.Type == AggrFieldDescriptor.AggrType.sum)
                    ParserExpression.Parameters[param] = results.Sum();
                else throw new Exception("aggregate type not defined: " + my_field.Type.ToString());
            }
        }

        /// <summary>
        /// returns the likely type of an expression string - it cannot tell type for an if function and will always
        /// return boolean for an if function. It also cannot tell type for anything that returns a 1 or 0; these will
        /// also return boolean type
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <returns></returns>
        public static DataType ReturnType(string ExpressionString)
        {
            try
            {
                MRBooleanExpression exp = new MRBooleanExpression(ExpressionString);
                return DataType.boolean;
            }
            catch (ArgumentException)
            {
                try
                {
                    MRCategoricalExpression exp = new MRCategoricalExpression(ExpressionString);
                    return DataType.categorical;
                }
                catch (ArgumentException)
                {
                    try
                    {
                        MRNumericExpression exp = new MRNumericExpression(ExpressionString);
                        return DataType.numeric;
                    }
                    catch (ArgumentException)
                    {
                        throw new Exception("type could not be determined: " + ExpressionString);
                    }
                }
            }
        }

        /// <summary>
        /// Checks if the expression is of the expected form - a logical
        /// expression for MRBooleanExpression, a categorical expression
        /// for MRCategoricalExpreesion, or a numeric expression
        /// for MRNumericExpression. This is a loose check just to see if
        /// an expression is obviously not of the form we expect
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <param name="type"></param>
        protected void CheckForCorrectType(string ExpressionString, DataType type)
        {
            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);

            // cannot check the return type of an if function since an if function will always return a 1 when checking for correct type
            if (exp.GetType() == typeof(Function) && (exp as Function).Identifier.ToString().Trim('[', ']') == "if")
                return;

            object result = evaluate<object>(null, null, null, true);

            if (type == DataType.boolean)
            {
                // the result should either be a boolean (i.e. "1 < 1" is bool) or 1/0 if it's a stand-alone boolean
                if (!(result is bool) && !(Convert.ToDouble(result) == 1) && !(Convert.ToDouble(result) == 0))
                    throw new ArgumentException("Expected a logical expression and didn't get it: " + ExpressionString);
            }

            else if (type == DataType.categorical)
            {
                // an MRCategoricalExpression should just be a single identifier
                // so in this case, it should always return 1 or 0
                if (!(Convert.ToDouble(result) == 1) && !(Convert.ToDouble(result) == 0))
                    throw new ArgumentException("Expected a categorical expression and didn't get it: " + ExpressionString);
            }

            else // type = DataType.numeric
            {
                // check if the numeric expression returns a number (could be int, double, float, etc., but it should be able to be parsed as a double)
                if (!double.TryParse(Convert.ToString(result), out double n))
                    throw new ArgumentException("Expected a numeric expression and didn't get it: " + ExpressionString);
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
        /// Acts as the constructor for the three different MRExpression derived classes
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

            // make sure the expression is logical for MRBooleanExpression,
            // categorical for MRCategoricalExpression,
            // or numeric for MRNumericExpression
            CheckForCorrectType(ExpressionString, type);

            // find the types and levels associated with the different field names in the expression
            FindFieldTypesAndLevels(ExpressionString);
        }

        /// <summary>
        /// Adds entries to the FieldRefs dictionary
        /// </summary>
        /// <param name="name"></param>
        /// <param name="data_type"></param>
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
        
        /// <summary>
        /// Infers all the field types for every
        /// field name in the expression and finds all
        /// levels associated with every categorical field
        /// </summary>
        /// <param name="ExpressionString"></param>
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
                // ready to go into FieldRefs and boolean dictionary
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
                string temp_string = (expression as UnaryExpression).Expression.ToString();
                if (!double.TryParse(temp_string, out double _))
                {
                    string UnaryExpressionString = (expression as UnaryExpression).Expression.ToString().Trim('[', ']');
                    if ((expression as UnaryExpression).Expression.GetType() == typeof(Identifier))
                        AddBooleanToDictionary(UnaryExpressionString, NegationEnum.negated);
                    FindFieldTypesAndLevels(UnaryExpressionString);
                }                
            }

            // check if it's a function
            else if (expression_type == typeof(Function))
            {
                List<LogicalExpression> parameters = (expression as Function).Expressions.ToList();

                if ((expression as Function).Identifier.ToString().Trim('[', ']') == "if")
                {
                    // if it's an if function with a stand-alone identifier as the subject,
                    // we know it's a boolean
                    if (parameters[0].GetType() == typeof(Identifier))
                    {
                        AddToFieldRefs(parameters[0].ToString().Trim('[', ']'), DataType.boolean);
                        parameters.Remove(parameters[0]);
                    }
                }

                foreach (LogicalExpression param in parameters)
                    FindFieldTypesAndLevels(param.ToString());
            }

            // check if it's a binary expression
            else if (expression_type == typeof(BinaryExpression))
            {
                LogicalExpression LeftExp = (expression as BinaryExpression).LeftExpression;
                LogicalExpression RightExp = (expression as BinaryExpression).RightExpression;
                Type LeftExpType = LeftExp.GetType();
                Type RightExpType = RightExp.GetType();
                string expression_operator = (expression as BinaryExpression).Type.ToString().Trim();

                bool should_go_into_dictionary = false;
                bool is_algebraic_expression = false;
                bool is_complicated_numeric_comparison = false;

                bool operator_is_numeric_comparison = expression_operator == "Greater" || expression_operator == "GreaterOrEqual" || expression_operator == "Lesser" || expression_operator == "LesserOrEqual";
                bool operator_is_equality_comparison = expression_operator == "Equal" || expression_operator == "NotEqual";
                bool operator_is_boolean = expression_operator == "And" || expression_operator == "Or";
                bool operator_is_algebraic = expression_operator == "Plus" || expression_operator == "Minus" || expression_operator == "Times" || expression_operator == "Div";
                bool right_is_value = RightExpType == typeof(ValueExpression) || (RightExpType == typeof(UnaryExpression) && double.TryParse((RightExp as UnaryExpression).Expression.ToString(), out double _));
                bool left_is_value = LeftExpType == typeof(ValueExpression) || (LeftExpType == typeof(UnaryExpression) && double.TryParse((LeftExp as UnaryExpression).Expression.ToString(), out double _));
                bool both_are_identifiers = LeftExpType == typeof(Identifier) && RightExpType == typeof(Identifier) && FieldRefs.ContainsKey(LeftExp.ToString().Trim('[', ']')) && FieldRefs.ContainsKey(RightExp.ToString().Trim('[', ']'));
                bool both_are_values = right_is_value && left_is_value;
                bool identifier_and_value = LeftExpType == typeof(Identifier) && right_is_value || left_is_value && RightExpType == typeof(Identifier);

                if (!operator_is_boolean)
                {
                    if (operator_is_algebraic) is_algebraic_expression = true;
                    else if (identifier_and_value || both_are_identifiers) should_go_into_dictionary = true;
                    else if (both_are_values) SubExpressions.Add(expression.ToString());
                    else if (operator_is_numeric_comparison) is_complicated_numeric_comparison = true;
                }

                // a complicated numeric comparison is anything that can't have an interval created to represent it
                // i.e. "if (num1 > 5, num2, num3) + num4 > Asin(num5)"
                if (is_complicated_numeric_comparison)
                {
                    SubExpressions.Add(expression.ToString());

                    MRNumericExpression tempexp1 = new MRNumericExpression(LeftExp.ToString());
                    MRNumericExpression tempexp2 = new MRNumericExpression(RightExp.ToString());
                    tempexp1.FindFieldTypesAndLevels(LeftExp.ToString());
                    tempexp2.FindFieldTypesAndLevels(RightExp.ToString());

                    foreach (KeyValuePair<string, DataType?> entry in tempexp1.FieldRefs)
                        FieldRefs[entry.Key] = entry.Value;

                    foreach (KeyValuePair<string, DataType?> entry in tempexp2.FieldRefs)
                        FieldRefs[entry.Key] = entry.Value;
                }

                // this is the case where the expression looks something like "a + b" or "a/b", etc.
                else if (is_algebraic_expression && both_are_identifiers)
                {
                    SubExpressions.Add(expression.ToString());
                    AddToFieldRefs(LeftExp.ToString().Trim('[', ']'), DataType.numeric);
                    AddToFieldRefs(RightExp.ToString().Trim('[', ']'), DataType.numeric);
                }

                // it's ready to go into a dictionary if it's something like "a > b" or "a == 'A'", etc.
                else if (should_go_into_dictionary)
                {
                    SubExpressions.Add(expression.ToString());
                    string IdentifierString;
                    string ValueString;

                    // this finds which side is an identifier and which is a value 
                    // if they're both identifiers, the strings will be switched below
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

                    if (operator_is_equality_comparison)
                    {
                        data_type = DataType.categorical;
                        AddCategoricalToDictionary(IdentifierString, (expression_operator == "Equal" && !both_are_identifiers, ValueString));
                        if (both_are_identifiers) AddCategoricalToDictionary(ValueString, (expression_operator == "Equal" && !both_are_identifiers, IdentifierString));
                    }
                    else if (operator_is_numeric_comparison)
                    {
                        data_type = DataType.numeric;
                        AddNumericToDictionary(IdentifierString, expression_operator, ValueString, IdentifierString == LeftExp.ToString().Trim('[', ']'));
                        if (both_are_identifiers) AddNumericToDictionary(ValueString, expression_operator, IdentifierString, ValueString == LeftExp.ToString().Trim('[', ']'));
                    }

                    AddToFieldRefs(IdentifierString, data_type);
                    if (both_are_identifiers) AddToFieldRefs(ValueString, data_type);
                }

                else if (!both_are_values)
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

                // if the key is not on the left side, switch the operator so that it can be treated as if it is
                // i.e. "1 < b" will actually be treated as "b > 1"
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

                // fill in the appropriate values for the interval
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

        /// <summary>
        /// Check that all field names were assigned a field type and throw an exception if any weren't
        /// </summary>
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

    /// <summary>
    /// stores an expression that will return a boolean (i.e. "param == 'A'")
    /// </summary>
    public class MRBooleanExpression : MRExpression
    {
        public MRBooleanExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString, DataType.boolean);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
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
    }

    /// <summary>
    /// stores an expression that will return a categorical (i.e. "if (bool1, "a", "b")"
    /// </summary>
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

    /// <summary>
    /// stores an expression that will return a number (i.e. "a + b")
    /// </summary>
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
