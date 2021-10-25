using System.Data;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.TableHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the types of tables supported
    /// </summary>
    public enum TableType { stable, timevarying}; 

    /// <summary>
    /// The table class contains the table name, type and its values
    /// </summary>
    public class Table
    {
        /// <summary>
        /// The name of the table
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The values stored in DataTable format
        /// </summary>
        public DataTable Values { get; set; }
        /// <summary>
        /// The type of table
        /// </summary>
        public TableType Type { get; set; }
        /// <summary>
        /// Constructor for creating a simple stable table
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="table">The datatable to save</param>
        public Table(string name, DataTable table)
        {
            Name = name;
            Values = table;
        }
        /// <summary>
        /// Constructor for creating a stable or timevarying table from a path 
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="path">The path of the values to read in</param>
        /// <param name="is_multiple_lookup">Whether the table is single or multiple lookup</param>
        /// <param name="column">The lookup column if it exists</param>
        public Table(string name, string path, bool is_multiple_lookup, string column = null)
        {
            Name = name;
            Values = CreateTable(path, column, is_multiple_lookup);

            if (Values.Columns.Contains(cand_event_datetime) || Values.Columns.Contains(don_event_datetime))
                Type = TableType.timevarying;              
        }
        /// <summary>
        /// Constructor for creating a stable or timevarying table from a db query
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="dsn_path">The path of the DSN file</param>
        /// <param name="query_path">The path of the query file</param>
        /// <param name="is_multiple_lookup">Whether the table is single or multiple lookup</param>
        /// <param name="column">The lookup column if it exists</param>
        public Table(string name, string dsn_path, string query_path, bool is_multiple_lookup, string column = null)
        {
            Name = name;
            Values = CreateTableAsync(dsn_path, query_path, column, is_multiple_lookup).Result;

            if (Values.Columns.Contains(cand_event_datetime) || Values.Columns.Contains(don_event_datetime))
                Type = TableType.timevarying;
        }

        /// <summary>
        /// Clears the table by emptying its values and setting its name to null
        /// </summary>
        public void Clear()
        {
            Name = null;
            Values.Clear();
        }
    }
}
