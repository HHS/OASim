using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MatchRunEngine
{
    /// <summary>
    /// The descriptor for the Lookup Field which is used to deserialize from yaml
    /// </summary>
    public class LookupFieldDescriptor : IFieldDescriptor
    {
        /// <summary>
        /// The name of the field
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The name of the table the field comes from
        /// </summary>
        public string Table { get; set; }
        /// <summary>
        /// The column in the table that the field comes from
        /// </summary>
        public string Column { get; set; }
        /// <summary>
        /// The descriptor information converted to a string
        /// </summary>
        /// <returns>string representation of the descriptor</returns>
        public override string ToString() => $"name={Name}, table={Table}, column={Column}";
    }

    /// <summary>
    /// The Lookup Field comes from the specified column in the specified table
    /// </summary>
    public class LookupField : IField
    {
        /// <summary>
        /// The name of the field as defined by the descriptor
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The column that the field comes from
        /// </summary>
        public string Column { get; set; }
        /// <summary>
        /// The LookupTable that contains the field and the rest of the columns used to look it up
        /// </summary>
        public List<string> KeyColumns { get; set; }

        public LookupTable Table { get; set; }
        /// <summary>
        /// The constructor for the Lookup Field
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="column">The column to look up</param>
        /// <param name="table">The LookupTable to use to look up the column</param>
        public LookupField(string name, string column, LookupTable table)
        {
            Name = name;
            Column = column;
            Table = table;

            KeyColumns = Table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            KeyColumns.Remove(Column);
        }
    }
}
