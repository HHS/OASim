using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Functions for deserializing table descriptors and creating tables
    /// </summary>
    public class TableHelper
    {
        /// <summary>
        /// CancellationToken used to stop table creation from the UI
        /// </summary>
        private static CancellationToken cancelToken;
        /// <summary>
        /// Saves the time and row information for the parsed tables 
        /// </summary>
        public static List<(string name, double time, int rowcount)> query_info = new List<(string, double, int)>();

        /// <summary>
        /// Creates a table from its descriptor 
        /// </summary>
        /// <param name="tabledesc">The descriptor that has the table info</param>
        /// <param name="token">CancellationToken used to stop the table creation</param>
        /// <returns>The table created from the input</returns>
        public static DataTable BuildTableFromDescriptor(ITableDescriptor tabledesc, CancellationToken token = default)
        {
            DataTable table = null;
            cancelToken = token;
            if (tabledesc is FileTableDescriptor)
            {
                var filetable = tabledesc as FileTableDescriptor;
                table = CreateTable(filetable.Path); 
            }
            else if (tabledesc is DbTableDescriptor)
            {
                var dbtable = tabledesc as DbTableDescriptor;
                table = CreateTableAsync(dbtable.DsnPath, dbtable.QueryPath).Result;
            }
            return table;
        }

        /// <summary>
        /// Creates a DataTable from the given file
        /// </summary>
        /// <param name="table_location">The location of the file</param>
        /// <returns>The created DataTable</returns>
        public static DataTable CreateTable(string table_location)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var table = new DataTable();
            var header_count = 0;
            foreach (var line in File.ReadLines(table_location))
            {
                // skip comment and empty lines
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                // split on comma and replace double quotes
                var cells = line.Replace("\"", "").Split(',');
                // set headers
                if (header_count == 0)
                {
                    foreach (string header in cells)
                    {
                        table.Columns.Add(header);
                    }
                    header_count = cells.Length;
                }
                // add row of data
                else
                {
                    var dr = table.NewRow();
                    for (int i = 0; i < header_count; i++)
                    {
                        dr[i] = cells[i];
                    }
                    table.Rows.Add(dr);
                }
            }

            stopwatch.Stop();
            query_info.Add(ValueTuple.Create(Path.GetFileName(table_location), stopwatch.Elapsed.TotalSeconds, table.Rows.Count));

            return table;
        }

        /// <summary>
        /// Creates a DataTable from the given dsn and query files
        /// </summary>
        /// <param name="dsn_location">The location of the DSN file</param>
        /// <param name="query_path">The location of the query file</param>
        /// <returns>The created DataTable</returns>
        public static async Task<DataTable> CreateTableAsync(string dsn_location, string query_path)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var table = new DataTable();
            var query_conn = GetQueryConnection(dsn_location);
            var query_result = await GetQueryResultAsync(query_conn, query_path);
            table.Load(query_result);
            query_conn.Close();
            query_result.Close();
            // check if the cand_id and don_id columns, if present, are not already set to be a string
            // if so, clone the table to reset the whole column
            // (this happens when pulling the data directly from the database
            // when none of the ids contain letters or other non-numeric characters)
            int cand_index = table.Columns.IndexOf(candid);
            int don_index = table.Columns.IndexOf(donid);

            if (cand_index != -1)
            {
                if (table.Columns[cand_index].DataType != typeof(string))
                {
                    DataTable table_clone = table.Clone();
                    table_clone.Columns[cand_index].DataType = typeof(string);
                    foreach (DataRow row in table.Rows)
                    {
                        table_clone.ImportRow(row);
                    }
                    table = table_clone;
                }
            }

            if (don_index != -1)
            {
                if (table.Columns[don_index].DataType != typeof(string))
                {
                    DataTable table_clone = table.Clone();
                    table_clone.Columns[don_index].DataType = typeof(string);
                    foreach (DataRow row in table.Rows)
                    {
                        table_clone.ImportRow(row);
                    }
                    table = table_clone;
                }
            }
            stopwatch.Stop();
            query_info.Add(ValueTuple.Create(Path.GetFileName(query_path), stopwatch.Elapsed.TotalSeconds, table.Rows.Count));

            return table;
        }

        /// <summary>
        /// Gets the OdbcConnection using the given DSN file
        /// </summary>
        /// <param name="dsn_location">The location of the DSN file</param>
        /// <returns>The created and opened OdbcConnection</returns>
        private static OdbcConnection GetQueryConnection(string dsn_location)
        {
            var conn = new OdbcConnection
            {
                ConnectionString = @"FILEDSN=" + dsn_location
            };
            conn.Open();
            return conn;
        }

        /// <summary>
        /// Gets the result of the query using the given connection
        /// </summary>
        /// <param name="conn">The OdbcConnection to use to run the query</param>
        /// <param name="query_path">The path of the query file</param>
        /// <returns>The OdbcDataReader created by running the query</returns>
        private static async Task<OdbcDataReader> GetQueryResultAsync(OdbcConnection conn, string query_path)
        {
            var query = File.ReadAllText(query_path).ToString();
            var command = new OdbcCommand(query, conn)
            {
                CommandTimeout = 120
            };
            var result = await command.ExecuteReaderAsync(cancelToken);
            return result as OdbcDataReader;
        }
    }
}
