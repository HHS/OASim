using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    public interface IDerivedFieldDescriptor
    {
        string Name { get; }
    }

    public class ExpressionFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public bool SpecificTier { get; set; }
        public override string ToString() => $"name={Name}, expr={Expression}, spectier={SpecificTier}";
    }

    public class LookupFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}";
    }

    public class LookupMultipleFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public string Where { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}, condition={Where}";
    }

    public class AggrFieldDescriptor: IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public enum AggrType { sum, max, min, mean, median };
        public AggrType? Type { get; set; }
        public enum FromType { transplanted_candidates, match_candidates, tier_candidates }
        public FromType? From { get; set; }
        public string Where { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, type={Type}, from={From}, where={Where}, expression={Expression}";
    }

    public class HLACheckFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public enum HLAType { mismatch, screening };
        public HLAType? Type { get; set; }
        public string Table1 { get; set; }
        public string Table2 { get; set; }
        public string Table3 { get; set; }
        public override string ToString() => $"name={Name}, type={Type}";
    }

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

    public class DescriptorClass
    {
        public static List<IDerivedFieldDescriptor> DeseralizeDerivedInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .WithTagMapping("!lookup", typeof(LookupFieldDescriptor))
                .WithTagMapping("!lookup_multiple", typeof(LookupMultipleFieldDescriptor))
                .WithTagMapping("!aggr", typeof(AggrFieldDescriptor))
                .WithTagMapping("!hlacheck", typeof(HLACheckFieldDescriptor))
                .Build();
            var fields = derived_deserializer.Deserialize<List<IDerivedFieldDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<IDerivedFieldDescriptor>();
            return fields;
        }

        public static List<ExpressionFieldDescriptor> DeseralizeScreenedInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .Build();
            var fields = derived_deserializer.Deserialize<List<ExpressionFieldDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<ExpressionFieldDescriptor>();
            return fields;
        }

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
