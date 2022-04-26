using System.Data;
using System.Linq;

namespace MatchRunEngine
{
    /// <summary>
    /// The LookupTable class contains the table name, type and its values
    /// </summary>
    public class LookupTable
    {
        /// <summary>
        /// The name of the LookupTable
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The values stored in DataTable format
        /// </summary>
        public DataTable Values { get; set; }

        /// <summary>
        /// Constructor for creating a LookupTable from an existing DataTable
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="table">The datatable to save</param>
        public LookupTable(string name, DataTable table, bool is_multiple_lookup, string column)
        {
            Name = name;
            Values = table;
            // set primary key for lookup
            if (!is_multiple_lookup)
            {
                var keys = Values.Columns.Cast<DataColumn>().Where(x => x.ColumnName != column).ToArray();
                Values.PrimaryKey = keys;
            }
        }
    }
}
