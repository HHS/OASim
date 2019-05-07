using System;
using NCalc;
using NCalc.Domain;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Data;
using GenericParsing;

namespace MatchRunEngine
{
    /// <summary>
    /// Holds math expressions, finds undefined arguments,
    /// and supplies a member function Calculate() to
    /// evaluate the expression
    /// </summary>
    public abstract class MRExpression
    {
        public Expression ParserExpression { get; set; }
        //public object ParserExpression { get; set; }
        public DataTable Table { get; set; }
        public HashSet<string> FieldNames { get; protected set; }

        protected virtual void FindLevels(LogicalExpression Expression) { }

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
                                , List<Field> fields
                                //, Dictionary<string, string> DerivedFields = null
                                //, Dictionary<string, DataTable> Tables = null
                                //, List<string> ColumnNames = null
                                , bool CheckForCorrectType = false)
        {
            List<string> column_names = new List<string>();

            foreach (string param in FieldNames)
            {
                // fill in all values with a 1 just to find what return type it has (bool or numeric)
                if (CheckForCorrectType)
                {
                    ParserExpression.Parameters[param] = 1;
                    continue;
                }

                Field current_field = fields.Single(x => x.FieldName == param);

                if (current_field.EvalMethod == Field.EvalMethodEnum.derived)
                {
                    object Result = current_field.Expression.Evaluate(Donor, Candidate, fields);//, DerivedFields, Tables);
                    ParserExpression.Parameters[param] = Result;
                }
                else if (current_field.EvalMethod == Field.EvalMethodEnum.table)
                {
                    MRGenericExpression NameExp;
                    object result;

                    if (column_names == null)
                    {
                        column_names = current_field.Expression.Table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
                        column_names.Remove(param);
                    }
                        
                    // find the correct values for the given candidate/donor parameters
                    List<object> EvaluatedRow = new List<object>();
                    foreach (string name in column_names)
                    {
                        NameExp = new MRGenericExpression(name);
                        result = NameExp.Evaluate(Donor, Candidate, fields);//, DerivedFields, Tables, ColumnNames);
                        EvaluatedRow.Add(result.ToString().Trim(' ') as object);
                    }

                    // find where the corresponding row exists in the table
                    object[] RowArray = EvaluatedRow.ToArray();
                    DataRow FindRow = current_field.Expression.Table.Rows.Find(RowArray);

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
                else if (current_field.EvalMethod == Field.EvalMethodEnum.direct)
                {
                    if (Donor.NumericValues != null && Donor.NumericValues.ContainsKey(param))
                    {
                        ParserExpression.Parameters[param] = Donor.NumericValues[param];
                        continue;
                    }
                    else if (Donor.CategoricalValues != null && Donor.CategoricalValues.ContainsKey(param))
                    {
                        ParserExpression.Parameters[param] = Donor.CategoricalValues[param];
                        continue;
                    }
                    else if (Candidate.NumericValues != null && Candidate.NumericValues.ContainsKey(param))
                    {
                        ParserExpression.Parameters[param] = Candidate.NumericValues[param];
                        continue;
                    }
                    else if (Candidate.CategoricalValues != null && Candidate.CategoricalValues.ContainsKey(param))
                    {
                        ParserExpression.Parameters[param] = Candidate.CategoricalValues[param];
                        continue;
                    }
                    else
                    {
                        throw new ArgumentException("Parameter not defined in any of the given data: " + param);
                    }
                }
                else
                {
                    throw new ArgumentException("No evaluation method found for the given parameter: " + param);
                }










                /*
                ////////////////////////////////////////////////////////////////////////////
                // check if the parameter is actually a derived field
                if (DerivedFields != null && DerivedFields.ContainsKey(param))
                {
                    // if the parameter does not refer to a file, then treat it as an expression
                    if (!File.Exists(DerivedFields[param]))
                    {
                        MRGenericExpression exp = new MRGenericExpression(DerivedFields[param]);
                        object Result = exp.Evaluate(Donor, Candidate, DerivedFields, Tables);
                        ParserExpression.Parameters[param] = Result;
                    }
                    // else it is a file
                    else
                    {
                        // if the Tables dictionary that we made contains the parameter, then find the value in the table
                        if (Tables.ContainsKey(param))
                        {
                            MRGenericExpression NameExp;
                            object result;

                            // create the list of column names from the table
                            if (ColumnNames == null)
                            {
                                ColumnNames = Tables[param].Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
                                ColumnNames.Remove(param);
                            }

                            // find the correct values for the given candidate/donor parameters
                            List<object> EvaluatedRow = new List<object>();
                            foreach (string name in ColumnNames)
                            {
                                NameExp = new MRGenericExpression(name);
                                result = NameExp.Evaluate(Donor, Candidate, DerivedFields, Tables, ColumnNames);
                                EvaluatedRow.Add(result.ToString().Trim(' ') as object);
                            }

                            // find where the corresponding row exists in the table
                            object[] RowArray = EvaluatedRow.ToArray();
                            DataRow FindRow = Tables[param].Rows.Find(RowArray);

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
                        // else there's a problem
                        else
                        {
                            throw new ArgumentException("No table given for parameter: " + param);
                        }
                    }
                    continue;
                }

                if (Donor.NumericValues != null && Donor.NumericValues.ContainsKey(param))
                {
                    ParserExpression.Parameters[param] = Donor.NumericValues[param];
                    continue;
                }
                else if (Donor.CategoricalValues != null && Donor.CategoricalValues.ContainsKey(param))
                {
                    ParserExpression.Parameters[param] = Donor.CategoricalValues[param];
                    continue;
                }
                else if (Candidate.NumericValues != null && Candidate.NumericValues.ContainsKey(param))
                {
                    ParserExpression.Parameters[param] = Candidate.NumericValues[param];
                    continue;
                }
                else if (Candidate.CategoricalValues != null && Candidate.CategoricalValues.ContainsKey(param))
                {
                    ParserExpression.Parameters[param] = Candidate.CategoricalValues[param];
                    continue;
                }
                else
                {
                    throw new ArgumentException("Parameter not defined in any of the given data: " + param);
                }
                */
            }

            ParserExpression.EvaluateFunction += delegate (string name, FunctionArgs funcArgs)
            {
                if (name == "atan2")
                {
                    List<string> arguments = new List<string>();
                    foreach (KeyValuePair<string, object> entry in funcArgs.Parameters[0].Parameters)
                    {
                        arguments.Add(entry.Key);
                    }

                    double x = Convert.ToDouble(funcArgs.Parameters[0].Parameters[arguments[1]]);
                    double y = Convert.ToDouble(funcArgs.Parameters[0].Parameters[arguments[0]]);

                    funcArgs.Result = Math.Atan2(y, x);
                }
            };

            return (T)ParserExpression.Evaluate();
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
                if (!(result is bool))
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
                expression.Accept(this);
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
            if (File.Exists(ExpressionString))
            {
                MakeTable();

                return;
            }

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

            if (!IsGeneric)
            {
                // make sure the expression is logical for MRBooleanExpression 
                // or numeric for MRNumericExpression
                CheckForCorrectType(!IsBoolean, ExpressionString);

                if (IsBoolean)
                {
                    // find the levels associated with the different field names in the expression
                    FindLevels(exp);
                }
            }

            void MakeTable()
            {
                List<string> FileColumns = new List<string>();

                StreamReader sr = new StreamReader(ExpressionString);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    List<string> tempFileColumns = new List<string>();
                    if ((line.StartsWith("#")) || (line == "name,source"))
                    {
                        continue;
                    }
                    string[] values = line.Replace("\"", "").Split(',');
                    for (int i = 0; i < values.Length; i++)
                    {
                        values[i] = values[i].Replace(";", ",");
                    }

                    DataTable table = new DataTable();
                    DataColumn column;
                    DataRow row;

                    using (GenericParser parser = new GenericParser())
                    {
                        parser.SetDataSource(ExpressionString);
                        parser.ColumnDelimiter = ',';
                        parser.FirstRowHasHeader = true;
                        List<DataColumn> PrimaryKeys = new List<DataColumn>();

                        // create rows
                        bool FirstRow = true;
                        while (parser.Read())
                        {
                            if (FirstRow)
                            {
                                for (int i = 0; i < parser.ColumnCount; i++)
                                {
                                    tempFileColumns.Add(parser.GetColumnName(i));
                                    column = new DataColumn();
                                    column.DataType = typeof(string);
                                    column.ColumnName = parser.GetColumnName(i);
                                    column.ReadOnly = true;
                                    if (parser.GetColumnName(i) != values[values.Length - 1])
                                    {
                                        PrimaryKeys.Add(column);
                                    }
                                    table.Columns.Add(column);
                                }

                                FirstRow = false;
                            }

                            row = table.NewRow();
                            foreach (string name in tempFileColumns)
                            {
                                row[name] = parser[name];
                            }
                            table.Rows.Add(row);
                        }

                        // use primary keys to find the data in the table later
                        table.PrimaryKey = PrimaryKeys.ToArray();
                    }
                    Table = table;
                    FileColumns.AddRange(tempFileColumns);
                }
                sr.Close();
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
            DeclareProperties(ExpressionString, false, true);
        }

        public object Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , List<Field> fields)
                               //, Dictionary<string, string> DerivedFields = null
                               //, Dictionary<string, DataTable> Tables = null
                               //, List<string> ColumnNames = null)
        {
            return evaluate<object>(Donor, Candidate, fields);// DerivedFields, Tables, ColumnNames);
        }
    }

    public class MRBooleanExpression : MRExpression
    {
        public Dictionary<string, HashSet<string>> CategoricalPairs { get; protected set; }
        public Dictionary<string, string> NumericPairs { get; protected set; }

        public MRBooleanExpression(string ExpressionString)
        {
            CategoricalPairs = new Dictionary<string, HashSet<string>>();
            NumericPairs = new Dictionary<string, string>();
            DeclareProperties(ExpressionString, true);
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // documented in https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/implicit
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
        }

        public bool Evaluate(DataClasses.DonorClass Donor
                             , DataClasses.CandidateClass Candidate
                             , List<Field> fields)
                             //, Dictionary<string, string> DerivedFields = null
                             //, Dictionary<string, DataTable> Tables = null)
        {
            return evaluate<bool>(Donor, Candidate, fields);// DerivedFields, Tables);
        }

        /// <summary>
        /// Finds all the levels associated with the field names in an expression,
        /// creating dictionaries with entries of the form {"field_name","level"} for
        /// categorical fields and dictionaries with entries of the form
        /// {"field_name","( min_value , max_value )"} for numeric fields with the
        /// default min/max values being -inf/inf
        /// </summary>
        /// <param name="expression"></param>
        protected override void FindLevels(LogicalExpression expression)
        {
            LogicalExpression LeftExp = null;
            LogicalExpression RightExp = null;
            object LeftExpResult = null;
            object RightExpResult = null;

            List<LogicalExpression> Expressions = CreateList();

            // find all the levels, if any, within each left/right expression and
            // if there are none, put the field names and levels into the appropriate dictionaries
            foreach (LogicalExpression exp in Expressions)
            {
                Expression saveParserExpression = ParserExpression;
                ParserExpression = new Expression(exp.ToString());
                object expResult = evaluate<object>(null, null, null, true);
                ParserExpression = saveParserExpression;

                Type expType = exp.GetType();
                if (expResult is bool)
                {
                    // if it's not an identifier or value expressions, then it's got levels inside it
                    FindLevels(exp);
                }
                else
                {
                    PutInDictionary();
                    return;
                }
            }

            // Splits expression into its right and left subexpressions
            // and creates a list of those subexpressions
            List<LogicalExpression> CreateList()
            {
                Type ExpressionType = expression.GetType();
                // if ExpressionType is an identifier or value expression, then it's just something of
                // the form "donor_age" or "25", which cannot be turned into a binary expression
                if (ExpressionType != typeof(Identifier) && ExpressionType != typeof(ValueExpression))
                {
                    LeftExp = ((BinaryExpression)expression).LeftExpression;
                    RightExp = ((BinaryExpression)expression).RightExpression;
                }
                else
                {
                    // there shouldn't be any lone identifiers or value expressions in an MRBooleanExpression
                    throw new ArgumentException("Unexpected expression: " + expression.ToString());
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

                // check that if one side is boolean, both sides are
                // (like "1 < num1 && 2 > num2" as opposed to "1 < num1 < 2")
                if ((LeftExpResult is bool && !(RightExpResult is bool)) || (!(LeftExpResult is bool) && RightExpResult is bool))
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

                bool RightExpIsNumeric = false;
                bool RightExpIsCategorical = false;

                string LeftExpKey = LeftExp.ToString();
                LeftExpKey = LeftExpKey.Replace("(", "");
                LeftExpKey = LeftExpKey.Replace(")", "");
                LeftExpKey = LeftExpKey.Replace("[", "");
                LeftExpKey = LeftExpKey.Replace("]", "");

                // check if the right side is a number (as opposed to a level)
                if (!(RightExpResult is string))
                {
                    RightExpIsNumeric = true;
                }
                // it's a level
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
                string[] Range = null;
                // check if this field name already appeared in an earlier subexpression
                if (NumericPairs.ContainsKey(LeftExpKey))
                {
                    Range = NumericPairs[LeftExpKey].Split(' '); // this will be of the form "( min , max )" split into the form "(min,max)"
                    for (int i = 0; i < (Range.Length - 1); i++)
                    {
                        Range[i] = Range[i] + " "; // keep spaces between characters
                    }
                }
                else
                {
                    // if the field name hasn't already appeared, declare the default range values
                    Range = new[] { "( ", "-inf ", ", ", "inf ", ")" };
                }

                string RightExpString = RightExp.ToString();
                RightExpString = RightExpString.Replace("[", "");
                RightExpString = RightExpString.Replace("]", "");

                // fill in the range appropriately
                if (expression.ToString().Contains(">="))
                {
                    Range[0] = "[ ";
                    Range[1] = RightExpString + " ";
                }
                else if (expression.ToString().Contains("<="))
                {
                    Range[4] = "]";
                    Range[3] = RightExpString + " ";
                }
                else if (expression.ToString().Contains(">"))
                {
                    Range[1] = RightExpString + " ";
                }
                else if (expression.ToString().Contains("<"))
                {
                    Range[3] = RightExpString + " ";
                }
                else
                {
                    throw new ArgumentException("Expected a numerical inequality: " + expression.ToString());
                }
                // put the result in the dictionary
                if (NumericPairs.ContainsKey(LeftExpKey))
                {
                    NumericPairs[LeftExpKey] = string.Join("", Range);
                }
                else
                {
                    NumericPairs.Add(LeftExpKey, string.Join("", Range));
                }
            }
        }
    }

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
                               , List<Field> fields)
                               //, Dictionary<string, string> DerivedFields = null
                               //, Dictionary<string, DataTable> Tables = null)
        {
            return evaluate<double>(Donor, Candidate, fields);
        }
    }
}
