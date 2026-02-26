using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    /// <summary>
    /// Interface for the types of table descriptors 
    /// </summary>
    public interface ITableDescriptor
    {
        /// <summary>
        /// The name of the table descriptor
        /// </summary>
        string Name { get; }
    }

    /// <summary>
    /// The descriptor for a table that comes from a file
    /// </summary>
    public class FileTableDescriptor : ITableDescriptor
    {
        /// <summary>
        /// The name of the table
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The path of the table
        /// </summary>
        public string Path { get; set; }
        /// <summary>
        /// The constructor for the file table descriptor
        /// </summary>
        /// <param name="name">The name to use for the descriptor</param>
        /// <param name="path">The file path pointing to the table</param>
        public FileTableDescriptor(string name, string path)
        {
            Name = name;
            Path = path;
        }

        /// <summary>
        /// Empty constuctor for the file table descriptor
        /// </summary>
        public FileTableDescriptor()
        {

        }
    }

    /// <summary>
    /// The descriptor for a table that comes from a database
    /// </summary>
    public class DbTableDescriptor : ITableDescriptor
    {
        /// <summary>
        /// The name of the table
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The path of the DSN file to use for connecting to the database
        /// </summary>
        public string DsnPath { get; set; }
        /// <summary>
        /// The path of the query file to use for running the query
        /// </summary>
        public string QueryPath { get; set; }
        /// <summary>
        /// The constructor for the database table descriptor
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="dsnpath">The path of the dsn file</param>
        /// <param name="querypath">The path of the query file</param>
        public DbTableDescriptor(string name, string dsnpath, string querypath)
        {
            Name = name;
            DsnPath = dsnpath;
            QueryPath = querypath;
        }

        /// <summary>
        /// Empty constructor for the db table descriptor
        /// </summary>
        public DbTableDescriptor()
        {

        }
    }

    /// <summary>
    /// The TableDescriptor class used for parsing and creating TableDescriptors 
    /// </summary>
    public class TableDescriptor
    {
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
            List<ITableDescriptor> fields;
            try
            {
                fields = derived_deserializer.Deserialize<List<ITableDescriptor>>(derived_input);
            }
            catch (Exception e)
            {
                throw new Exception(e + "\n\nError found in tables file " + input);
            }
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
        public static string ReturnFullPath(string path, string current_directory)
        {
            if (File.Exists(path) && Path.IsPathFullyQualified(path))
            {
                return path;
            }
            var spitter = new string[] { "//", "\\", "/", @"\" };
            var location = Path.GetDirectoryName(current_directory).Split(spitter, StringSplitOptions.None);
            var patharray = location.Concat(path.Split(spitter, StringSplitOptions.None)).ToArray();

            if (current_directory.StartsWith('/'))
                patharray[0] = string.Concat('/', patharray[0]);
            else if (current_directory.StartsWith("\\"))
                patharray[0] = string.Concat("//", patharray[0]);

            var newpath = Path.GetFullPath(Path.Combine(patharray));

            return newpath;
        }
    }
}
