using GenericParsing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace MatchRunEngine
{
    public class Table
    {
        public string Name { get; set; }
        public DataTable Values { get; set; }

        public static List<string> query_info = new List<string>();

        public Table(string name, string path, string column = null)
        {
            Name = name;
            Values = CreateTable(path, column);
        }

        public Table(string name, string dsn_path, string query_path, string column = null)
        {
            Name = name;
            Values = CreateTable(dsn_path, query_path, column);
        }

        // creates table from its descriptor (file and database)
        public static Table BuildTableFromDescriptor(ITableDescriptor tabledesc, string column = null)
        {
            Table table = null;
            if (tabledesc is FileTableDescriptor)
            {
                var filetable = tabledesc as FileTableDescriptor;
                table = new Table(filetable.Name, filetable.Path, column);
            }
            else if (tabledesc is DbTableDescriptor)
            {
                var dbtable = tabledesc as DbTableDescriptor;
                table = new Table(dbtable.Name, dbtable.DsnPath, dbtable.QueryPath, column);
            }
            return table;
        }

        public static List<string> ReturnTableColumns(Table table)
        {
            var columns = table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            return columns;
        }

        // create a table from a flat file
        public static DataTable CreateTable(string table_location, string lookup)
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
            if (lookup != null)
            {
                var keys = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != lookup).ToArray();
                table.PrimaryKey = keys;
            }

            var runtime = Math.Round(stopwatch.Elapsed.TotalSeconds, 4).ToString();
            var message = string.Format("   File {0} parsed in {1} seconds, {2} rows read in", Path.GetFileName(table_location), runtime, table.Rows.Count);
            query_info.Add(message);

            return table;
        }

        // create a table from a query and dsn connection
        public static DataTable CreateTable(string dsn_location, string query_path, string lookup)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var table = new DataTable();
            var query_conn = GetQueryConnection(dsn_location);
            var query_result = GetQueryResult(query_conn, query_path);
            stopwatch.Stop();
            table.Load(query_result);
            query_conn.Close();
            query_result.Close();
            // use primary keys to find the data in the table later if lookup is given
            if (lookup != null)
            {
                var keys = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != lookup).ToArray();
                table.PrimaryKey = keys;
            }
            var runtime = Math.Round(stopwatch.Elapsed.TotalSeconds, 4).ToString();
            var message = string.Format("   Query {0} executed in {1} seconds, {2} rows read in", Path.GetFileName(query_path), runtime, table.Rows.Count);
            query_info.Add(message);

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

        private static OdbcDataReader GetQueryResult(OdbcConnection conn, string query_path)
        {
            var query = File.ReadAllText(query_path).ToString();
            var command = new OdbcCommand(query, conn);
            command.CommandTimeout = 120;
            var result = command.ExecuteReader();
            return result;
        }
    }
}
