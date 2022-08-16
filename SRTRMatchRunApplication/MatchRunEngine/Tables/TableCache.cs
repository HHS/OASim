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
        /// The dictionary of datatables that have been parsed and saved
        /// </summary>
        public static readonly Dictionary<string, DataTable> loaded_tables = new();
        /// <summary>
        /// The dictionary of BoolArray id tables
        /// </summary>
        public static readonly Dictionary<string, Dictionary<string, int>> id_tables = new();
        /// <summary>
        /// The dictionary of BoolArray match arrays
        /// </summary>
        public static readonly Dictionary<string, bool[,]> match_tables = new();
    }
}
