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
    public abstract class MRExpression
    {
        public Expression ParserExpression { get; set; }
        public HashSet<string> FieldNameList { get; protected set; }

        protected abstract void FindLevels(LogicalExpression Expression);

        public object Evaluate(DataClasses.DonorClass Donor
                               , DataClasses.CandidateClass Candidate
                               , bool CheckForErrors = false)
        {
            foreach (string param in FieldNameList)
            {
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

                if (Donor.NumericValues.ContainsKey(DonorNumField))
                {
                    ParserExpression.Parameters[param] = Donor.NumericValues[DonorNumField];
                    continue;
                }
                else if (Donor.CategoricalValues.ContainsKey(DonorCatField))
                {
                    ParserExpression.Parameters[param] = Donor.CategoricalValues[DonorCatField];
                    continue;
                }
                else if (Candidate.NumericValues.ContainsKey(CandNumField))
                {
                    ParserExpression.Parameters[param] = Candidate.NumericValues[CandNumField];
                    continue;
                }
                else if (Candidate.CategoricalValues.ContainsKey(CandCatField))
                {
                    ParserExpression.Parameters[param] = Candidate.CategoricalValues[CandCatField];
                    continue;
                }

            }

            return ParserExpression.Evaluate();
        }


        // class taken from https://stackoverflow.com/questions/23013542/get-the-parameters-in-an-expression-using-ncalc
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

        public void DeclareProperties(string ExpressionString, bool IsBoolean = false)
        {
            ParserExpression = new Expression(ExpressionString);
            if (ParserExpression.HasErrors())
            {
                throw new ArgumentException("Invalid syntax in mathematical expression: " + ExpressionString);
            }

            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);

            FieldNameList = visitor.Parameters;

            if (IsBoolean)
            {
                FindLevels(exp);
            }
        }
    }

    public class MRBooleanExpression : MRExpression
    {
        public Dictionary<string, string> CategoricalPairs { get; set; }
        public Dictionary<string, string> NumericPairs { get; set; }

        public MRBooleanExpression(string ExpressionString)
        {
            bool CheckForErrors = true;
            object result = Evaluate(null, null, CheckForErrors);

            CategoricalPairs = new Dictionary<string, string>();
            NumericPairs = new Dictionary<string, string>();
            DeclareProperties(ExpressionString, true);
        }

        // allows for conversion between strings and MRExpressions for yaml deserialization
        // taken from https://stackoverflow.com/questions/37639539/how-to-specify-serialize-custom-type-in-yamldotnet
        public static implicit operator MRBooleanExpression(string ExpressionString)
        {
            return new MRBooleanExpression(ExpressionString);
        }

        protected override void FindLevels(LogicalExpression Expression)
        {
            LogicalExpression LeftExp = null;
            LogicalExpression RightExp = null;
            string TypeOfOperator = null;

            Type ExpressionType = Expression.GetType();
            if (ExpressionType != typeof(Identifier) && ExpressionType != typeof(ValueExpression))
            {
                LeftExp = ((BinaryExpression)Expression).LeftExpression;
                RightExp = ((BinaryExpression)Expression).RightExpression;
                TypeOfOperator = ((BinaryExpression)Expression).Type.ToString();
            }
            else
            {
                throw new ArgumentException("Unexpected expression: " + Expression.ToString());
            }

            List<LogicalExpression> Expressions = new List<LogicalExpression>
            {
                LeftExp
                , RightExp
            };

            foreach (LogicalExpression exp in Expressions)
            {
                Type expType = exp.GetType();
                if (expType != typeof(Identifier) && expType != typeof(ValueExpression))
                {
                    FindLevels(exp);
                }
                else
                {
                    if (LeftExp.GetType() == typeof(Identifier) && (RightExp.GetType() == typeof(Identifier) || RightExp.GetType() == typeof(ValueExpression)))
                    {
                        bool IsNumeric = double.TryParse(RightExp.ToString(), out double n);
                        if (IsNumeric)
                        {
                            NumericPairs.Add(LeftExp.ToString(), TypeOfOperator + RightExp.ToString());
                            return;
                        }
                        else
                        {
                            CategoricalPairs.Add(LeftExp.ToString(), RightExp.ToString());
                            return;
                        }
                    }
                   /* else if (LeftExp.GetType() == typeof(ValueExpression) && (RightExp.GetType() == typeof(Identifier)))
                    {
                        bool IsNumeric = double.TryParse(LeftExp.ToString(), out double n);
                        if (IsNumeric)
                        {
                            NumericPairs.Add(RightExp.ToString(), TypeOfOperator + LeftExp.ToString());
                            return;
                        }
                        else
                        {
                            CategoricalPairs.Add(RightExp.ToString(), LeftExp.ToString());
                            return;
                        }
                    }*/
                    else
                    {
                        throw new ArgumentException("Unexpected expression: " + Expression.ToString());
                    }
                }
            }
        }
    }

    public class MRNumericExpression : MRExpression
    {
        public MRNumericExpression(string ExpressionString)
        {
            bool CheckForErrors = true;
            object result = Evaluate(null, null, CheckForErrors);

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
