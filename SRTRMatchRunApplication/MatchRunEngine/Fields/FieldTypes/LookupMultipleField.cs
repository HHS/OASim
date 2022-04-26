namespace MatchRunEngine
{
    /// <summary>
    /// The descriptor for the Lookup Multiple Field which is used to deserialize from yaml
    /// </summary>
    public class LookupMultipleFieldDescriptor : IFieldDescriptor
    {
        /// <summary>
        /// The name of the field
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The name of the table used to look up the values
        /// </summary>
        public string Table { get; set; }
        /// <summary>
        /// The column in the table that the field comes from
        /// </summary>
        public string Column { get; set; }
        /// <summary>
        /// The condition that the returned values must meet
        /// </summary>
        public string Where { get; set; }
        /// <summary>
        /// The descriptor information converted to a string
        /// </summary>
        /// <returns>string representation of the descriptor</returns>
        public override string ToString() => $"name={Name}, table={Table}, column={Column}, condition={Where}";
    }

    /// <summary>
    /// The Lookup Multiple field returns a list of values from the column of the given table that match the condition
    /// </summary>
    public class LookupMultipleField : IField
    {
        /// <summary>
        /// The name of the field
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The column of values to return
        /// </summary>
        public string Column { get; set; }
        /// <summary>
        /// The LookupTable that the values come from
        /// </summary>
        public LookupTable Table { get; set; }
        /// <summary>
        /// The condition that the fields that are returned must match
        /// </summary>
        public MRBooleanExpression Condition { get; set; }
        /// <summary>
        /// The constructor for the Lookup Multiple field
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="column">The column to get the values from</param>
        /// <param name="table">The LookupTable to use to look up the column</param>
        /// <param name="condition">The condition that the returned values must match</param>
        public LookupMultipleField(string name, string column, LookupTable table, string condition)
        {
            Name = name;
            Column = column;
            Table = table;
            Condition = new MRBooleanExpression(condition);
        }
    }
}
