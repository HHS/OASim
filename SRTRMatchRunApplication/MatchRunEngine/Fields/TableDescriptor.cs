using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    public interface ITableDescriptor
    {
        string Name { get; }
    }

    public class FileTableDescriptor : ITableDescriptor
    {
        public FileTableDescriptor(string name, string path)
        {
            Name = name;
            Path = path;
        }

        public FileTableDescriptor() { }

        public string Name { get; set; }
        public string Path { get; set; }
    }

    public class DbTableDescriptor : ITableDescriptor
    {
        public DbTableDescriptor(string name, string dsnpath, string querypath)
        {
            Name = name;
            DsnPath = dsnpath;
            QueryPath = querypath;
        }

        public DbTableDescriptor() { }

        public string Name { get; set; }
        public string DsnPath { get; set; }
        public string QueryPath { get; set; }
    }

    public class TableDescriptor
    {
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

        // checks if path exists, if not tries to create absolute path using current_directory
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
