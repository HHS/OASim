using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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

    public class AggrFieldDescriptor: IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public enum AgrrType { sum, max, min, mean, median };
        public AgrrType Type { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, type={Type}, expression={Expression}";
    }

    public class HLACheckFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public enum HLAType { unspecified, mismatch, screening };
        public HLAType Type { get; set; }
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
            var fields = new List<IDerivedFieldDescriptor>();
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .WithTagMapping("!lookup", typeof(LookupFieldDescriptor))
                .WithTagMapping("!aggr", typeof(AggrFieldDescriptor))
                .WithTagMapping("!hlacheck", typeof(HLACheckFieldDescriptor))
                .Build();
            fields = derived_deserializer.Deserialize<List<IDerivedFieldDescriptor>>(derived_input);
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
            var current_directory = Path.GetDirectoryName(input);
            foreach (var field in fields)
            {
                if (field is FileTableDescriptor)
                {
                    (field as FileTableDescriptor).Path = ReturnFullPath((field as FileTableDescriptor).Path, current_directory);
                }
                else if (field is DbTableDescriptor)
                {
                    (field as DbTableDescriptor).DsnPath = ReturnFullPath((field as DbTableDescriptor).DsnPath, current_directory);
                    (field as DbTableDescriptor).QueryPath = ReturnFullPath((field as DbTableDescriptor).QueryPath, current_directory);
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

        private static string ReturnFullPath(string path, string current_directory)
        {
            var created_filepath = Path.GetFullPath(Path.Combine(current_directory, path));
            if (File.Exists(created_filepath))
            {
                return created_filepath;
            }
            return path;
        }
    }
}
