using System;
using NCalc;
using NCalc.Domain;
using System.Collections.Generic;

namespace MatchRunEngine
{
    public class MRExpression
    {
        public Expression ParserExpression { get; set; }
        public HashSet<string> Arguments { get; set; }

        public MRExpression(string ExpressionString)
        {
            this.ParserExpression = new Expression(ExpressionString);
            if (ParserExpression.HasErrors())
            {
                throw new ArgumentException("Invalid syntax in mathematical expression");
            }

            LogicalExpression exp = Expression.Compile(ExpressionString, false);
            ParameterExtractionVisitor visitor = new ParameterExtractionVisitor();
            exp.Accept(visitor);

            this.Arguments = visitor.Parameters;
        }

        public object Calculate(DataClasses.DonorClass Donor
                                , DataClasses.CandidateClass Candidate)
        {
            foreach (string param in Arguments)
            {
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
    }

    // class taken from https://stackoverflow.com/questions/23013542/get-the-parameters-in-an-expression-using-ncalc
    class ParameterExtractionVisitor : LogicalExpressionVisitor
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
}
