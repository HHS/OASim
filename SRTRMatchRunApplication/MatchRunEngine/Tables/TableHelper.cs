using GenericParsing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using YamlDotNet.Serialization;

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
        /// <param name="is_multiple_lookup">Set to true if its multiple lookup, false by default</param>
        /// <param name="column">The column to use as the key or null</param>
        /// <param name="token">CancellationToken used to stop the table creation</param>
        /// <returns>The table created from the input</returns>
        public static Table BuildTableFromDescriptor(ITableDescriptor tabledesc, bool is_multiple_lookup = false, string column = null, CancellationToken token = default)
        {
            Table table = null;
            cancelToken = token;
            if (tabledesc is FileTableDescriptor)
            {
                var filetable = tabledesc as FileTableDescriptor;
                table = new Table(filetable.Name, filetable.Path, is_multiple_lookup, column);
            }
            else if (tabledesc is DbTableDescriptor)
            {
                var dbtable = tabledesc as DbTableDescriptor;
                table = new Table(dbtable.Name, dbtable.DsnPath, dbtable.QueryPath, is_multiple_lookup, column);
            }
            return table;
        }

        /// <summary>
        /// Creates a list of tables by parsing the given directory
        /// </summary>
        /// <param name="directory">The directory to parse for tables</param>
        /// <returns>The list of tables created from the directory</returns>
        public static List<Table> BuildTablesFromDirectory(string directory)
        {
            if (!Directory.Exists(directory))
            {
                throw new Exception("directory does not exist: " + directory);
            }

            var tables = new List<Table>();
            foreach (var table in Directory.EnumerateFiles(directory))
            {
                tables.Add(new Table(Path.GetFileNameWithoutExtension(table), table, false));
            }
            foreach (var folder in Directory.EnumerateDirectories(directory))
            {
                foreach (var table in Directory.EnumerateFiles(folder))
                {
                    tables.Add(new Table(Path.GetFileNameWithoutExtension(table), table, false));
                }
            }
            return tables;
        }

        /// <summary>
        /// Gets the distinct headers from all the files in the given directory and its subdirectories 
        /// </summary>
        /// <param name="directory">The directory to parse</param>
        /// <returns>The list of distinct headers found in the files</returns>
        public static List<string> GetHeaders(string directory)
        {
            var headers = new List<string>();
            foreach (var table in Directory.EnumerateFiles(directory))
            {
                headers.AddRange(ParseHeadersFromFile(table));
            }
            foreach (var folder in Directory.EnumerateDirectories(directory))
            {
                foreach (var table in Directory.EnumerateFiles(folder))
                {
                    headers.AddRange(ParseHeadersFromFile(table));
                }
            }
            return headers.Distinct().ToList();
        }

        /// <summary>
        /// Gets the headers from the given Table
        /// </summary>
        /// <param name="table">The table to check for the headers</param>
        /// <returns>The list of headers</returns>
        public static List<string> GetHeaders(Table table)
        {
            var columns = table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            return columns;
        }

        /// <summary>
        /// Gets the columns from the given list of tables
        /// </summary>
        /// <param name="tables">The list of tables to parse for columns</param>
        /// <returns>The columns as a list of strings</returns>
        public static List<string> GetHeaders(List<Table> tables)
        {
            var columns = new List<string>();
            foreach (var table in tables)
            {
                columns.AddRange(GetHeaders(table));
            }
            return columns.Distinct().ToList();
        }

        /// <summary>
        /// Parses the headers by getting the first non-comment (#) line and stripping the double quotes from it 
        /// </summary>
        /// <param name="filepath">The path of the file</param>
        /// <returns>The list of headers</returns>
        private static List<string> ParseHeadersFromFile(string filepath)
        {
            var headers = File.ReadLines(filepath).First(x => !x.StartsWith("#")).Replace("\"", "");
            return headers.Split(",").ToList();
        }

        /// <summary>
        /// Creates a DataTable from the given file
        /// </summary>
        /// <param name="table_location">The location of the file</param>
        /// <param name="lookup">The column to get the value from</param>
        /// <param name="is_multiple_lookup">True if its a multiple lookup table, false otherwise</param>
        /// <returns>The created DataTable</returns>
        public static DataTable CreateTable(string table_location, string lookup, bool is_multiple_lookup)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            List<string> tempFileColumns = new List<string>();

            DataTable table = new DataTable();
            DataColumn column;
            DataRow row;

            using (GenericParser parser = new GenericParser())
            {
                if (!File.Exists(table_location))
                {
                    throw new Exception("file does not exist: " + table_location);
                }

                parser.SetDataSource(table_location);
                parser.ColumnDelimiter = ',';
                parser.FirstRowHasHeader = true;

                // create rows
                bool FirstRow = true;
                while (parser.Read())
                {
                    if (FirstRow)
                    {
                        for (int i = 0; i < parser.ColumnCount; i++)
                        {
                            tempFileColumns.Add(parser.GetColumnName(i));
                            column = new DataColumn
                            {
                                DataType = typeof(string),
                                ColumnName = parser.GetColumnName(i),
                                ReadOnly = true
                            };
                            table.Columns.Add(column);
                        }
                        FirstRow = false;
                    }

                    row = table.NewRow();
                    foreach (string name in tempFileColumns)
                    {
                        row[name] = parser[name];
                    }
                    table.Rows.Add(row);
                }
            }
            stopwatch.Stop();

            // use primary keys to find the data in the table later if lookup is given
            if (lookup != null && !is_multiple_lookup)
            {
                var keys = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != lookup).ToArray();
                table.PrimaryKey = keys;
            }

            query_info.Add(ValueTuple.Create(Path.GetFileName(table_location), stopwatch.Elapsed.TotalSeconds, table.Rows.Count));

            return table;
        }

        /// <summary>
        /// Creates a DataTable from the given dsn and query files
        /// </summary>
        /// <param name="dsn_location">The location of the DSN file</param>
        /// <param name="query_path">The location of the query file</param>
        /// <param name="lookup">The column to get the value from</param>
        /// <param name="is_multiple_lookup">True if its a multiple lookup table, false otherwise</param>
        /// <returns>The created DataTable</returns>
        public static async Task<DataTable> CreateTableAsync(string dsn_location, string query_path, string lookup, bool is_multiple_lookup)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var table = new DataTable();
            var query_conn = GetQueryConnection(dsn_location);
            var query_result = await GetQueryResultAsync(query_conn, query_path);
            stopwatch.Stop();
            table.Load(query_result);
            query_conn.Close();
            query_result.Close();
            // use primary keys to find the data in the table later if lookup is given
            if (lookup != null && !is_multiple_lookup)
            {
                var keys = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != lookup).ToArray();
                table.PrimaryKey = keys;
            }
            query_info.Add(ValueTuple.Create(Path.GetFileName(query_path), stopwatch.Elapsed.TotalSeconds, table.Rows.Count));

            List<string> column_names = table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList();

            // check if the cand_id and don_id columns, if present, are not already set to be a string
            // if so, clone the table to reset the whole column
            // (this happens when pulling the data directly from the database
            // when none of the ids contain letters or other non-numeric characters)
            int cand_index = table.Columns.IndexOf(Candidate.candid);
            int don_index = table.Columns.IndexOf(Donor.donid);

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

        /// <summary>
        /// Deserializes the given yaml file into a list of table descriptors and replaces partial paths with full paths
        /// </summary>
        /// <param name="input">The path of the yaml file</param>
        /// <returns>The list of table descriptors</returns>
        public static List<ITableDescriptor> DeseralizeTableInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!file", typeof(FileTableDescriptor))
                .WithTagMapping("!db", typeof(DbTableDescriptor))
                .Build();

            var fields = derived_deserializer.Deserialize<List<ITableDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<ITableDescriptor>();
            // check if any table is using a relative path and convert it to full
            foreach (var table in fields)
            {
                if (table is FileTableDescriptor)
                {
                    (table as FileTableDescriptor).Path = ReturnFullPath((table as FileTableDescriptor).Path, input);
                }
                else if (table is DbTableDescriptor)
                {
                    (table as DbTableDescriptor).DsnPath = ReturnFullPath((table as DbTableDescriptor).DsnPath, input);
                    (table as DbTableDescriptor).QueryPath = ReturnFullPath((table as DbTableDescriptor).QueryPath, input);
                }
            }
            return fields;
        }

        /// <summary>
        /// Creates a table descriptor matching the type of data given (file if no dsn path provided, db if it is)
        /// </summary>
        /// <param name="name">The name of the descriptor</param>
        /// <param name="path">The path of the file</param>
        /// <param name="dsn">The nullable path fo the DSN file</param>
        /// <returns>The table descriptor matching the given data</returns>
        public static ITableDescriptor ReturnTableDescriptor(string name, string path, string dsn = null)
        {
            if (dsn == null)
            {
                return new FileTableDescriptor(name, path);
            }
            else
            {
                return new DbTableDescriptor(name, dsn, path);
            }
        }

        /// <summary>
        /// Returns the full path of the given path using the given current directory
        /// </summary>
        /// <param name="path">The path to convert to a full path</param>
        /// <param name="current_directory">The directory to use to create the full path</param>
        /// <returns>The full path of the given path</returns>
        private static string ReturnFullPath(string path, string current_directory)
        {
            if (File.Exists(path))
            {
                return path;
            }
            var spitter = new string[] { "//", "\\", "/", @"\" };
            var location = Path.GetDirectoryName(current_directory).Split(spitter, StringSplitOptions.None);
            var patharray = location.Concat(path.Split(spitter, StringSplitOptions.None)).ToArray();

            if (current_directory.StartsWith('/'))
                patharray[0] = string.Concat('/', patharray[0]);

            var newpath = Path.GetFullPath(Path.Combine(patharray));

            return newpath;
        }
    }
}
