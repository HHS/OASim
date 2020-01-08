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
        public HashSet<string> SubExpressions { get; protected set; }
        public Dictionary<string, ValueType?> FieldRefs { get; protected set; }
        public Dictionary<string, NegationEnum> BooleanPairs { get; protected set; }
        public Dictionary<string, (bool needs_validation, HashSet<string> levels)> CategoricalPairs { get; protected set; }
        public Dictionary<string, Interval> NumericPairs { get; protected set; }

        //protected virtual void FindLevels(string expression) { }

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
            string parser_string = null;
            string[] sub_exps = new string[SubExpressions.Count];
            Expression expression = null;

            // substitute new strings for each subexpression in the ParserExpression
            // so that "age < 100 && bloodtype == 'A'" becomes "subexpression_0 && subexpression_1"
            // where subexpression_0 = "age < 100" and subexpression_1 = "bloodtype == 'A'"
            if (SubExpressions.Count > 1 && ParserExpression != null && ParserExpression.ParsedExpression != null)
            {
                parser_string = ParserExpression.ParsedExpression.ToString();
                var saved_parser_string = parser_string;

                for (int i = 0; i < SubExpressions.Count; i++)
                {
                    sub_exps[i] = "subexpression_" + i;
                    parser_string = parser_string.Replace(SubExpressions.ElementAt(i), sub_exps[i]);
                }

                expression = new Expression(parser_string);

                for (int i = 0; i < sub_exps.Length; i++)
                {
                    MRBooleanExpression sub_exp = new MRBooleanExpression(SubExpressions.ElementAt(i));
                    expression.Parameters[sub_exps[i]] = sub_exp.Evaluate(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
                }

                if (sub_exps.Length > 0)
                {
                    return (T)expression.Evaluate();
                }
            }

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
                var fieldtype = current_field.GetType();
                var key = string.Join(MRFunction.delimiter, new string[] { param, Candidate?.id, Donor?.id });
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

            // if any parameters are null, set them to appropriate values
            foreach (KeyValuePair<string, object> param in ParserExpression.Parameters)
            {
                if (param.Value == null)
                {
                    if (typeof(T) != typeof(double))
                    {
                        if (ParserExpression.ParsedExpression.ToString().Contains("!="))
                        {
                            return (T)(object)true;
                        }
                        else
                        {
                            CandsWithNulls.Add(Candidate.id);
                            return (T)(object)false;
                        }
                    }
                    else
                    {
                        return (T)(object)double.NaN;
                    }
                }
            }
            /*
            // if a numeric expression has boolean parameters, 
            // that means that it's a derived field with errors that should return null
            bool has_boolean_param = false;
            foreach (KeyValuePair<string, object> my_param in ParserExpression.Parameters)
            {
                if (my_param.Value is bool)
                {
                    has_boolean_param = true;
                }
            }
            if (has_boolean_param)
            {
                object my_result = evaluate<object>(null, null, null, true);
                if (double.TryParse(Convert.ToString(my_result), out double n))
                {
                    if (n != 1 && n != 0) // to do: update this when boolean stuff is all implemented
                        return (T)(object)null;
                }
            }
            */
            if (typeof(T) == typeof(bool) && !(ParserExpression.Evaluate() is bool))
            {
                T result = (T)(object)Convert.ToBoolean(ParserExpression.Evaluate());
                return result;
            }
            if (typeof(T) == typeof(double) && !(ParserExpression.Evaluate() is double))
            {
                T result = (T)(object)Convert.ToDouble(ParserExpression.Evaluate());
                return result;
            }

            return (T)ParserExpression.Evaluate();

            // evaluate a derived field
            void ExpressionFieldEval(string param, ExpressionField my_field, ref HashSet<string> cands_with_nulls)
            {
                object Result = my_field.Expression.Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
                ParserExpression.Parameters[param] = Result;
            }

            // evaluate a field with a table lookup
            void LookupFieldEval(string param, LookupField my_field, ref HashSet<string> cands_with_nulls)
            {
                MRGenericExpression NameExp;
                object result;

                DataTable my_table = my_field.Table.Values;

                column_names = my_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
                column_names.Remove(param);

                // find the correct values for the given candidate/donor parameters
                List<object> EvaluatedRow = new List<object>();
                Type type;
                foreach (string name in column_names)
                {
                    NameExp = new MRGenericExpression(name);
                    result = NameExp.Evaluate(Donor, Candidate, Fields, GroupForSorting, ref cands_with_nulls);
                    if (result != null)
                        type = result.GetType();
                    else
                        throw new ArgumentException("could not evaluate column in table: " + name);
                    EvaluatedRow.Add(result.ToString().Trim(' ') as object);
                }

                // find where the corresponding row exists in the table
                DataRow FindRow;
                object[] RowArray = EvaluatedRow.ToArray();
                if (RowArray.Length == my_table.PrimaryKey.Length)
                {
                    FindRow = my_table.Rows.Find(RowArray);
                }
                else
                {
                    throw new ArgumentException("Could not find row in datatable corresponding to given data - perhaps a problem with the primary keys");
                }

                string TableResult;
                if (FindRow != null)
                {
                    TableResult = FindRow[param] as string;
                }
                else
                {
                    throw new ArgumentException("No row in table associated with given data");
                }
                ParserExpression.Parameters[param] = TableResult;
            }

            // evaluate a field that exists in one of the donor/candidate numeric/categorical dictionaries
            void InputFieldEval(string param, InputField my_field)
            {
                if (my_field.Type == InputField.InputType.cand_categorical)
                {
                    ParserExpression.Parameters[param] = Candidate.CategoricalValues[param];
                    return;
                }
                else if (my_field.Type == InputField.InputType.cand_numeric)
                {
                    ParserExpression.Parameters[param] = Candidate.NumericValues[param];
                    return;
                }
                else if (my_field.Type == InputField.InputType.don_categorical)
                {
                    ParserExpression.Parameters[param] = Donor.CategoricalValues[param];
                    return;
                }
                else if (my_field.Type == InputField.InputType.don_numeric)
                {
                    ParserExpression.Parameters[param] = Donor.NumericValues[param];
                    return;
                }
                else
                {
                    throw new ArgumentException("Field was not given an evaluation type: " + my_field.Name);
                }
            }

            void HLACheckFieldEval(string param, HLACheckField my_field)
            {
                //List<(string, string, string, string, string, string)> my_list = my_field.ResultOfJoin.Where(x => x.cand_id == Candidate?.id && x.don_id == Donor?.id).ToList();
                //ParserExpression.Parameters[param] = my_list.Count;
                var my_list_count = my_field.ResultOfJoin.Where(x => x.cand_id == Candidate?.id && x.don_id == Donor?.id).Count();
                ParserExpression.Parameters[param] = my_list_count;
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
        /// <param name="IsNumeric"></param>
        /// <param name="ExpressionString"></param>
        protected void CheckForCorrectType(bool IsNumeric
                                           , string ExpressionString)
        {
            object result = evaluate<object>(null, null, null, true);
            if (IsNumeric)
            {
                if (!double.TryParse(Convert.ToString(result), out double n))
                {
                    throw new ArgumentException("Expected a numeric expression and didn't get it: " + ExpressionString);
                }
            }
            else
            {
                // the second condition in the if statement below allows a stand-alone boolean to pass this test
                // since the stand-alone boolean will evaluate to 1
                if (!(result is bool) && !(Convert.ToInt32(result) == 1))
                {
                    throw new ArgumentException("Expected a logical expression and didn't get it: " + ExpressionString);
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
                //expression.Accept(this);
                char[] trim = { '(', '[', ']', ')' };
                Parameters.Add(expression.ToString().Replace("!", "").Trim(trim));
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

            /// <summary>
            /// Parses the given expression and returns a list of fields found in it
            /// </summary>
            public List<string> ReturnFields(string expression)
            {
                Expression ParserExpression = new Expression(expression);
                if (ParserExpression.HasErrors())
                {
                    throw new ArgumentException("Invalid syntax in mathematical expression: " + expression);
                }
                // find the undefined parameters in the NCalc expression
                LogicalExpression exp = Expression.Compile(expression, false);
                exp.Accept(this);

                return Parameters.ToList();
            }
        }

        /// <summary>
        /// Acts as the constructor for the two different MRExpression derived classes
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <param name="IsBoolean"></param>
        protected void DeclareProperties(string ExpressionString
                                        , bool IsBoolean = false
                                        , bool IsGeneric = false)
        {
            FieldRefs = new Dictionary<string, ValueType?>();
            SubExpressions = new HashSet<string>();

            FindFieldNames();

            if (!IsGeneric)
            {
                // make sure the expression is logical for MRBooleanExpression 
                // or numeric for MRNumericExpression
                CheckForCorrectType(!IsBoolean, ExpressionString);
            }

            //if (IsBoolean || IsGeneric)
            //{
            // find the levels associated with the different field names in the expression
            FindLevels(ExpressionString);
            Console.WriteLine();
            //}

            void FindFieldNames()
            {
                ParserExpression = new Expression(ExpressionString);
                // check if it follows NCalc expression syntax
                if (ParserExpression.HasErrors())
                {
                    throw new ArgumentException("Invalid syntax in mathematical expression: " + ExpressionString);
                }

                // find the undefined parameters in the NCalc expression
                LogicalExpression exp = Expression.Compile(ExpressionString, false);
                ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
                exp.Accept(visitor);
                foreach (string param in visitor.Parameters) FieldRefs.Add(param, null);
            }
        }

        protected void AddToFieldRefs(string name, ValueType? value_type)
        {
            if (FieldRefs.ContainsKey(name))
            {
                if (FieldRefs[name] != null && FieldRefs[name] != value_type)
                {
                    throw new Exception("field cannot be treated as two different types: " + name);
                }
                FieldRefs[name] = value_type;
            }
            else throw new Exception("expression not parsed correctly: " + ParserExpression?.ParsedExpression?.ToString());
        }

        protected void FindLevels(string ExpressionString)
        {
            LogicalExpression expression = Expression.Compile(ExpressionString, false);

            Type expression_type = expression.GetType();

            // check if it's a stand-alone field name
            if (expression_type == typeof(Identifier))
            {
                if (this is MRBooleanExpression)
                {
                    AddToFieldRefs(ExpressionString.Trim('[', ']'), ValueType.boolean);
                    AddBooleanToDictionary(ExpressionString.Trim('[',']'), NegationEnum.not_negated);
                }
                else if (this is MRNumericExpression) AddToFieldRefs(ExpressionString.Trim('[', ']'), ValueType.numeric);
            }

            // a UnaryExpression should only show up if it's a negated stand-alone boolean
            else if (expression_type == typeof(UnaryExpression))
            {
                string UnaryExpressionString = (expression as UnaryExpression).Expression.ToString().Trim('[', ']');
                AddToFieldRefs(UnaryExpressionString, ValueType.boolean);
                AddBooleanToDictionary(UnaryExpressionString, NegationEnum.negated);
            }

            else if (expression_type == typeof(Function))
            {
                List<LogicalExpression> parameters = (expression as Function).Expressions.ToList();

                if ((expression as Function).Identifier.ToString().Trim('[', ']') == "if")
                {
                    if (parameters[0].GetType() == typeof(Identifier))
                    {
                        AddToFieldRefs(parameters[0].ToString().Trim('[', ']'), ValueType.boolean);
                    }
                }

                foreach (LogicalExpression param in parameters)
                {
                    FindLevels(param.ToString());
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
                if (LeftExpType == typeof(Identifier) && RightExpType == typeof(ValueExpression) || LeftExpType == typeof(ValueExpression) && RightExpType == typeof(Identifier))
                {
                    should_go_into_dictionary = true;
                }
                if (LeftExpType == typeof(Identifier) && RightExpType == typeof(Identifier) && FieldRefs.ContainsKey(LeftExp.ToString().Trim('[', ']')) && FieldRefs.ContainsKey(RightExp.ToString().Trim('[', ']')) && expression_operator != "And" && expression_operator != "Or")
                {
                    should_go_into_dictionary = true;
                    both_are_identifiers = true;
                }

                if (should_go_into_dictionary)
                {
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

                    ValueType? value_type = null;

                    if (expression_operator == "Equal" || expression_operator == "NotEqual")
                    {
                        value_type = ValueType.categorical;
                        AddCategoricalToDictionary(IdentifierString, (expression_operator == "Equal", ValueString));
                        if (both_are_identifiers) AddCategoricalToDictionary(ValueString, (expression_operator == "Equal", IdentifierString));
                    }
                    else if (expression_operator == "Greater" || expression_operator == "GreaterOrEqual" || expression_operator == "Lesser" || expression_operator == "LesserOrEqual")
                    {
                        value_type = ValueType.numeric;
                        AddNumericToDictionary(IdentifierString, expression_operator, ValueString, IdentifierString == LeftExp.ToString().Trim('[', ']'));
                        if (both_are_identifiers) AddNumericToDictionary(ValueString, expression_operator, IdentifierString, ValueString == LeftExp.ToString().Trim('[', ']'));
                    }

                    AddToFieldRefs(IdentifierString, value_type);
                    if (both_are_identifiers) AddToFieldRefs(ValueString, value_type);
                }

                else
                {
                    FindLevels(LeftExp.ToString());
                    FindLevels(RightExp.ToString());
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
    }

    /// <summary>
    /// to be used when you don't know if the return type will be numeric or boolean
    /// </summary>
    public class MRGenericExpression : MRExpression
    {
        public MRGenericExpression(string ExpressionString)
        {
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            DeclareProperties(ExpressionString, false, true);

            if (FieldRefs.ContainsValue(null))
            {
                string UndefinedFields = "";
                foreach (KeyValuePair<string, ValueType?> element in FieldRefs)
                {
                    if (element.Value == null) UndefinedFields += element.Key + ", ";
                }
                UndefinedFields = UndefinedFields.Remove(UndefinedFields.Length - 2);
                throw new Exception("type could not be identified for field(s): " + UndefinedFields);
            }
        }

        public object Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , Dictionary<string, IField> Fields
                               , List<DataClasses.CandidateClass> GroupForSorting
                               , ref HashSet<string> CandsWithNulls)
        {
            return evaluate<object>(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
        }
    }

    public class MRBooleanExpression : MRExpression
    {
        public MRBooleanExpression(string ExpressionString)
        {
            BooleanPairs = new Dictionary<string, NegationEnum>();
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            NumericPairs = new Dictionary<string, Interval>();
            DeclareProperties(ExpressionString, true);

            // negated stand-alone booleans are found in the ParameterExtractionVisitor class,
            // which doesn't have access to MRExpression properties, so the negated booleans are
            // found by taking all the field names that don't show up in the keys of any of the
            // dictionaries at the end of the DeclareProperties call and putting them in BooleanPairs
            List<string> all_keys = BooleanPairs.Keys.Concat(CategoricalPairs.Keys.Concat(NumericPairs.Keys)).ToList();
            List<string> field_names_not_covered = FieldRefs.Keys.Except(all_keys).ToList();

            foreach (string name in field_names_not_covered)
            {
                BooleanPairs.Add(name, NegationEnum.negated);
                //AddToFieldRefs(name, ValueType.boolean);
            }

            SubExpressions.UnionWith(BooleanPairs.Keys);

            if (FieldRefs.ContainsValue(null))
            {
                string UndefinedFields = "";
                foreach (KeyValuePair<string, ValueType?> element in FieldRefs)
                {
                    if (element.Value == null) UndefinedFields += element.Key + ", ";
                }
                UndefinedFields = UndefinedFields.Remove(UndefinedFields.Length - 2);
                throw new Exception("type could not be identified for field(s): " + UndefinedFields);
            }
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

    public class MRNumericExpression : MRExpression
    {
        public MRNumericExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
            if (FieldRefs.ContainsValue(null))
            {
                string UndefinedFields = "";
                foreach (KeyValuePair<string, ValueType?> element in FieldRefs)
                {
                    if (element.Value == null) UndefinedFields += element.Key + ", ";
                }
                UndefinedFields = UndefinedFields.Remove(UndefinedFields.Length - 2);
                throw new Exception("type could not be identified for field(s): " + UndefinedFields);
            }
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
