using System;
using NCalc;
using NCalc.Domain;
using System.Collections.Generic;

namespace MatchRunEngine
{
    /// <summary>
    /// Holds math expressions, finds undefined arguments,
    /// and supplies a member function Calculate() to
    /// evaluate the expression
    /// </summary>
    public abstract class MRExpression<T>
    {
        //public string SortNumber { get; set; }
        public Expression ParserExpression { get; set; }
        public HashSet<string> FieldNameList { get; protected set; }

        protected abstract void FindLevels(LogicalExpression Expression);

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
        public T Evaluate<T>(DataClasses.DonorClass Donor 
                             , DataClasses.CandidateClass Candidate
                             , bool CheckForErrors = false) //where U : MRExpression<T>
        {
            foreach (string param in FieldNameList)
            {
                // fill in all values with a 1 just to find what return type it has (bool or numeric)
                if (CheckForErrors)
                {
                    ParserExpression.Parameters[param] = 1;
                    continue;
                }

                FieldClasses.DataSource_EnumValues DonorSource = FieldClasses.DataSource_EnumValues.donor;
                FieldClasses.NumericField DonorNumField = new FieldClasses.NumericField(param, DonorSource);
                FieldClasses.CategoricalField DonorCatField = new FieldClasses.CategoricalField(param, DonorSource);

                FieldClasses.DataSource_EnumValues CandSource = FieldClasses.DataSource_EnumValues.candidate;
                FieldClasses.NumericField CandNumField = new FieldClasses.NumericField(param, CandSource);
                FieldClasses.CategoricalField CandCatField = new FieldClasses.CategoricalField(param, CandSource);

                // find which dictionary contains the parameter and supply the value
                if (Donor.NumericValues != null && Donor.NumericValues.ContainsKey(DonorNumField))
                {
                    ParserExpression.Parameters[param] = Donor.NumericValues[DonorNumField];
                    continue;
                }
                else if (Donor.CategoricalValues != null && Donor.CategoricalValues.ContainsKey(DonorCatField))
                {
                    ParserExpression.Parameters[param] = Donor.CategoricalValues[DonorCatField];
                    continue;
                }
                else if (Candidate.NumericValues != null && Candidate.NumericValues.ContainsKey(CandNumField))
                {
                    ParserExpression.Parameters[param] = Candidate.NumericValues[CandNumField];
                    continue;
                }
                else if (Candidate.CategoricalValues != null && Candidate.CategoricalValues.ContainsKey(CandCatField))
                {
                    ParserExpression.Parameters[param] = Candidate.CategoricalValues[CandCatField];
                    continue;
                }
                else
                {
                    throw new ArgumentException("Parameter not defined in any of the given data: " + param);
                }
            }
            return (T)ParserExpression.Evaluate();
        }

