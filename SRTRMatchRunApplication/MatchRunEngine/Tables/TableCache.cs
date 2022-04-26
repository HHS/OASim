using System.Collections.Generic;
using System.Data;

namespace MatchRunEngine
{
    /// <summary>
    /// The TableCache stores the DataTables that have been parsed when finding required fields and uses them to create fields
    /// </summary>
    public class TableCache
    {
        /// <summary>
        /// The dictionary of tables that have been parsed and saved
        /// </summary>
        public static readonly Dictionary<string, DataTable> loaded_tables = new Dictionary<string, DataTable>();
    }
}
