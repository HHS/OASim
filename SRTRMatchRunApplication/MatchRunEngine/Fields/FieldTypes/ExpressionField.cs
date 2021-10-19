namespace MatchRunEngine
{
    public class ExpressionFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public bool SpecificTier { get; set; }
        public override string ToString() => $"name={Name}, expr={Expression}, spectier={SpecificTier}";
    }

    public class ExpressionField : IField
    {
        public string Name { get; set; }
        public MRExpression Expression { get; set; }
        public string ExpressionText { get; set; }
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
