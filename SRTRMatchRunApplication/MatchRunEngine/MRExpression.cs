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
        public HashSet<string> FieldNames { get; protected set; }

        protected virtual void FindLevels(string expression) { }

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
            foreach (string param in FieldNames)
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
                    key = string.Join(MRFunction.delimiter, new string[] { param, "_aggr_", Donor?.id});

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
                Parameters.Add(expression.ToString().Replace("!","").Trim(trim));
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
            FieldNames = new HashSet<string>();
            SubExpressions = new HashSet<string>();

            FindFieldNames();

            if (!IsGeneric)
            {
                // make sure the expression is logical for MRBooleanExpression 
                // or numeric for MRNumericExpression
                CheckForCorrectType(!IsBoolean, ExpressionString);
            }

            if (IsBoolean || IsGeneric)
            {
                // find the levels associated with the different field names in the expression
                FindLevels(ExpressionString);
            }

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
                FieldNames = visitor.Parameters;
            }
        }
    }

    /// <summary>
    /// to be used when you don't know if the return type will be numeric or boolean
    /// </summary>
    public class MRGenericExpression : MRExpression
    {
        public Dictionary<string, NegationEnum> BooleanPairs { get; protected set; }
        public Dictionary<string, HashSet<string>> CategoricalPairs { get; protected set; }
        public Dictionary<string, Interval> NumericPairs { get; protected set; }

        public MRGenericExpression(string ExpressionString)
        {
            CategoricalPairs = new Dictionary<string, HashSet<string>>();
            DeclareProperties(ExpressionString, false, true);
        }

        public object Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , Dictionary<string, IField> Fields
                               , List<DataClasses.CandidateClass> GroupForSorting
                               , ref HashSet<string> CandsWithNulls)
        {
            return evaluate<object>(Donor, Candidate, Fields, GroupForSorting, ref CandsWithNulls);
        }

        protected override void FindLevels(string expression)
        {
            Expression saveParserExpression = ParserExpression;
            ParserExpression = new Expression(expression.ToString());
            object expResult = evaluate<object>(null, null, null, true);
            ParserExpression = saveParserExpression;

            // if it's boolean, use MRBooleanExpression to find the levels
            // (if it's not boolean, there won't be levels to find - i.e., the derived field: "pi, 3.14159"
            if (expResult is bool)
            {
                MRBooleanExpression boolExp = new MRBooleanExpression(expression.ToString());
                BooleanPairs = boolExp.BooleanPairs;
                CategoricalPairs = boolExp.CategoricalPairs;
                NumericPairs = boolExp.NumericPairs;
                SubExpressions = boolExp.SubExpressions;
            }
        }
    }

    /// <summary>
    /// to be used when the expression in question will return a boolean
    /// </summary>
    public class MRBooleanExpression : MRExpression, IEquatable<MRBooleanExpression>
    {
        public Dictionary<string, NegationEnum> BooleanPairs { get; protected set; }
        public Dictionary<string, HashSet<string>> CategoricalPairs { get; protected set; }
        public Dictionary<string, Interval> NumericPairs { get; protected set; }
        private HashSet<MRBooleanExpression> ExpressionsSplitByOrs { get; set; }

        public MRBooleanExpression(string ExpressionString)
        {
            BooleanPairs = new Dictionary<string, NegationEnum>();
            CategoricalPairs = new Dictionary<string, HashSet<string>>();
            NumericPairs = new Dictionary<string, Interval>();
            ExpressionsSplitByOrs = new HashSet<MRBooleanExpression>();
            DeclareProperties(ExpressionString, true);

            // negated stand-alone booleans are found in the ParameterExtractionVisitor class,
            // which doesn't have access to MRExpression properties, so the negated booleans are
            // found by taking all the field names that don't show up in the keys of any of the
            // dictionaries at the end of the DeclareProperties call and putting them in BooleanPairs
            List<string> all_keys = BooleanPairs.Keys.Concat(CategoricalPairs.Keys.Concat(NumericPairs.Keys)).ToList();
            List<string> field_names_not_covered = FieldNames.Except(all_keys).ToList();

            foreach (string name in field_names_not_covered)
            {
                BooleanPairs.Add(name, NegationEnum.negated);
            }

            SubExpressions.UnionWith(BooleanPairs.Keys);
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
        }

        public MRBooleanExpression(MRBooleanExpression existing_Expression) {
            CategoricalPairs = new Dictionary<string, HashSet<string>>(existing_Expression.CategoricalPairs);
            FieldNames = new HashSet<string>(existing_Expression.FieldNames);
            BooleanPairs = new Dictionary<string, NegationEnum>(existing_Expression.BooleanPairs);
            NumericPairs = new Dictionary<string, Interval>(existing_Expression.NumericPairs);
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
            return FieldNames.SetEquals(expression.FieldNames);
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
            {
                return false;
            }

            // checks that the two BooleanPairs have the same length
            if (BooleanPairs.Count != expression.BooleanPairs.Count)
            {
                return false;
            }

            // checks that the two CategoricalPairs have the same length
            if (CategoricalPairs.Count != expression.CategoricalPairs.Count)
            {
                return false;
            }

            // checks that the two NumericPairs have the same length
            if (NumericPairs.Count != expression.NumericPairs.Count)
            {
                return false;
            }

            List<string> bool_keys = BooleanPairs.Keys.ToList();

            // checks that the two BooleanPairs have the same keys
            // with the same values
            foreach (string key in bool_keys)
            {
                if (!expression.BooleanPairs.ContainsKey(key))
                {
                    return false;
                }
                if (!BooleanPairs[key].Equals(expression.BooleanPairs[key]))
                {
                    return false;
                }
            }

            List<string> cat_keys = CategoricalPairs.Keys.ToList();

            // checks that the two CategoricalPairs have the same keys
            // with the same values
            foreach (string key in cat_keys)
            {
                if (!expression.CategoricalPairs.ContainsKey(key))
                {
                    return false;
                }
                if (!CategoricalPairs[key].SetEquals(expression.CategoricalPairs[key]))
                {
                    return false;
                }
            }

            List<string> num_keys = NumericPairs.Keys.ToList();

            // checks that the two NumericPairs have the same keys
            // with the same values
            foreach (string key in num_keys)
            {
                if (!expression.NumericPairs.ContainsKey(key))
                {
                    return false;
                }
                if (!NumericPairs[key].IsEqual(expression.NumericPairs[key]))
                {
                    return false;
                }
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
            {
                return false;
            }

            return Equals(obj as MRBooleanExpression);
        }

        // returns hashcode for an MRBooleanExpression object - 
        // ignores original order in list/dictionary properties, just as the Equals method ignores it
        public override int GetHashCode()
        {
            return HashCodeForHashSet(FieldNames) ^ HashCodeForBoolDictionary(BooleanPairs) ^ HashCodeForCatDictionary(CategoricalPairs) ^ HashCodeForNumDictionary(NumericPairs);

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

            int HashCodeForCatDictionary(Dictionary<string, HashSet<string>> cat_pairs)
            {
                int hash = 17;
                List<string> keys = cat_pairs.Keys.ToList();
                keys.Sort();
                foreach (string key in keys)
                {
                    hash = hash * 31 + key.GetHashCode() + HashCodeForHashSet(cat_pairs[key]);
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
            reduced_holder.FieldNames.Remove(omited_field_name);
           

            return reduced_holder.IsEqual_WithValues(expression);
        }

        /// <summary>
        /// Finds all the levels associated with the field names in an expression,
        /// creating dictionaries with entries of the form {"field_name","level"} for
        /// categorical fields and dictionaries with entries of the form
        /// {"field_name","( min_value , max_value )"} for numeric fields with the
        /// default min/max values being -inf/inf
        /// </summary>
        /// <param name="expression"></param>
        protected override void FindLevels(string ExpressionString)
        {
            LogicalExpression expression = Expression.Compile(ExpressionString, false);

            string exp_string = expression.ToString();
            if (!exp_string.Contains(" and ") && !exp_string.Contains(" or ") && (exp_string.Contains('<') || exp_string.Contains('>') || exp_string.Contains('=')))
            {
                SubExpressions.Add(exp_string);
            }
            
            LogicalExpression LeftExp = null;
            LogicalExpression RightExp = null;
            object LeftExpResult = null;
            object RightExpResult = null;
            string exp_type = null;

            List<LogicalExpression> Expressions = CreateList();
            if (Expressions != null)
            {
                foreach (LogicalExpression expr in Expressions)
                {
                    exp_string = expr.ToString();
                    if (!exp_string.Contains(" and ") && !exp_string.Contains(" or ") && (exp_string.Contains('<') || exp_string.Contains('>') || exp_string.Contains('=')))
                    {
                        SubExpressions.Add(exp_string);
                    }
                }
            }
            
            string sub_exp_string = null;

            if (Expressions != null)
            {
                // find all the levels, if any, within each left/right expression and
                // if there are none, put the field names and levels into the appropriate dictionaries
                foreach (LogicalExpression exp in Expressions)
                {
                    sub_exp_string = exp.ToString().Trim('[', ']');
                    Expression saveParserExpression = ParserExpression;
                    ParserExpression = new Expression(exp.ToString());
                    object expResult = evaluate<object>(null, null, null, true);
                    ParserExpression = saveParserExpression;

                    if (expResult is bool)
                    {
                        // if it's not an identifier or value expressions, then it's got levels inside it
                        FindLevels(exp.ToString());
                    }
                    else
                    {
                        PutInDictionary();
                    }
                }
            }

            // Splits expression into its right and left subexpressions
            // and creates a list of those subexpressions
            List<LogicalExpression> CreateList()
            {
                Type ExpressionType = expression.GetType();
                // if ExpressionType is an identifier or value expression, then it's just something of
                // the form "donor_age" or "25", which cannot be turned into a binary expression
                if (ExpressionType == typeof(UnaryExpression))
                {
                    return null;
                }
                else if (ExpressionType != typeof(Identifier) && ExpressionType != typeof(ValueExpression) && ExpressionType != typeof(Function))
                {
                    LeftExp = ((BinaryExpression)expression).LeftExpression;
                    RightExp = ((BinaryExpression)expression).RightExpression;
                }
                else
                {
                    // there shouldn't be any lone identifiers or value expressions in an MRBooleanExpression
                    return null;
                }

                Expressions = new List<LogicalExpression>
                {
                    LeftExp
                    , RightExp
                };

                Expression saveParserExpression = ParserExpression;
                ParserExpression = new Expression(LeftExp.ToString());
                LeftExpResult = evaluate<object>(null, null, null, true);
                ParserExpression = saveParserExpression;

                saveParserExpression = ParserExpression;
                ParserExpression = new Expression(RightExp.ToString());
                RightExpResult = evaluate<object>(null, null, null, true);
                ParserExpression = saveParserExpression;

                exp_type = ((BinaryExpression)expression).Type.ToString().Trim();

                // check that if one side is boolean, both sides are
                // (like "1 < num1 && 2 > num2" as opposed to "1 < num1 < 2")
                if (((LeftExpResult is bool && !(RightExpResult is bool)) || (!(LeftExpResult is bool) && RightExpResult is bool)) && !(exp_type == "And" || exp_type == "Or"))
                {
                    throw new ArgumentException("Unexpected expression: " + expression.ToString());
                }

                return Expressions;
            }

            // Puts levels and their associated field names into dictionaries,
            // with just the string level for categorical fields and with a 
            // numerical range (as a string) for numeric fields
            void PutInDictionary()
            {
                if (exp_type == "And" || exp_type == "Or")
                {
                    if (!BooleanPairs.ContainsKey(sub_exp_string))
                        BooleanPairs.Add(sub_exp_string, NegationEnum.not_negated);
                    return;
                }

                bool RightExpIsNumeric = false;
                bool RightExpIsCategorical = false;

                string LeftExpKey = LeftExp.ToString();
                LeftExpKey = LeftExpKey.Replace("(", "");
                LeftExpKey = LeftExpKey.Replace(")", "");
                LeftExpKey = LeftExpKey.Replace("[", "");
                LeftExpKey = LeftExpKey.Replace("]", "");

                string rightexptostring = RightExp.ToString().Trim('[',']').Trim();
                // check if the right side is a number (as opposed to a level)
                // and check if it's something of the form "don_abo == cand_abo", which should be categorical
                if (!(RightExpResult is string) && !(FieldNames.Contains(rightexptostring) && (exp_type == "Equal" || exp_type == "NotEqual")))
                {
                    RightExpIsNumeric = true;
                }
                // else it's a level
                else
                {
                    RightExpIsCategorical = true;
                }

                if (RightExpIsNumeric)
                {
                    CreateInterval(LeftExpKey);
                    return;
                }
                else if (RightExpIsCategorical)
                {
                    if (CategoricalPairs.ContainsKey(LeftExpKey))
                    {
                        CategoricalPairs[LeftExpKey].Add(RightExp.ToString());
                    }
                    else
                    {
                        HashSet<string> Level = new HashSet<string>
                        {
                            RightExp.ToString()
                        };
                        CategoricalPairs.Add(LeftExpKey, Level);
                    }

                    if ((FieldNames.Contains(rightexptostring) || (exp_type == "Equal" || exp_type == "NotEqual")) && !rightexptostring.Contains("'"))
                    {
                        if (CategoricalPairs.ContainsKey(rightexptostring))
                        {
                            CategoricalPairs[rightexptostring].Add(LeftExp.ToString());
                        }
                        else
                        {
                            HashSet<string> Level = new HashSet<string>
                            {
                                LeftExp.ToString()
                            };
                            CategoricalPairs.Add(rightexptostring, Level);
                        }
                    }

                    return;
                }
                else
                {
                    // if it doesn't fit into either of those categories, then it's not an accepted expression (and shouldn't have made it to this part of the code)
                    throw new ArgumentException("Unexpected expression: " + expression.ToString());
                }

            }

            // Creates the range associated with a numeric field name and stores
            // the two of them together in the appropriate dictionary
            void CreateInterval(string LeftExpKey)
            {
                string RightExpString = RightExp.ToString();
                RightExpString = RightExpString.Replace("[", "");
                RightExpString = RightExpString.Replace("]", "");

                // check that the right side is either a number or a field name
                // this will allow expressions like "age < 5" or "cand_age < don_age"
                // but will throw an error for expressions like "age < 'A'"
                double right_value;
                if (!double.TryParse(RightExpString, out right_value) && !FieldNames.Contains(RightExpString))
                    throw new ArgumentException("unparsable value in expression: " + expression.ToString());

                bool is_parameter = false;
                if (!double.TryParse(RightExpString, out right_value))
                    is_parameter = true;

                if (NumericPairs.ContainsKey(LeftExpKey))
                {
                    Interval interval = NumericPairs[LeftExpKey];

                    // fill in the range appropriately
                    if (expression.ToString().Contains(">="))
                    {
                        interval.LeftType = Interval.EndTypeEnum.closed;
                        if (is_parameter) interval.Minimum = RightExpString;
                        else interval.Minimum = right_value;
                    }
                    else if (expression.ToString().Contains("<="))
                    {
                        interval.RightType = Interval.EndTypeEnum.closed;
                        if (is_parameter) interval.Maximum = RightExpString;
                        else interval.Maximum = right_value;
                    }
                    else if (expression.ToString().Contains(">"))
                    {
                        interval.LeftType = Interval.EndTypeEnum.open;
                        if (is_parameter) interval.Minimum = RightExpString;
                        else interval.Minimum = right_value;
                    }
                    else if (expression.ToString().Contains("<"))
                    {
                        interval.RightType = Interval.EndTypeEnum.open;
                        if (is_parameter) interval.Maximum = RightExpString;
                        else interval.Maximum = right_value;
                    }
                    else
                    {
                        throw new ArgumentException("Expected a numerical inequality: " + expression.ToString());
                    }

                    NumericPairs[LeftExpKey] = interval;
                }
                else
                {
                    Interval interval = new Interval();

                    if (expression.ToString().Contains(">="))
                    {
                        interval.LeftType = Interval.EndTypeEnum.closed;
                        if (is_parameter) interval.Minimum = RightExpString;
                        else interval.Minimum = right_value;
                        interval.Maximum = double.PositiveInfinity;
                        interval.RightType = Interval.EndTypeEnum.open;
                    }
                    else if (expression.ToString().Contains("<="))
                    {
                        interval.RightType = Interval.EndTypeEnum.closed;
                        if (is_parameter) interval.Maximum = RightExpString;
                        else interval.Maximum = right_value;
                        interval.Minimum = double.NegativeInfinity;
                        interval.LeftType = Interval.EndTypeEnum.open;
                    }
                    else if (expression.ToString().Contains(">"))
                    {
                        interval.LeftType = Interval.EndTypeEnum.open;
                        if (is_parameter) interval.Minimum = RightExpString;
                        else interval.Minimum = right_value;
                        interval.Maximum = double.PositiveInfinity;
                        interval.RightType = Interval.EndTypeEnum.open;
                    }
                    else if (expression.ToString().Contains("<"))
                    {
                        interval.RightType = Interval.EndTypeEnum.open;
                        if (is_parameter) interval.Maximum = RightExpString;
                        else interval.Maximum = right_value;
                        interval.Minimum = double.NegativeInfinity;
                        interval.LeftType = Interval.EndTypeEnum.open;
                    }
                    else
                    {
                        throw new ArgumentException("Expected a numerical inequality: " + expression.ToString());
                    }

                    NumericPairs.Add(LeftExpKey, interval);
                }

                if (is_parameter)
                {
                    string temp = LeftExpKey;
                    LeftExpKey = RightExpString;
                    RightExpString = temp;

                    if (NumericPairs.ContainsKey(LeftExpKey))
                    {
                        Interval interval = NumericPairs[LeftExpKey];

                        // fill in the range appropriately
                        if (expression.ToString().Contains(">=")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.RightType = Interval.EndTypeEnum.closed;
                            interval.Maximum = RightExpString;
                        }
                        else if (expression.ToString().Contains("<=")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.LeftType = Interval.EndTypeEnum.closed;
                            interval.Minimum = RightExpString;
                        }
                        else if (expression.ToString().Contains(">")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.RightType = Interval.EndTypeEnum.open;
                            interval.Maximum = RightExpString;
                        }
                        else if (expression.ToString().Contains("<")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.LeftType = Interval.EndTypeEnum.open;
                            interval.Minimum = RightExpString;
                        }
                        else
                        {
                            throw new ArgumentException("Expected a numerical inequality: " + expression.ToString());
                        }

                        NumericPairs[LeftExpKey] = interval;
                    }
                    else
                    {
                        Interval interval = new Interval();

                        if (expression.ToString().Contains(">=")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.RightType = Interval.EndTypeEnum.closed;
                            interval.Maximum = RightExpString;
                            interval.Minimum = double.NegativeInfinity;
                            interval.LeftType = Interval.EndTypeEnum.open;
                        }
                        else if (expression.ToString().Contains("<=")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.LeftType = Interval.EndTypeEnum.closed;
                            interval.Minimum = RightExpString;
                            interval.Maximum = double.PositiveInfinity;
                            interval.RightType = Interval.EndTypeEnum.open;
                        }
                        else if (expression.ToString().Contains(">")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.RightType = Interval.EndTypeEnum.open;
                            interval.Maximum = RightExpString;
                            interval.Minimum = double.NegativeInfinity;
                            interval.LeftType = Interval.EndTypeEnum.open;
                        }
                        else if (expression.ToString().Contains("<")) // do the opposite since we switched LeftExpKey and RightExpString
                        {
                            interval.LeftType = Interval.EndTypeEnum.open;
                            interval.Minimum = RightExpString;
                            interval.Maximum = double.PositiveInfinity;
                            interval.RightType = Interval.EndTypeEnum.open;
                        }
                        else
                        {
                            throw new ArgumentException("Expected a numerical inequality: " + expression.ToString());
                        }

                        NumericPairs.Add(LeftExpKey, interval);
                    }
                }
            }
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
                return ExpressionsSplitByOrs;
            }
            else
            {
                return ExpressionsSplitByOrs;
            }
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
            HashSet<MRBooleanExpression> new_expressions = new HashSet<MRBooleanExpression>();

            if (expressions.Count == 0)
            {
                string my_string = null;
                OrSplitter(expression, ref saved_expression, ref expressions, ref my_string);
            }
            else
            {
                HashSet<MRBooleanExpression> old_expressions = expressions;
                new_expressions = new HashSet<MRBooleanExpression>();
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

            // if it has no subexpressions, 
            // then we don't need to keep splitting it,
            // so we can just add it to expressions and quit there
            if (!HasSubExpressions(log_exp))
            {
                expressions.Add(new MRBooleanExpression(log_exp.ToString()));
                return;
            }

            // if it doesn't contain any or's
            // we can add it to expressions and stop
            if (!log_exp.ToString().ToLower().Contains(" or ") && (old_mathematical_type == null || old_mathematical_type == "or"))
            {
                string mr_exp_string = null;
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
                    expressions.Add(left_exp_mrexpression);
                    OrSplitter(right_exp_mrexpression, ref saved_expression, ref expressions, ref old_mathematical_type);
                    return;
                }
                else
                {
                    already_added_right = true;
                    expressions.Add(right_exp_mrexpression);
                    OrSplitter(left_exp_mrexpression, ref saved_expression, ref expressions, ref old_mathematical_type);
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
                {
                    return false;
                }

                MRBooleanExpression new_exp = new MRBooleanExpression(exp.ToString());
                string math_type = ((BinaryExpression)new_exp.ParserExpression.ParsedExpression).Type.ToString().Trim().ToLower();
                if (math_type != "or" && math_type != "and")
                {
                    return false;
                }
                return true;
            }

        }
    }

    /// <summary>
    /// to be used when the expression in question will return a numeric value
    /// </summary>
    public class MRNumericExpression : MRExpression
    {
        public MRNumericExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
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
