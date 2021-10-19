using System;

namespace MatchRunEngine
{
    public enum AggrType { sum, max, min, mean, median };
    public enum FromType { transplanted_candidates, match_candidates, tier_candidates }


    public class AggrFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public AggrType? Type { get; set; }
        public FromType? From { get; set; }
        public string Where { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, type={Type}, from={From}, where={Where}, expression={Expression}";
    }

    public class AggrField : IField
    {
        public string Name { get; set; }
        public AggrType? Type { get; set; }
        public FromType? From { get; set; }
        public MRBooleanExpression Where { get; set; }
        public MRNumericExpression Expression { get; set; }
        public string ExpressionText { get; set; }

        public string WhereText { get; set; }
        public AggrField(string name, AggrType? type, FromType? from, string where, string expression)
        {
            Name = name;
            Type = type ?? throw new ArgumentException("!aggr fields require a Type parameter of max, min, median, mean, or sum"); // throw an exception if type is null
            From = from ?? throw new ArgumentException("!aggr fields require a From parameter of transplanted_candidates, match_candidates or tier_candidates"); // throw an exception if from is null
            Where = new MRBooleanExpression(where);
            WhereText = where;
            Expression = new MRNumericExpression(expression);
            ExpressionText = expression;
        }
    }
}
