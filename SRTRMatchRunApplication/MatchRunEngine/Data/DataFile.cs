using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the types of DataFiles supported
    /// </summary>
    public enum FileType { cand_stable, cand_timevarying, don_info, don_organs};

    /// <summary>
    /// The DataFile class contains the table name, type and its values
    /// </summary>
    public class DataFile
    {
        /// <summary>
        /// The name of the DataFile
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The path of the file
        /// </summary>
        public string FilePath { get; set; }
        /// <summary>
        /// The type of DataSourceTable
        /// </summary>
        public FileType Type { get; set; }

        /// <summary>
        /// Constructor for creating a DataFile
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="path">The file path to save</param>
        public DataFile(string name, string path)
        {
            Name = name;
            FilePath = path;

            var headers = ParseHeadersFromFile(path);

            if (headers.Contains(cand_event_datetime) && headers.Contains(candid))
                Type = FileType.cand_timevarying;
            else if (headers.Contains(candid))
                Type = FileType.cand_stable;
            else if (headers.Contains(don_event_datetime) && headers.Contains(donid))
                Type = FileType.don_info;
            else if (headers.Contains(donid) && headers.Contains(don_organs))
                Type = FileType.don_organs;
            else
                throw new Exception($"Table {Name} doesn't have one of the required header formats");
        }

        /// <summary>
        /// Creates a list of DataFiles by parsing the given directory
        /// </summary>
        /// <param name="directory">The directory to parse for tables</param>
        /// <returns>The list of DataFiles created from the directory</returns>
        public static List<DataFile> BuildDataFilesFromDirectory(string directory)
        {
            if (!Directory.Exists(directory))
            {
                throw new Exception("directory does not exist: " + directory);
            }

            var tables = new List<DataFile>();
            foreach (var table in Directory.EnumerateFiles(directory))
            {
                tables.Add(new DataFile(Path.GetFileNameWithoutExtension(table), table));
            }
            foreach (var folder in Directory.EnumerateDirectories(directory))
            {
                foreach (var table in Directory.EnumerateFiles(folder))
                {
                    tables.Add(new DataFile(Path.GetFileNameWithoutExtension(table), table));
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

        public static List<string> GetHeaders(List<DataFile> files)
        {
            var headers = new List<string>();
            foreach (var file in files)
            {
                headers.AddRange(ParseHeadersFromFile(file.FilePath));
            }
            return headers.Distinct().ToList();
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
