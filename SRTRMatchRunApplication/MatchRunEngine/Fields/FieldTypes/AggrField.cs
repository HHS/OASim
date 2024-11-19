using System;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the types of aggregation supported 
    /// </summary>
    public enum AggrType { sum, max, min, mean, median, count, distinct }
    /// <summary>
    /// Defines the types of candidates to aggregate over 
    /// </summary>
    public enum FromType { transplanted_candidates, match_candidates, tier_candidates, offered_candidates }

    /// <summary>
    /// The descriptor for the Aggregate Field which is used to deserialize from yaml
    /// </summary>
    public class AggrFieldDescriptor : IFieldDescriptor
    {
        /// <summary>
        /// The name of the field as defined in the input
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The type of aggregation this field is doing
        /// </summary>
        public AggrType? Type { get; set; }
        /// <summary>
        /// Which candidates this field is aggregating over
        /// </summary>
        public FromType? From { get; set; }
        /// <summary>
        /// The filter to apply before aggregation
        /// </summary>
        public string Where { get; set; }
        /// <summary>
        /// The expression to apply to to the aggregation
        /// </summary>
        public string Expression { get; set; }
        /// <summary>
        /// The descriptor information converted to a string
        /// </summary>
        /// <returns>string representation of the descriptor</returns>
        public override string ToString() => $"name={Name}, type={Type}, from={From}, where={Where}, expression={Expression}";
    }

    /// <summary>
    /// The Aggregate field used to aggregate using the expression over a subset of candidates that match the where clause 
    /// </summary>
    public class AggrField : IField
    {
        /// <summary>
        /// The name of the field as defined in the data
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The type of aggregation this field is doing
        /// </summary>
        public AggrType? Type { get; set; }
        /// <summary>
        /// The set of candidates to aggregate over
        /// </summary>
        public FromType? From { get; set; }
        /// <summary>
        /// The boolean condition the candidates must match
        /// </summary>
        public MRBooleanExpression Where { get; set; }
        /// <summary>
        /// The expression to apply to each matching candidate
        /// </summary>
        public MRExpression Expression { get; set; }
        /// <summary>
        /// The expression saved as a string used for output
        /// </summary>
        public string ExpressionText { get; set; }
        /// <summary>
        /// The where expression saved as a string used for output
        /// </summary>
        public string WhereText { get; set; }
        /// <summary>
        /// The constructor for the aggregate field
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="type">The type of aggregation</param>
        /// <param name="from">The subset of candidates to aggregate</param>
        /// <param name="where">The condition candidates must match</param>
        /// <param name="expression">The expression to aggregate</param>
        /// <param name="datatype">The type of data the expression outputs</param>
        public AggrField(string name, AggrType? type, FromType? from, string where, string expression)
        {
            Name = name;
            Type = type ?? throw new ArgumentException("!aggr fields require a Type parameter of max, min, median, mean, sum, count or distinct"); // throw an exception if type is null
            From = from ?? throw new ArgumentException("!aggr fields require a From parameter of transplanted_candidates, match_candidates, tier_candidates or offered_candidates"); // throw an exception if from is null
            Where = new MRBooleanExpression(where);
            WhereText = where;
            if (type == AggrType.count || type == AggrType.distinct)
                Expression = new MRCategoricalExpression(expression);
            else
                Expression = new MRNumericExpression(expression);
            ExpressionText = expression;
        }
    }
}
