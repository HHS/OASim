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

namespace MatchRunEngine
{
    public enum tabletype { stable, timevarying}; 

    public class Table
    {
        public string Name { get; set; }
        public DataTable Values { get; set; }
        public tabletype Type { get; set; }

        public static List<(string name, double time, int rowcount)> query_info = new List<(string, double, int)>();
        private static CancellationToken cancelToken;

        public Table(string name, DataTable table)
        {
            Name = name;
            Values = table;
        }

        public Table(string name, string path, bool is_multiple_lookup, string column = null)
        {
            Name = name;
            Values = CreateTable(path, column, is_multiple_lookup);

            if (Values.Columns.Contains(DataClasses.cand_event_datetime) || Values.Columns.Contains(DataClasses.don_event_datetime))
                Type = tabletype.timevarying;
                
        }

        public Table(string name, string dsn_path, string query_path, bool is_multiple_lookup, string column = null)
        {
            Name = name;
            Values = CreateTableAsync(dsn_path, query_path, column, is_multiple_lookup).Result;

            if (Values.Columns.Contains(DataClasses.cand_event_datetime) || Values.Columns.Contains(DataClasses.don_event_datetime))
                Type = tabletype.timevarying;
        }

        public void Clear()
        {
            Name = null;
            Values.Clear();
        }

        // creates table from its descriptor (file and database), supports cancellationtokens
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

        // creates a list of tables by parsing the given directory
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

        public static List<string> ReturnTableColumns(Table table)
        {
            var columns = table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            return columns;
        }

        public static List<string> ReturnTableColumns(List<Table> tables)
        {
            var columns = new List<string>();
            foreach (var table in tables)
            {
                columns.AddRange(ReturnTableColumns(table));
            }
            return columns.Distinct().ToList();
        }

        // create a table from a flat file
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
                            column = new DataColumn();
                            column.DataType = typeof(string);
                            column.ColumnName = parser.GetColumnName(i);
                            column.ReadOnly = true;
                            table.Columns.Add(column);

                            List<string> column_names = table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList();

                            // sets id columns to be strings
                            if (column_names.Contains(DataClasses.candid))
                            {
                                int column_index = table.Columns.IndexOf(DataClasses.candid);
                                table.Columns[column_index].DataType = typeof(string);
                            }
                            if (column_names.Contains(DataClasses.donid))
                            {
                                int column_index = table.Columns.IndexOf(DataClasses.donid);
                                table.Columns[column_index].DataType = typeof(string);
                            }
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

        // create a table from a query and dsn connection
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
            if (column_names.Contains(DataClasses.candid))
            {
                int column_index = table.Columns.IndexOf(DataClasses.candid);

                if (table.Columns[column_index].DataType != typeof(string))
                {
                    DataTable table_clone = table.Clone();
                    table_clone.Columns[column_index].DataType = typeof(string);
                    foreach (DataRow row in table.Rows)
                    {
                        table_clone.ImportRow(row);
                    }

                    table = table_clone;
                }
            }

            if (column_names.Contains(DataClasses.donid))
            {
                int column_index = table.Columns.IndexOf(DataClasses.donid);

                if (table.Columns[column_index].DataType != typeof(string))
                {
                    DataTable table_clone = table.Clone();
                    table_clone.Columns[column_index].DataType = typeof(string);
                    foreach (DataRow row in table.Rows)
                    {
                        table_clone.ImportRow(row);
                    }

                    table = table_clone;
                }
            }

            return table;
        }

        private static OdbcConnection GetQueryConnection(string dsn_location)
        {
            var conn = new OdbcConnection
            {
                ConnectionString = @"FILEDSN=" + dsn_location
            };
            conn.Open();
            return conn;
        }

        private static async Task<OdbcDataReader> GetQueryResultAsync(OdbcConnection conn, string query_path)
        {
            var query = File.ReadAllText(query_path).ToString();
            var command = new OdbcCommand(query, conn);
            command.CommandTimeout = 300;
            var result = await command.ExecuteReaderAsync(cancelToken);
            return result as OdbcDataReader;
        }
    }
}
