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
    public class MRExpression
    {
        public enum NegationEnum { negated, not_negated }
        /// <summary>
        /// <para> functional_relationship => there was a functional relationship in the expression (e.g. "num1 > num2") </para> 
        /// <para> not_equals => there was a categorical inequality comparison (e.g. "param1 != 'A'") </para>
        /// <para> nested_bool => there was a nested boolean expression (e.g. "not (bool1 || bool2)") </para>
        /// <para> complicated_numeric_comparison => there was a complicated numeric comparison (e.g. "num1 + 3 > 10") </para>
        /// <para> function => there was a function in the expression (e.g. "bool1 and if (bool2, bool3, bool4)") </para>
        /// </summary>
        public enum ValidationError { functional_relationship, not_equals, nested_bool, complicated_numeric_comparison, function }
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
        /// categorical, datetime, or numeric)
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
        /// <summary>
        /// a tuple that tells if the expression can be validated and if not, why
        /// </summary>
        public (bool can_be_validated, ValidationError? error_type) ValidationFlag { get; protected set; }
        public FieldCache _cache { get; set; }

        protected MRExpression() { }

        protected MRExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
        }

        // used internally to improve ReturnType() method
        protected object Evaluate(Donor Donor
                                , Candidate CandidateToEvaluate
                                , List<Candidate> Candidates
                                , Dictionary<string, IField> Fields
                                , bool CheckForCorrectType = false)
        {
            return evaluate<object>(Donor, CandidateToEvaluate, Candidates, Fields, CheckForCorrectType);
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        // used for SortClass to turn sort numbers into either MRDatetimeExpressions or MRNumericExpressions
        public static implicit operator MRExpression(string ExpressionString)
        {
            if (ReturnType(ExpressionString) == DataType.datetime)
                return new MRDatetimeExpression(ExpressionString);
            else return new MRNumericExpression(ExpressionString);
        }

        /// <summary>
        /// Evaluates a mathematical expression
        /// and returns the result as a boolean, categorical, datetime, or double
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="Donor">the donor in whose context a given expression is evaluated</param>
        /// <param name="CandidateToEvaluate">the candidate in whose context a given expression is evaluated</param>
        /// <param name="Candidates">all the candidates from the input data</param>
        /// <param name="Fields">all the fields used in the run</param>
        /// <param name="CheckForCorrectType">used internally for type inferences</param>
        /// <returns> Returns a boolean when called by an MRBooleanExpression object, 
        /// returns a string when called by an MRCategoricalExpression object, 
        /// returns a datetime when called by an MRDateTimeExpression object,
        /// and returns a double when called by an MRNumericExpression object </returns>
        protected T evaluate<T>(Donor Donor
                                , Candidate CandidateToEvaluate
                                , List<Candidate> Candidates
                                , Dictionary<string, IField> Fields
                                , bool CheckForCorrectType = false)
        {
            List<string> column_names = new List<string>();

            string parsed_string = ParserExpression?.ParsedExpression?.ToString();
            if (parsed_string != null && (parsed_string.Contains("datetime") || parsed_string.Contains("TimeSpanDays") || parsed_string.Contains("AddTimeSpan") || parsed_string.Contains("SubtractTimeSpan") || parsed_string.Contains("inlist") || parsed_string.Contains("from_dataset") || parsed_string.Contains("MatchRunProp")))
                ParserExpression.EvaluateFunction += NCalcExtensionFunctions;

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

                if (_cache != null && _cache.TryGetValue(current_field, CandidateToEvaluate?.Id, Donor?.Id, out object cache_result))
                {
                    ParserExpression.Parameters[param] = cache_result;
                }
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
                        ExpressionFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(LookupField)))
                    {
                        LookupField my_field = current_field as LookupField;
                        LookupFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(LookupMultipleField)))
                    {
                        LookupMultipleField my_field = current_field as LookupMultipleField;
                        LookupMultipleFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(HLACheckField)))
                    {
                        HLACheckField my_field = current_field as HLACheckField;
                        HLACheckFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(DonorOrgansField)))
                    {
                        DonorOrgansField my_field = current_field as DonorOrgansField;
                        DonorOrgansFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(AggrField)))
                    {
                        AggrField my_field = current_field as AggrField;
                        AggrFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(InSetField)))
                    {
                        InSetField my_field = current_field as InSetField;
                        InSetFieldEval(param, my_field);
                    }
                    else if (fieldtype.Equals(typeof(BoolArrayField)))
                    {
                        BoolArrayField my_field = current_field as BoolArrayField;
                        BoolArrayFieldEval(param, my_field);
                    }
                    else
                    {
                        throw new ArgumentException("Amibiguously defined field " + current_field.Name + " in the expression " + ParserExpression.ParsedExpression.ToString());
                    }

                    if (_cache != null && !fieldtype.Equals(typeof(AggrField)))
                    {
                        _cache.Add(current_field, CandidateToEvaluate?.Id, Donor?.Id, ParserExpression.Parameters[param]);
                    }
                }
                // log the resuls of the evaluation
                var evalresults = new { cand_id = CandidateToEvaluate?.Id, don_id = Donor?.Id, field = param, value = ParserExpression.Parameters[param] };
                Log.Debug("Parameter evaluation results {@evalresults}", evalresults);
            }

            Expression old_parser_expression = ParserExpression;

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
                            if ((CandidateToEvaluate != null) && (Donor != null))
                            {
                                CandidateToEvaluate.MatchRunResults[Donor.Id] = new Null_Data();
                            }
                        }

                        else
                        {
                            if (FieldRefs[entry.Key] == DataType.boolean) values_to_replace.Add(entry.Key, false);
                            else if (FieldRefs[entry.Key] == DataType.categorical) values_to_replace.Add(entry.Key, "");
                            else if (FieldRefs[entry.Key] == DataType.collection) values_to_replace.Add(entry.Key, new List<string>());
                            else if (FieldRefs[entry.Key] == DataType.datetime) values_to_replace.Add(entry.Key, null);
                            else values_to_replace.Add(entry.Key, double.NaN);
                        }
                    }
                }

                Dictionary<string, object> old_parameters = ParserExpression.Parameters;

                ParserExpression = new Expression(expression_string) { Parameters = old_parameters };
                
                if (expression_string != null && (expression_string.Contains("datetime") || expression_string.Contains("TimeSpanDays") || expression_string.Contains("AddTimeSpan") || expression_string.Contains("SubtractTimeSpan") || expression_string.Contains("inlist") || expression_string.Contains("from_dataset") || expression_string.Contains("MatchRunProp")))
                    ParserExpression.EvaluateFunction += NCalcExtensionFunctions;

                foreach (KeyValuePair<string, object> entry in values_to_replace)
                {
                    ParserExpression.Parameters[entry.Key] = values_to_replace[entry.Key];
                }
            }

            object result = ParserExpression.Evaluate();
            ParserExpression = old_parser_expression;

            // remove NCalcExtensionFunctions from expressions before returning so that
            // NCalc doesn't store these expression values indefinitely
            if (parsed_string != null && (parsed_string.Contains("datetime") || parsed_string.Contains("TimeSpanDays") || parsed_string.Contains("AddTimeSpan") || parsed_string.Contains("SubtractTimeSpan") || parsed_string.Contains("inlist") || parsed_string.Contains("from_dataset")))
                ParserExpression.EvaluateFunction -= NCalcExtensionFunctions;

            // this will catch type mismatches that shouldn't exist
            // e.g. an MRBooleanExpression trying to return a 1/0 instead of true/false
            // or an MRCategoricalExpression trying to return a char instead of a string
            // or an MRNumericExpression trying to return an int instead of a double
            if (typeof(T) == typeof(bool) && !(result is bool))
                return (T)(object)Convert.ToBoolean(result);
            if (typeof(T) == typeof(string) && !(result is string))
                return (T)(object)Convert.ToString(result);
            if (typeof(T) == typeof(DateTime) && !(result is DateTime))
                return (T)(object)Convert.ToDateTime(result);
            if (typeof(T) == typeof(double) && !(result is double))
                return (T)(object)Convert.ToDouble(result);

            return (T)result;

            // evaluate a derived field 
            // don't need to include collections in here because an ExpressionField will never be collection type - only LookupMultipleFields will return a collection type
            void ExpressionFieldEval(string param, ExpressionField my_field)
            {
                if (my_field.Expression is MRBooleanExpression)
                    ParserExpression.Parameters[param] = (my_field.Expression as MRBooleanExpression).Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache);
                else if (my_field.Expression is MRCategoricalExpression)
                    ParserExpression.Parameters[param] = (my_field.Expression as MRCategoricalExpression).Evaluate(Donor, CandidateToEvaluate, Candidates, Fields,  _cache);
                else if (my_field.Expression is MRDatetimeExpression)
                    ParserExpression.Parameters[param] = (my_field.Expression as MRDatetimeExpression).Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache);
                else ParserExpression.Parameters[param] = (my_field.Expression as MRNumericExpression).Evaluate(Donor, CandidateToEvaluate, Candidates, Fields,  _cache);
            }

            // evaluate a field with a table lookup
            void LookupFieldEval(string param, LookupField my_field)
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
                    result = NameExp.Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache);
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

            void LookupMultipleFieldEval(string param, LookupMultipleField my_field)
            {
                DataTable my_table = my_field.Table.Values;

                column_names = my_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
                column_names.Remove(my_field.Column);
                foreach (string field_name in my_field.Condition.CategoricalPairs.Keys)
                    column_names.Remove(field_name);

                List<string> column_correct_results = new List<string>();

                foreach (string name in column_names)
                {
                    MRCategoricalExpression NameExp = new MRCategoricalExpression(name);
                    column_correct_results.Add(NameExp.Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache));
                }

                List<DataRow> rows = new List<DataRow>();
                foreach (DataRow row in my_table.Rows)
                {
                    bool row_match = true;
                    for (int i = 0; i < column_names.Count; i++)
                    {
                        string name = column_names[i];
                        string result = column_correct_results[i];
                        if (row[name].ToString() != result)
                        {
                            row_match = false;
                            break;
                        }
                    }
                    if (row_match) rows.Add(row);
                }

                List<DataRow> final_rows = new List<DataRow>();
                foreach (DataRow row in rows)
                {                    
                    Expression expression = new Expression(my_field.Condition.ParserExpression.ParsedExpression.ToString());

                    foreach (string name in my_field.Condition.FieldRefs.Keys)
                    {
                        expression.Parameters[name] = row[name];
                    }

                    bool passes_condition = Convert.ToBoolean(expression.Evaluate());

                    if (passes_condition) final_rows.Add(row);
                }

                List<string> results = final_rows.AsEnumerable().Select(x => x[my_field.Column].ToString()).ToList();

                ParserExpression.Parameters[param] = results;
            }

            // evaluate a field that exists in one of the donor/candidate numeric/categorical dictionaries
            void InputFieldEval(string param, InputField my_field)
            {
                try
                {
                    if (my_field.Source == InputSource.candidate)
                    {
                        if (my_field.Type == DataType.boolean)
                        {
                            ParserExpression.Parameters[param] = CandidateToEvaluate.Dictionaries.BooleanValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.categorical)
                        {
                            ParserExpression.Parameters[param] = CandidateToEvaluate.Dictionaries.CategoricalValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.datetime)
                        {
                            ParserExpression.Parameters[param] = CandidateToEvaluate.Dictionaries.DatetimeValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.numeric)
                        {
                            ParserExpression.Parameters[param] = CandidateToEvaluate.Dictionaries.NumericValues[param];
                            return;
                        }
                        else throw new ArgumentException("Field was not given a value type: " + my_field.Name);
                    }
                    

                    if (my_field.Source == InputSource.donor)
                    {
                        if (my_field.Type == DataType.boolean)
                        {
                            ParserExpression.Parameters[param] = Donor.Dictionaries.BooleanValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.categorical)
                        {
                            ParserExpression.Parameters[param] = Donor.Dictionaries.CategoricalValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.datetime)
                        {
                            ParserExpression.Parameters[param] = Donor.Dictionaries.DatetimeValues[param];
                            return;
                        }
                        if (my_field.Type == DataType.numeric)
                        {
                            ParserExpression.Parameters[param] = Donor.Dictionaries.NumericValues[param];
                            return;
                        }
                        else throw new ArgumentException("Field was not given a value type: " + my_field.Name);
                    }
                }
                catch (KeyNotFoundException)
                {
                    if (my_field.Source == InputSource.candidate)
                    {
                        throw new KeyNotFoundException($"Value for {param} not found for candidate {CandidateToEvaluate.Id}");
                    }
                    else
                    {
                        throw new KeyNotFoundException($"Value for {param} not found for donor {Donor.Id}");
                    }
                }

                throw new ArgumentException("Field was not given an input source: " + my_field.Name);
            }

            // evaluate an HLACheck field
            void HLACheckFieldEval(string param, HLACheckField my_field)
            {
                ParserExpression.Parameters[param] = my_field.GetEquivalencies(Donor?.Id, CandidateToEvaluate?.Id);
                /*
                if (my_field.NumEquivalencies.ContainsKey((Donor?.Id, CandidateToEvaluate?.Id)))
                    ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.Id, CandidateToEvaluate?.Id)];
                else ParserExpression.Parameters[param] = my_field.NumEquivalencies[(Donor?.Id, "default")];
                */
            }

            void DonorOrgansFieldEval(string param, DonorOrgansField my_field)
            {
                ParserExpression.Parameters[param] = Donor?.Organs;
            }

            // evaluate a field that requires aggregation for calculation
            void AggrFieldEval(string param, AggrField my_field)
            {
                List<Candidate> internal_dataset = new List<Candidate>();

                if (my_field.From == FromType.match_candidates)
                    internal_dataset = Candidates.Where(x => x.MatchRunResults.ContainsKey(Donor.Id) && !(x.MatchRunResults[Donor.Id] is Screened) && !x.Transplanted).ToList();
                else if (my_field.From == FromType.tier_candidates)
                {
                    if (CandidateToEvaluate.MatchRunResults.ContainsKey(Donor.Id) && (CandidateToEvaluate.MatchRunResults[Donor.Id] is PotentialRecipient))
                    {
                        int tier_num = (CandidateToEvaluate.MatchRunResults[Donor.Id] as PotentialRecipient).Tier;
                        internal_dataset = Candidates.Where(x => x.MatchRunResults.ContainsKey(Donor.Id) && (x.MatchRunResults[Donor.Id] is PotentialRecipient) && (x.MatchRunResults[Donor.Id] as PotentialRecipient).Tier == tier_num).ToList();
                    }
                    else throw new ArgumentException("cannot use tier_candidates internal dataset outside of a SortNumber");
                }
                else // transplanted_candidates
                    internal_dataset = Candidates.Where(x => x.Transplanted).ToList();

                List<double> results = new List<double>();

                foreach (Candidate cand in internal_dataset)
                    if (my_field.Where.Evaluate(Donor, CandidateToEvaluate, new List<Candidate> { cand }, Fields, _cache))
                        results.Add(my_field.Expression.Evaluate(Donor, CandidateToEvaluate, new List<Candidate> { cand }, Fields, _cache));

                results.Sort();

                if (results.Count == 0)
                {
                    ParserExpression.Parameters[param] = 0;
                    return;
                }

                if (my_field.Type == AggrType.max)
                    ParserExpression.Parameters[param] = results.Max();
                else if (my_field.Type == AggrType.mean)
                    ParserExpression.Parameters[param] = results.Average();
                else if (my_field.Type == AggrType.median)
                    ParserExpression.Parameters[param] = results[Convert.ToInt32(Math.Ceiling(Convert.ToDouble(results.Count / 2)))]; // median will be defined as the lower of the two midpoints in a list with an even number of entries
                else if (my_field.Type == AggrType.min)
                    ParserExpression.Parameters[param] = results.Min();
                else if (my_field.Type == AggrType.sum)
                    ParserExpression.Parameters[param] = results.Sum();
                else throw new Exception("aggregate type not defined: " + my_field.Type.ToString());
            }

            void InSetFieldEval(string param, InSetField my_field)
            {
                MRCategoricalExpression key = new MRCategoricalExpression(my_field.KeyField);
                MRCategoricalExpression set = new MRCategoricalExpression(my_field.SetField);

                string key_result = key.Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache);
                string set_result = set.Evaluate(Donor, CandidateToEvaluate, Candidates, Fields, _cache);

                if (key_result == null) throw new ArgumentException("could not evaluate column in inset field table: " + my_field.KeyField);
                if (set_result == null) throw new ArgumentException("could not evaluate column in inset field table: " + my_field.SetField);

                ParserExpression.Parameters[param] = my_field.Lookup(key_result, set_result);
            }
            void BoolArrayFieldEval(string param, BoolArrayField my_field)
            {
                ParserExpression.Parameters[param] = my_field.Lookup(Donor.Id, CandidateToEvaluate.Id);
            }

            void NCalcExtensionFunctions(string name, FunctionArgs args)
            {
                if (name == "MatchRunProp")
                {
                    if (args.Parameters.Length != 1)
                        throw new ArgumentException("MatchRunProp() function requires exactly 1 argument (MatchRunProp('Tier'), MatchRunProp('OfferNumber'), or MatchRunProp('LastOfferNumber')): " + ParserExpression.ParsedExpression.ToString());

                    List<string> AllowedInputs = new List<string>
                    {
                        "'Tier'"
                        , "'OfferNumber'"
                        , "'LastOfferNumber'"
                        , "'Offered'"
                    };
                    string input = args.Parameters[0].ParsedExpression.ToString().Trim('[', ']');

                    if (!AllowedInputs.Contains(input))
                        throw new ArgumentException("MatchRunProp() function only accepts 'Tier', 'OfferNumber', 'LastOfferNumber', or 'Offered' as input: " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = 1;

                    else
                    {
                        IMRResult result = CandidateToEvaluate.MatchRunResults[Donor.Id];
                        if (input == AllowedInputs[0]) // 'Tier'
                        {
                            if (result is PotentialRecipient)
                            {
                                args.Result = (result as PotentialRecipient).Tier;
                            }
                            else
                            {
                                throw new ArgumentException("MatchRunProp() function can only be called for candidates who've been included in a match run: " + ParserExpression.ParsedExpression.ToString());
                            }
                        }
                        else if (input == AllowedInputs[1]) // 'OfferNumber'
                        {
                            if (result is PotentialRecipient)
                            {
                                args.Result = (result as PotentialRecipient).Rank;
                            }
                            else
                            {
                                throw new ArgumentException("MatchRunProp() function can only be called for candidates who've been included in a match run: " + ParserExpression.ParsedExpression.ToString());
                            }
                        }
                        else if (input == AllowedInputs[2]) // 'LastOfferNumber'
                        {
                            List<Candidate> candidates = Candidates.Where(x => x.MatchRunResults[Donor.Id] is PotentialRecipient && (x.MatchRunResults[Donor.Id] as PotentialRecipient).Offered).ToList();
                            if (candidates.Count > 0)
                            {
                                candidates = candidates.OrderBy(x => (x.MatchRunResults[Donor.Id] as PotentialRecipient).Rank).ToList();
                                args.Result = (candidates[^1].MatchRunResults[Donor.Id] as PotentialRecipient).Rank;
                            }
                            else
                            {
                                throw new ArgumentException("MatchRunProp() function can only be called for candidates who've been included in a match run: " + ParserExpression.ParsedExpression.ToString());
                            }
                        }
                        else
                        {
                            if (result is PotentialRecipient)
                            {
                                args.Result = (result as PotentialRecipient).Offered;
                            }
                            else
                            {
                                throw new ArgumentException("MatchRunProp() function can only be called for candidates who've been included in a match run: " + ParserExpression.ParsedExpression.ToString());
                            }
                        }
                    }
                }
                if (name == "from_dataset")
                {
                    if (args.Parameters.Length != 1)
                        throw new ArgumentException("from_dataset() function requires exactly 1 argument (from_dataset(field_name)): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = 1;

                    else
                    {
                        MRNumericExpression expression = new MRNumericExpression(args.Parameters[0].ParsedExpression.ToString());
                        args.Result = expression.Evaluate(Donor, Candidates[0], null, Fields, _cache);
                    }
                }

                if (name == "inlist")
                {
                    if (args.Parameters.Length != 2)
                        throw new ArgumentException("inlist() function requires exactly 2 arguments (inlist(value, list)): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = true;

                    else
                    {
                        string first_arg = args.Parameters[0].ParsedExpression.ToString().Trim('[','\'', ']');
                        string first_value = string.Empty;
                        if (FieldRefs.ContainsKey(first_arg)) // first argument is a field name
                        {
                            if (ParserExpression.Parameters.ContainsKey(first_arg) && ParserExpression.Parameters[first_arg] != null)
                            {
                                first_value = ParserExpression.Parameters[first_arg].ToString();
                            }
                        }
                        else first_value = first_arg; // first argument is literal

                        string second_arg = args.Parameters[1].ParsedExpression.ToString().Trim('[', ']');
                        List<string> second_value = new List<string>();
                        if (FieldRefs.ContainsKey(second_arg))
                        {
                            if (ParserExpression.Parameters.ContainsKey(second_arg) && ParserExpression.Parameters[second_arg] != null)
                            {
                                second_value = ParserExpression.Parameters[second_arg] as List<string>;
                            }
                        }
                        else throw new ArgumentException("the second argument for inlist() must be a field name: " + ParserExpression.ParsedExpression.ToString());

                        args.Result = second_value.Contains(first_value);
                    }
                }

                if (name == "datetime")
                {
                    if (args.Parameters.Length != 1 && args.Parameters.Length != 3 && args.Parameters.Length != 6)
                        throw new ArgumentException("datetime() function requires 1, 3, or 6 arguments (datetime(field_name), datetime(year, month, day), or datetime(year, month, day, hour, minute, second)): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = new DateTime();

                    else if (args.Parameters.Length == 1) // datetime(field_name) format
                    {
                        string field_name = args.Parameters[0].ParsedExpression.ToString().Trim('[', ']');
                        if (FieldRefs.ContainsKey(field_name))
                        {
                            if (!ParserExpression.Parameters.ContainsKey(field_name) || ParserExpression.Parameters[field_name] == null)
                                args.Result = new DateTime(); // null gets converted to Datetime(0001, 1, 1)
                            else args.Result = ParserExpression.Parameters[field_name];
                        }
                        else throw new ArgumentException("when datetime() has only 1 argument, it needs to be a field name: " + ParserExpression.ParsedExpression.ToString());
                    }

                    else if (args.Parameters.Length == 3) // datetime(year, month, day) format
                    {
                        bool bool0 = int.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out int value0);
                        bool bool1 = int.TryParse(Convert.ToString(args.Parameters[1].Evaluate()), out int value1);
                        bool bool2 = int.TryParse(Convert.ToString(args.Parameters[2].Evaluate()), out int value2);

                        if (bool0 && bool1 && bool2)
                            args.Result = new DateTime(value0, value1, value2);
                        else throw new ArgumentException("when datetime() has 3 arguments, they all need to be integers in the form datetime(year, month, day): " + ParserExpression.ParsedExpression.ToString());
                    }

                    else if (args.Parameters.Length == 6) // datetime(year, month, day, hour, minute, second) format
                    {
                        bool bool0 = int.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out int value0);
                        bool bool1 = int.TryParse(Convert.ToString(args.Parameters[1].Evaluate()), out int value1);
                        bool bool2 = int.TryParse(Convert.ToString(args.Parameters[2].Evaluate()), out int value2);
                        bool bool3 = int.TryParse(Convert.ToString(args.Parameters[3].Evaluate()), out int value3);
                        bool bool4 = int.TryParse(Convert.ToString(args.Parameters[4].Evaluate()), out int value4);
                        bool bool5 = int.TryParse(Convert.ToString(args.Parameters[5].Evaluate()), out int value5);

                        if (bool0 && bool1 && bool2 && bool3 && bool4 && bool5)
                            args.Result = new DateTime(value0, value1, value2, value3, value4, value5);
                        else throw new ArgumentException("when datetime() has 6 arguments, they all need to be integers in the form datetime(year, month, day, hour, minute, second): " + ParserExpression.ParsedExpression.ToString());
                    }
                }

                if (name == "TimeSpanDays")
                {
                    if (args.Parameters.Length != 1 && args.Parameters.Length != 2)
                        throw new ArgumentException("TimeSpanDays() requires 1 or 2 arguments (TimeSpanDays(number_of_days) or TimeSpanDays(datetime(date1), datetime(date2))): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = 1;

                    else if (args.Parameters.Length == 1) // TimeSpanDays(number_of_days)
                    {
                        string field_name = args.Parameters[0].ParsedExpression.ToString().Trim('[', ']');
                        if (double.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out double result) || FieldRefs.ContainsKey(field_name))
                            args.Result = result;
                        else throw new ArgumentException("when TimeSpanDays() has 1 argument, it needs to be either a number or a field name: " + ParserExpression.ParsedExpression.ToString());
                    }

                    else if (args.Parameters.Length == 2) // TimeSpanDays(datetime(field1), datetime(field2))
                    {
                        LogicalExpression expression0 = args.Parameters[0].ParsedExpression;
                        LogicalExpression expression1 = args.Parameters[1].ParsedExpression;

                        bool bool0 = DateTime.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out DateTime datetime0) && expression0.GetType() == typeof(Function) && (expression0 as Function).Identifier.ToString().Trim('[', ']') == "datetime";
                        bool bool1 = DateTime.TryParse(Convert.ToString(args.Parameters[1].Evaluate()), out DateTime datetime1) && expression1.GetType() == typeof(Function) && (expression1 as Function).Identifier.ToString().Trim('[', ']') == "datetime";

                        if (bool0 && bool1)
                        {
                            if (datetime0 >= datetime1) args.Result = (datetime0 - datetime1).TotalDays;
                            else args.Result = (datetime1 - datetime0).TotalDays;
                        }
                        else throw new ArgumentException("when TimeSpanDays() has 2 arguments, they need to be datetimes in the form of TimeSpanDays(datetime(date1), datetime(date2)): " + ParserExpression.ParsedExpression.ToString());
                    }
                }

                if (name == "AddTimeSpan")
                {
                    if (args.Parameters.Length != 2)
                        throw new ArgumentException("AddTimeSpan() requires 2 arguments in the form (AddTimeSpan(datetime(), TimeSpanDays()): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = new DateTime();

                    else if (args.Parameters.Length == 2)
                    {
                        LogicalExpression expression0 = args.Parameters[0].ParsedExpression;
                        LogicalExpression expression1 = args.Parameters[1].ParsedExpression;

                        bool bool0 = DateTime.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out DateTime my_datetime) && expression0.GetType() == typeof(Function) && (expression0 as Function).Identifier.ToString().Trim('[', ']') == "datetime";
                        bool bool1 = double.TryParse(Convert.ToString(args.Parameters[1].Evaluate()), out double my_double) && expression1.GetType() == typeof(Function) && (expression1 as Function).Identifier.ToString().Trim('[', ']') == "TimeSpanDays";

                        if (bool0 && bool1) args.Result = (my_datetime).AddDays(my_double);
                        else throw new ArgumentException("AddTimeSpan() requires 2 arguments in the form (AddTimeSpan(datetime(), TimeSpanDays()): " + ParserExpression.ParsedExpression.ToString());
                    }
                }

                if (name == "SubtractTimeSpan")
                {
                    if (args.Parameters.Length != 2)
                        throw new ArgumentException("SubtractTimeSpan() requires 2 arguments in the form (SubtractTimeSpan(datetime(), TimeSpanDays()): " + ParserExpression.ParsedExpression.ToString());

                    if (CheckForCorrectType) args.Result = new DateTime();

                    else if (args.Parameters.Length == 2)
                    {
                        LogicalExpression expression0 = args.Parameters[0].ParsedExpression;
                        LogicalExpression expression1 = args.Parameters[1].ParsedExpression;

                        bool bool0 = DateTime.TryParse(Convert.ToString(args.Parameters[0].Evaluate()), out DateTime my_datetime) && expression0.GetType() == typeof(Function) && (expression0 as Function).Identifier.ToString().Trim('[', ']') == "datetime";
                        bool bool1 = double.TryParse(Convert.ToString(args.Parameters[1].Evaluate()), out double my_double) && expression1.GetType() == typeof(Function) && (expression1 as Function).Identifier.ToString().Trim('[', ']') == "TimeSpanDays";

                        if (bool0 && bool1) args.Result = (my_datetime).AddDays(-my_double);
                        else throw new ArgumentException("SubtractTimeSpan() requires 2 arguments in the form (SubtractTimeSpan(datetime(), TimeSpanDays()): " + ParserExpression.ParsedExpression.ToString());
                    }
                }
            }
        }

        /// <summary>
        /// returns the type of an expression string.
        /// cannot determine type of a stand-alone field name, like in the expressions "a" or "if (a, b, c)",
        /// and returns null in that situation
        /// </summary>
        /// <param name="ExpressionString"></param>
        /// <returns></returns>
        public static DataType? ReturnType(string ExpressionString)
        {
            LogicalExpression expression = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            expression.Accept(visitor);

            if (expression.GetType() == typeof(Identifier) || (expression.GetType() == typeof(Function) && (expression as Function).Identifier?.ToString().Trim('[', ']') == "from_dataset"))
                return null;

            if (expression.GetType() == typeof(Function) && (expression as Function).Identifier.ToString().Trim('[', ']') == "if")
            {
                List<LogicalExpression> parameters = (expression as Function).Expressions.ToList();
                LogicalExpression first_result = parameters[1];
                LogicalExpression second_result = parameters[2];

                if (first_result.GetType() == typeof(Identifier) && second_result.GetType() == typeof(Identifier))
                    return null;

                DataType? first_type = ReturnType(first_result.ToString());
                DataType? second_type = ReturnType(second_result.ToString());

                if (first_type == null && second_type != null) return second_type;
                if (first_type != null && second_type == null) return first_type;

                if (first_type != second_type) 
                    throw new ArgumentException("an if statement cannot return two different types: " + ExpressionString);

                return first_type;
            }

            MRExpression object_expression = new MRExpression(ExpressionString);
            object result = object_expression.Evaluate(null, null, null, null, true);

            if (result is bool) return DataType.boolean;
            else if (result is string) return DataType.categorical;
            else if (result is List<string>) return DataType.collection;
            else if (result is DateTime) return DataType.datetime;
            else if (double.TryParse(Convert.ToString(result), out double _)) return DataType.numeric;
            else return null;
        }

        // class adapted from https://www.codeproject.com/Articles/18880/State-of-the-Art-Expression-Evaluation
        // that allows the code to extract the undefined parameters from an NCalc expression
        private class ParameterExtractionVisitor : LogicalExpressionVisitor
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
        protected void DeclareProperties(string ExpressionString)
        {
            SubExpressions = new HashSet<string>();
            FieldRefs = new Dictionary<string, DataType?>();
            BooleanPairs = new Dictionary<string, NegationEnum>();
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            NumericPairs = new Dictionary<string, Interval>();
            ValidationFlag = (true, null);

            ParserExpression = new Expression(ExpressionString);
            // check if it follows NCalc expression syntax
            if (ParserExpression.HasErrors())
                throw new ArgumentException("Invalid syntax in mathematical expression: " + ExpressionString);

            // find the undefined parameters in the NCalc expression
            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);
            foreach (string param in visitor.Parameters)
            {
                ParserExpression.Parameters[param] = null;
                FieldRefs.Add(param, null);
            }

            if (this is MRBooleanExpression || this is MRCategoricalExpression || this is MRCollectionExpression || this is MRDatetimeExpression || this is MRNumericExpression) //!(this is MRObjectExpression))
            {
                // make sure the expression has the correct type
                DataType? inferred_type = ReturnType(ExpressionString);
                if (inferred_type != null)
                {
                    if (this is MRBooleanExpression && inferred_type != DataType.boolean)
                        throw new ArgumentException("Expected a logical expression and didn't get it: " + ExpressionString);
                    else if (this is MRCategoricalExpression && inferred_type != DataType.categorical)
                        throw new ArgumentException("Expected a categorical expression and didn't get it: " + ExpressionString);
                    else if (this is MRCollectionExpression && inferred_type != DataType.collection)
                        throw new ArgumentException("Expected a collection expression and didn't get it: " + ExpressionString);
                    else if (this is MRDatetimeExpression && inferred_type != DataType.datetime)
                        throw new ArgumentException("Expected a datetime expression and didn't get it: " + ExpressionString);
                    else if (this is MRNumericExpression && inferred_type != DataType.numeric)
                        throw new ArgumentException("Expected a numeric expression and didn't get it: " + ExpressionString);
                }

                // find the types and levels associated with the different field names in the expression
                FindFieldTypesAndLevels(ExpressionString);
            }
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
                else if (this is MRDatetimeExpression) AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.datetime);
                else if (this is MRCollectionExpression) AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.collection);
                else AddToFieldRefs(ExpressionString.Trim('[', ']'), DataType.categorical);
            }

            // a UnaryExpression should only show up if it's a negated stand-alone boolean
            else if (expression_type == typeof(UnaryExpression))
            {
                if ((expression as UnaryExpression).Expression.GetType() == typeof(BinaryExpression))
                    ValidationFlag = (false, ValidationError.nested_bool);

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
                ValidationFlag = (false, ValidationError.function);

                List<LogicalExpression> parameters = (expression as Function).Expressions.ToList();

                string function_identifier = (expression as Function).Identifier.ToString().Trim('[', ']');

                if (function_identifier == "datetime")
                    if (parameters.Count == 1)
                        AddToFieldRefs(parameters[0].ToString().Trim('[',']'), DataType.datetime);

                if (function_identifier == "if")
                {
                    MRBooleanExpression temp_exp = new MRBooleanExpression(parameters[0].ToString());
                    foreach (KeyValuePair<string, DataType?> entry in temp_exp.FieldRefs)
                        FieldRefs[entry.Key] = entry.Value;
                    foreach (KeyValuePair<string, NegationEnum> entry in temp_exp.BooleanPairs)
                        AddBooleanToDictionary(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, (bool, HashSet<string>)> entry in temp_exp.CategoricalPairs)
                        CombineCategoricalEntries(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, Interval> entry in temp_exp.NumericPairs)
                        CombineNumericEntries(entry.Key, entry.Value);

                    parameters.Remove(parameters[0]);
                }  
                
                if (function_identifier == "in")
                {
                    foreach (LogicalExpression param in parameters)
                    {
                        MRCategoricalExpression temp_exp = new MRCategoricalExpression(param.ToString());
                        foreach (KeyValuePair<string, DataType?> entry in temp_exp.FieldRefs)
                            FieldRefs[entry.Key] = entry.Value;
                        foreach (KeyValuePair<string, NegationEnum> entry in temp_exp.BooleanPairs)
                            AddBooleanToDictionary(entry.Key, entry.Value);
                        foreach (KeyValuePair<string, (bool, HashSet<string>)> entry in temp_exp.CategoricalPairs)
                            CombineCategoricalEntries(entry.Key, entry.Value);
                        foreach (KeyValuePair<string, Interval> entry in temp_exp.NumericPairs)
                            CombineNumericEntries(entry.Key, entry.Value);
                    }

                    if (FieldRefs.ContainsKey(parameters[0].ToString().Trim('[',']')))
                    {
                        string key = parameters[0].ToString().Trim('[', ']');
                        parameters.Remove(parameters[0]);

                        foreach (LogicalExpression param in parameters)
                            AddCategoricalToDictionary(key, true, (true, param.ToString().Trim('[', ']')));
                    }
                }

                if (function_identifier == "inlist")
                {
                    MRExpression temp_exp = new MRCategoricalExpression(parameters[0].ToString());
                    foreach (KeyValuePair<string, DataType?> entry in temp_exp.FieldRefs)
                        FieldRefs[entry.Key] = entry.Value;
                    foreach (KeyValuePair<string, NegationEnum> entry in temp_exp.BooleanPairs)
                        AddBooleanToDictionary(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, (bool, HashSet<string>)> entry in temp_exp.CategoricalPairs)
                        CombineCategoricalEntries(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, Interval> entry in temp_exp.NumericPairs)
                        CombineNumericEntries(entry.Key, entry.Value);

                    temp_exp = new MRCollectionExpression(parameters[1].ToString());
                    foreach (KeyValuePair<string, DataType?> entry in temp_exp.FieldRefs)
                        FieldRefs[entry.Key] = entry.Value;
                    foreach (KeyValuePair<string, NegationEnum> entry in temp_exp.BooleanPairs)
                        AddBooleanToDictionary(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, (bool, HashSet<string>)> entry in temp_exp.CategoricalPairs)
                        CombineCategoricalEntries(entry.Key, entry.Value);
                    foreach (KeyValuePair<string, Interval> entry in temp_exp.NumericPairs)
                        CombineNumericEntries(entry.Key, entry.Value);

                    if (FieldRefs.ContainsKey(parameters[0].ToString().Trim('[', ']')))
                    {
                        AddCategoricalToDictionary(parameters[0].ToString().Trim('[', ']'), true, (true, parameters[1].ToString().Trim('[', ']')));
                    }
                }

                if (function_identifier != "datetime" && function_identifier != "in" && function_identifier != "inlist")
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
                // e.g. "if (num1 > 5, num2, num3) + num4 > Asin(num5)"
                if (is_complicated_numeric_comparison)
                {
                    ValidationFlag = (false, ValidationError.complicated_numeric_comparison);

                    SubExpressions.Add(expression.ToString());

                    DataType? type1 = ReturnType(LeftExp.ToString());
                    DataType? type2 = ReturnType(RightExp.ToString());

                    MRExpression tempexp1;
                    MRExpression tempexp2;

                    if (type1 == DataType.datetime && type2 == DataType.datetime)
                    {
                        tempexp1 = new MRDatetimeExpression(LeftExp.ToString());
                        tempexp2 = new MRDatetimeExpression(RightExp.ToString());
                    }

                    else
                    {
                        tempexp1 = new MRNumericExpression(LeftExp.ToString());
                        tempexp2 = new MRNumericExpression(RightExp.ToString());
                    }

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
                    if (both_are_identifiers) ValidationFlag = (false, ValidationError.functional_relationship);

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
                        AddCategoricalToDictionary(IdentifierString, both_are_identifiers, (expression_operator == "Equal", ValueString));
                        if (both_are_identifiers) AddCategoricalToDictionary(ValueString, both_are_identifiers, (expression_operator == "Equal", IdentifierString));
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

            void AddCategoricalToDictionary(string key, bool functional_relationship, (bool, string) value)
            {
                bool new_needs_validation = true;

                if (!value.Item1)
                {
                    new_needs_validation = false;
                    ValidationFlag = (false, ValidationError.not_equals);
                }
                if (functional_relationship)
                {
                    new_needs_validation = false;
                    ValidationFlag = (false, ValidationError.functional_relationship);
                }

                if (!CategoricalPairs.ContainsKey(key))
                {
                    CategoricalPairs.Add(key, (new_needs_validation, new HashSet<string> { value.Item2 }));
                }
                else
                {
                    CategoricalPairs[key].levels.Add(value.Item2);
                    if (CategoricalPairs[key].needs_validation) CategoricalPairs[key] = (new_needs_validation, CategoricalPairs[key].levels);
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
                // e.g. "1 < b" will actually be treated as "b > 1"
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

            void CombineCategoricalEntries(string key, (bool, HashSet<string>) value)
            {
                if (!CategoricalPairs.ContainsKey(key))
                    CategoricalPairs.Add(key, value);
                else
                {
                    bool new_needs_validation = true;
                    if (!CategoricalPairs[key].needs_validation || !value.Item1) new_needs_validation = false;
                    HashSet<string> new_levels = new HashSet<string>(CategoricalPairs[key].levels.Union(value.Item2));
                    CategoricalPairs[key] = (new_needs_validation, new_levels);
                }
            }

            void CombineNumericEntries(string key, Interval interval)
            {
                if (!NumericPairs.ContainsKey(key))
                    NumericPairs.Add(key, interval);
                else
                {
                    List<Interval> intervals = new List<Interval> { NumericPairs[key], interval };
                    NumericPairs[key] = Interval.Intersect(intervals)[0];
                }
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
    /// stores an expression that will return a boolean (e.g. "param == 'A'")
    /// </summary>
    public class MRBooleanExpression : MRExpression, IEquatable<MRBooleanExpression>
    {
        private HashSet<MRBooleanExpression> ExpressionsSplitByOrs { get; set; }

        public MRBooleanExpression(string ExpressionString)
        {
            if (ExpressionString.Trim('[', ']', '(', ')').ToLower() == "true") ExpressionString = "true";
            else if (ExpressionString.Trim('[', ']', '(', ')').ToLower() == "false") ExpressionString = "false";
            ExpressionsSplitByOrs = new HashSet<MRBooleanExpression>();
            DeclareProperties(ExpressionString);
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
            CategoricalPairs = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>(existing_Expression.CategoricalPairs);
            FieldRefs = new Dictionary<string, DataType?>(existing_Expression.FieldRefs);
            BooleanPairs = new Dictionary<string, NegationEnum>(existing_Expression.BooleanPairs);
            NumericPairs = new Dictionary<string, Interval>(existing_Expression.NumericPairs);
        }

        public bool Evaluate(Donor Donor
                             , Candidate CandidateToEvaluate
                             , List<Candidate> Candidates
                             , Dictionary<string, IField> Fields
                             , FieldCache cache = null)
        {
            _cache = cache;
            var result = evaluate<bool>(Donor, CandidateToEvaluate, Candidates, Fields);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = CandidateToEvaluate?.Id, don_id = Donor?.Id, expression = ParserExpression.ParsedExpression.ToString(), result };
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
        private bool IsEqual_WithoutValues(MRBooleanExpression expression)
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
        private bool IsEqual_WithValues(MRBooleanExpression expression)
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
                if (!CategoricalPairs[key].levels.SetEquals(expression.CategoricalPairs[key].levels))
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
        // using prime numbers (17 and 31) as recommended here:
        // https://stackoverflow.com/questions/263400/what-is-the-best-algorithm-for-overriding-gethashcode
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

            return reduced_holder.Equals(expression);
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
                string saved_string = "";
                HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
                OrSplitter(this, ref expressions, ref saved_string);
                ExpressionsSplitByOrs = expressions;
            }
            return ExpressionsSplitByOrs;
        }

        /// <summary>
        /// Splits an expression on or's to create multiple expressions with no or's - 
        /// e.g. "bool1 and (bool2 || bool3)" would be split into "bool1 and bool2" and "bool1 and bool3"
        /// </summary>
        /// <param name="expression"></param>
        /// <param name="expressions"></param>
        /// <param name="saved_string"></param>
        private static void OrSplitter(MRBooleanExpression expression, ref HashSet<MRBooleanExpression> expressions, ref string saved_string)
        {
            // if it can't be validated, then the or splitter is unnecessary, so stop right away
            if (!expression.ValidationFlag.can_be_validated) return;

            LogicalExpression log_exp = Expression.Compile(expression.ParserExpression.ParsedExpression.ToString(), false);

            Type log_exp_type = log_exp.GetType();

            // check if the current expression cannot be split by or's further
            if (!CanBeSplit(log_exp))
            {
                string temp_string;
                if (saved_string == "") temp_string = log_exp.ToString();
                else temp_string = log_exp.ToString() + " and " + saved_string;

                LogicalExpression temp_exp = Expression.Compile(temp_string, false);

                // if the entire temp_exp (saved_string + current expression string) cannot be split, add it to the expressions hashset
                if (!CanBeSplit(temp_exp))
                {
                    expressions.Add(new MRBooleanExpression(temp_string));
                }
                // else reset the saved_string and split on the temp_string
                else
                {
                    saved_string = "";
                    OrSplitter(new MRBooleanExpression(temp_string), ref expressions, ref saved_string);
                }
            }

            // check if it's a binary expression
            else if (log_exp_type == typeof(BinaryExpression))
            {
                LogicalExpression left_exp = (log_exp as BinaryExpression).LeftExpression;
                LogicalExpression right_exp = (log_exp as BinaryExpression).RightExpression;

                string operator_type = (log_exp as BinaryExpression).Type.ToString();

                // if operator is "or", don't modify the saved_string and split both sides of the "or"
                if (operator_type == "Or")
                {
                    string temp_string = saved_string;
                    OrSplitter(new MRBooleanExpression(left_exp.ToString()), ref expressions, ref saved_string);
                    saved_string = temp_string;
                    OrSplitter(new MRBooleanExpression(right_exp.ToString()), ref expressions, ref saved_string);
                }
                // if operator is "and", keep track of the other side of the expression using saved_string and then finish splitting the expression
                else if (operator_type == "And")
                {
                    if (!CanBeSplit(left_exp))
                    {
                        if (saved_string == "") saved_string = left_exp.ToString();
                        else saved_string = left_exp.ToString() + " and " + saved_string;
                        OrSplitter(new MRBooleanExpression(right_exp.ToString()), ref expressions, ref saved_string);
                    }
                    else
                    {
                        if (saved_string == "") saved_string = "(" + right_exp.ToString() + ")";
                        else saved_string = "(" + right_exp.ToString() + ") and " + saved_string;
                        OrSplitter(new MRBooleanExpression(left_exp.ToString()), ref expressions, ref saved_string);
                    }
                }
            }

            // returns a boolean that says if an expression type is a stand-alone type - that is, an identifier ("param1"),
            // a value expression ("1"), or a function "Asin(1)"
            static bool IsStandAlone(Type type)
            {
                return type == typeof(Identifier) || type == typeof(ValueExpression) || type == typeof(Function);
            }

            // returns a boolean that says if an expression can be split further by or's. It cannot be split further
            // if it is a stand-alone expression, if it is a UnaryExpression with a stand-alone expression inside it,
            // or if it is an expression with no or's
            static bool CanBeSplit(LogicalExpression exp)
            {
                if (IsStandAlone(exp.GetType())) return false;

                if (exp.GetType() == typeof(UnaryExpression) && IsStandAlone((exp as UnaryExpression).Expression.GetType())) return false;

                if (!exp.ToString().Contains(" or ")) return false;

                return true;
            }
        }
    }

    /// <summary>
    /// stores an expression that will return a categorical (e.g. "if (bool1, "a", "b")"
    /// </summary>
    public class MRCategoricalExpression : MRExpression
    {
        public MRCategoricalExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRCategoricalExpression(string ExpressionString)
        {
            return new MRCategoricalExpression(ExpressionString);
        }

        public string Evaluate(Donor Donor
                               , Candidate CandidateToEvaluate
                               , List<Candidate> Candidates
                               , Dictionary<string, IField> Fields
                               , FieldCache cache = null)
        {
            _cache = cache;
            var result = evaluate<string>(Donor, CandidateToEvaluate, Candidates, Fields);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = CandidateToEvaluate?.Id, don_id = Donor?.Id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }
    /// <summary>
    /// stores an expression that will return a number (e.g. "a + b")
    /// </summary>
    public class MRNumericExpression : MRExpression
    {
        public MRNumericExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRNumericExpression(string ExpressionString)
        {
            return new MRNumericExpression(ExpressionString);
        }

        public double Evaluate(Donor Donor
                               , Candidate CandidateToEvaluate
                               , List<Candidate> Candidates
                               , Dictionary<string, IField> Fields
                               , FieldCache cache = null)
        {
            _cache = cache;
            var result = evaluate<double>(Donor, CandidateToEvaluate, Candidates, Fields);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = CandidateToEvaluate?.Id, don_id = Donor?.Id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }

    /// <summary>
    /// stores an expression that will return a datetime (e.g. "if (a, don_event_datetime, cand_event_datetime")
    /// </summary>
    public class MRDatetimeExpression : MRExpression
    {
        public MRDatetimeExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRDatetimeExpression(string ExpressionString)
        {
            return new MRDatetimeExpression(ExpressionString);
        }

        public DateTime Evaluate(Donor Donor
                               , Candidate CandidateToEvaluate
                               , List<Candidate> Candidates
                               , Dictionary<string, IField> Fields
                               , FieldCache cache = null)
        {
            _cache = cache;
            var result = evaluate<DateTime>(Donor, CandidateToEvaluate, Candidates, Fields);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = CandidateToEvaluate?.Id, don_id = Donor?.Id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }


    /// <summary>
    /// stores an expression that will return a list (e.g. pulling a list of results that meet certain conditions from a table)
    /// </summary>
    public class MRCollectionExpression : MRExpression
    {
        public MRCollectionExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
            CheckFieldTypes();
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRCollectionExpression(string ExpressionString)
        {
            return new MRCollectionExpression(ExpressionString);
        }

        public List<string> Evaluate(Donor Donor
                               , Candidate Candidate
                               , Dictionary<string, IField> Fields
                               , List<Candidate> GroupForSorting
                               , FieldCache cache = null)
        {
            _cache = cache;
            var result = evaluate<List<string>>(Donor, Candidate, GroupForSorting, Fields);
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                var debugresults = new { cand_id = Candidate?.Id, don_id = Donor?.Id, expression = ParserExpression.ParsedExpression.ToString(), result };
                Log.Debug("Evaluate expression results {@debugresults}", debugresults);
            }
            return result;
        }
    }
}
