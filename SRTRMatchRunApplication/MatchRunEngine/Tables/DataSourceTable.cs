using System.Collections.Generic;
using System.Data;
using System.Linq;


namespace MatchRunEngine
{
    /// <summary>
    /// The DataSourceTable class contains the table name, type and its values
    /// </summary>
    public class DataSourceTable
    {
        /// <summary>
        /// The name of the DataSourceTable
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The values stored in DataTable format
        /// </summary>
        public DataTable Values { get; set; }

        /// <summary>
        /// Constructor for creating a DataSourceTable from an existing DataTable
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="table">The datatable to save</param>
        public DataSourceTable(string name, DataTable table)
        {
            Name = name;
            Values = table;
        }

        /// <summary>
        /// Gets the list of headers from a DataSourceTable
        /// </summary>
        /// <param name="table">The DataSourceTable to check</param>
        /// <returns>The list of headers</returns>
        public static List<string> GetHeaders(DataSourceTable table)
        {
            var columns = table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            return columns;
        }

        /// <summary>
        /// Gets the headers from the given list of DataSourceTables
        /// </summary>
        /// <param name="tables">The list of DataSourceTables to parse for headers</param>
        /// <returns>The headers as a list of strings</returns>
        public static List<string> GetHeaders(List<DataSourceTable> tables)
        {
            var columns = new List<string>();
            foreach (var table in tables)
            {
                columns.AddRange(GetHeaders(table));
            }
            return columns.Distinct().ToList();
        }
    }
}
