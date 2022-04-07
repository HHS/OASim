namespace MatchRunEngine
{
    /// <summary>
    /// The descriptor for the Expression Field which is used to deserialize from yaml
    /// </summary>
    public class ExpressionFieldDescriptor : IFieldDescriptor
    {
        /// <summary>
        /// The name of the field as defined in the input
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The expression to use
        /// </summary>
        public string Expression { get; set; }
        /// <summary>
        /// Flag for if the expression applies to a specific tier. Used for validating screened fields
        /// </summary>
        public bool SpecificTier { get; set; }
        /// <summary>
        /// The descriptor information converted to a string
        /// </summary>
        /// <returns>string representation of the descriptor</returns>
        public override string ToString() => $"name={Name}, expr={Expression}, spectier={SpecificTier}";
    }

    /// <summary>
    /// The Expression Field used to evaluate the given expression
    /// </summary>
    public class ExpressionField : IField
    {
        /// <summary>
        /// The name of the field as defined in the data
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The expression to evaluate
        /// </summary>
        public MRExpression Expression { get; set; }
        /// <summary>
        /// The expression saved as a string used for output
        /// </summary>
        public string ExpressionText { get; set; }
        /// <summary>
        /// The constructor for the expression field
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="expression">The expression as a string</param>
        /// <param name="datatype">The type of data the expression outputs</param>
        public ExpressionField(string name, string expression, DataType datatype)
        {
            Name = name;
            if (datatype == DataType.boolean) Expression = new MRBooleanExpression(expression);
            else if (datatype == DataType.categorical) Expression = new MRCategoricalExpression(expression);
            else if (datatype == DataType.numeric) Expression = new MRNumericExpression(expression);
            else Expression = new MRDatetimeExpression(expression);
            ExpressionText = expression;
        }
    }
}