        /// <summary>
        /// Checks if the expression is of the expected form - a logical
        /// expression for MRBooleanExpression or a numeric expression
        /// for MRNumericExpression
        /// </summary>
        /// <param name="IsNumeric"></param>
        /// <param name="ExpressionString"></param>
        protected void CheckForErrors(bool IsNumeric
                                      , string ExpressionString)
        {
            object result = Evaluate<object>(null, null, true);
            if (IsNumeric)
            {
                if (!(result is int || result is double || result is decimal || result is float || result is long))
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


        // class taken from https://stackoverflow.com/questions/23013542/get-the-parameters-in-an-expression-using-ncalc
        // that allows the code to extract the undefined parameters from an NCalc expression
        protected class ParameterExtractionVisitor : LogicalExpressionVisitor
        {
            public HashSet<string> Parameters = new HashSet<string>();

            public override void Visit(NCalc.Domain.Identifier function)
            {
                //Parameter - add to list
                Parameters.Add(function.Name);
            }

            public override void Visit(NCalc.Domain.UnaryExpression expression)
            {
                expression.Accept(this);
            }

            public override void Visit(NCalc.Domain.BinaryExpression expression)
            {
                //Visit left and right
                expression.LeftExpression.Accept(this);
                expression.RightExpression.Accept(this);
            }

            public override void Visit(NCalc.Domain.TernaryExpression expression)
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
        /// <param name="IsBoolean"></param>
        public void DeclareProperties(string ExpressionString
                                      , bool IsBoolean = false)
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
            FieldNameList = visitor.Parameters;

            // make sure the expression is logical for MRBooleanExpression 
            // or numeric for MRNumericExpression
            CheckForErrors(!IsBoolean, ExpressionString);

            if (IsBoolean)
            {
                // find the levels associated with the different field names in the expression
                FindLevels(exp);
            }
        }
    }

    public class MRBooleanExpression : MRExpression<bool>
    {
        public Dictionary<string, string> CategoricalPairs { get; set; }
        public Dictionary<string, string> NumericPairs { get; set; }

        public MRBooleanExpression(string ExpressionString)
        {
            CategoricalPairs = new Dictionary<string, string>();
            NumericPairs = new Dictionary<string, string>();
            DeclareProperties(ExpressionString, true);
        }

        //public MRBooleanExpression() { }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // taken from https://stackoverflow.com/questions/37639539/how-to-specify-serialize-custom-type-in-yamldotnet
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
        }

        /// <summary>
        /// Finds all the levels associated with the field names in an expression,
        /// creating dictionaries with entries of the form {"field_name","level"} for
        /// categorical fields and dictionaries with entries of the form
        /// {"field_name","( min_value , max_value)"} for numeric fields with the
        /// default min/max values being -inf/inf
        /// </summary>
        /// <param name="expression"></param>
        protected override void FindLevels(LogicalExpression expression)
        {
            LogicalExpression LeftExp = null;
            LogicalExpression RightExp = null;

            List<LogicalExpression> Expressions = CreateList();

            // find all the levels, if any, within each left/right expression and
            // if there are none, put the field names and levels into the appropriate dictionaries
            foreach (LogicalExpression exp in Expressions)
            {
                Expression saveParserExpression = ParserExpression;
                ParserExpression = new Expression(exp.ToString());
                object expResult = Evaluate<object>(null, null, true);
                ParserExpression = saveParserExpression;

                Type expType = exp.GetType();
                if (expType != typeof(Identifier) && expType != typeof(ValueExpression) && (expResult is bool))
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


            /// <summary>
            /// Creates list
            /// </summary>
            /// <param name="expression"></param>
            /// <returns></returns>
            List<LogicalExpression> CreateList()
            {
                string TypeOfOperator = null;

                Type ExpressionType = expression.GetType();
                // if ExpressionType is an identifier or value expression, then it's just something of
                // the form "donor_age" or "25", which cannot be turned into a binary expression
                if (ExpressionType != typeof(Identifier) && ExpressionType != typeof(ValueExpression))
                {
                    LeftExp = ((BinaryExpression)expression).LeftExpression;
                    RightExp = ((BinaryExpression)expression).RightExpression;
                    TypeOfOperator = ((BinaryExpression)expression).Type.ToString();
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

                return Expressions;
            }

            /// <summary>
            /// Puts data in dictionaries
            /// </summary>
            /// <param name="expression"></param>
            /// <param name="RightExp"></param>
            /// <param name="LeftExp"></param>
            void PutInDictionary()
            {

                bool ToDictionary = false;
                bool RightExpIsNumeric = false;
                bool LeftExpIsNumeric = false;

                // evaluate the right side to see if it's numeric - this allows us to distinguish between
                // something like "1 < age < 10", which is not allowed, and "age < (1 + 10)", which is allowed
                Expression saveParserExpression = ParserExpression;
                ParserExpression = new Expression(RightExp.ToString());
                object RightExpResult = Evaluate<object>(null, null, true);

                // evaluate the right side to see if it's numeric - this allows us to distinguish between
                // something like "1 < age < 10", which is not allowed, and "age < (1 + 10)", which is allowed
                ParserExpression = new Expression(LeftExp.ToString());
                object LeftExpResult = Evaluate<object>(null, null, true);
                ParserExpression = saveParserExpression;

                if (LeftExp.GetType() == typeof(Identifier) && (RightExp.GetType() == typeof(Identifier) || RightExp.GetType() == typeof(ValueExpression)))
                {
                    // it's ready to go to the dictionary if the left side is an identifier and the right side is either a parameter, a level, or a number
                    ToDictionary = true;
                }
                else
                {
                    if (!(RightExpResult is bool))
                    {
                        // if the right side is not an identifier or a value expression but is still numeric (i.e. "(1 + 10)"), then it's 
                        // still ready to go into the dictionary
                        RightExpIsNumeric = true;
                    }
                    if (!(LeftExpResult is bool))
                    {
                        LeftExpIsNumeric = true;
                    }
                }

                if (LeftExp.GetType() != typeof(Identifier) && !LeftExpIsNumeric)
                {
                    return;
                }

                if (ToDictionary || RightExpIsNumeric)// || LeftExpIsNumeric) // if it's ready to go into the dictionary
                {
                    // check if the right side is a number (as opposed to a level)
                    if (double.TryParse(RightExp.ToString(), out double n))
                    {
                        RightExpIsNumeric = true;
                    }

                    // check if the right side is a field name
                    bool RightExpIsParameter = FieldNameList.Contains(RightExp.ToString().Trim('[', ']'));
                    string LeftExpKey = LeftExp.ToString().Trim('[', ']');

                    if (RightExpIsParameter || RightExpIsNumeric) // this means it goes into the NumericPairs dictionary
                    {
                        CreateInterval(LeftExpKey);
                        return;
                    }
                    else
                    {
                        CategoricalPairs.Add(LeftExpKey, RightExp.ToString());
                        return;
                    }
                }
                else
                {
                    // if it doesn't fit into any of those categories, then it's not an accepted expression
                    throw new ArgumentException("Unexpected expression: " + expression.ToString());
                }

            }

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
                // fill in the range appropriately
                if (expression.ToString().Contains(">="))
                {
                    Range[0] = "[ ";
                    Range[1] = RightExp.ToString() + " ";
                }
                else if (expression.ToString().Contains("<="))
                {
                    Range[4] = "]";
                    Range[3] = RightExp.ToString() + " ";
                }
                else if (expression.ToString().Contains(">"))
                {
                    Range[1] = RightExp.ToString() + " ";
                }
                else if (expression.ToString().Contains("<"))
                {
                    Range[3] = RightExp.ToString() + " ";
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

    public class MRNumericExpression : MRExpression<double>
    {
        public MRNumericExpression(string ExpressionString)
        {
            DeclareProperties(ExpressionString);
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // taken from https://stackoverflow.com/questions/37639539/how-to-specify-serialize-custom-type-in-yamldotnet
        public static implicit operator MRNumericExpression(string ExpressionString)
        {
            return new MRNumericExpression(ExpressionString);
        }

        protected override void FindLevels(LogicalExpression Expression)
        {
            throw new NotImplementedException();
        }
    }
}
