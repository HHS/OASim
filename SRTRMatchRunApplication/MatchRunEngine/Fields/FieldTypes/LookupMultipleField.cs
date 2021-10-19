namespace MatchRunEngine
{
    public class LookupMultipleFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public string Where { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}, condition={Where}";
    }

    public class LookupMultipleField : IField
    {
        public string Name { get; set; }
        public string Column { get; set; }
        public Table Table { get; set; }
        public MRBooleanExpression Condition { get; set; }
        public LookupMultipleField(string name, string column, Table table, string condition)
        {
            Name = name;
            Column = column;
            Table = table;
            Condition = new MRBooleanExpression(condition);
        }
    }
}
