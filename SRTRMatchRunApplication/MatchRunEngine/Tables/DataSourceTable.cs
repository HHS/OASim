using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.TableHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the types of DataSourceTables supported
    /// </summary>
    public enum TableType { cand_stable, cand_timevarying, don_info, don_organs};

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
        /// The type of DataSourceTable
        /// </summary>
        public TableType Type { get; set; }

        /// <summary>
        /// Constructor for creating a DataSourceTable from an existing DataTable
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="table">The datatable to save</param>
        public DataSourceTable(string name, DataTable table)
        {
            Name = name;
            Values = table;

            if (Values.Columns.Contains(cand_event_datetime) && Values.Columns.Contains(candid))
                Type = TableType.cand_timevarying;
            else if (Values.Columns.Contains(candid))
                Type = TableType.cand_stable;
            else if (Values.Columns.Contains(don_event_datetime) && Values.Columns.Contains(donid))
                Type = TableType.don_info;
            else if (Values.Columns.Contains(donid) && Values.Columns.Contains(don_organs))
                Type = TableType.don_organs;
            else
                throw new Exception($"Table {Name} doesn't have one of the required header formats");
        }

        /// <summary>
        /// Creates a list of DataSourceTables by parsing the given directory
        /// </summary>
        /// <param name="directory">The directory to parse for tables</param>
        /// <returns>The list of DataSourceTable created from the directory</returns>
        public static List<DataSourceTable> BuildTablesFromDirectory(string directory)
        {
            if (!Directory.Exists(directory))
            {
                throw new Exception("directory does not exist: " + directory);
            }

            var tables = new List<DataSourceTable>();
            foreach (var table in Directory.EnumerateFiles(directory))
            {
                tables.Add(new DataSourceTable(Path.GetFileNameWithoutExtension(table), CreateTable(table)));
            }
            foreach (var folder in Directory.EnumerateDirectories(directory))
            {
                foreach (var table in Directory.EnumerateFiles(folder))
                {
                    tables.Add(new DataSourceTable(Path.GetFileNameWithoutExtension(table), CreateTable(table)));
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
    }
}
