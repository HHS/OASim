using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;

namespace FieldExperiments
{
    class FieldExperiments
    {
        static void Main(string[] args)
        {
            // example of parsing the derived fields file
            string derived_path = "../../../../../../Scratch_And_Prototypes/Test_Input_Files/derivedfields-tags.yml";
            var derived_input = new StreamReader(derived_path);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .WithTagMapping("!lookup", typeof(LookupFieldDescriptor))
                .Build();

            var fields = derived_deserializer.Deserialize<List<object>>(derived_input);
            derived_input.Close();
            Console.WriteLine("I parsed these derived field descriptors:\n-----");
            foreach (var field in fields)
            {
                if (field is ExpressionFieldDescriptor ef)
                    Console.WriteLine($"Name: {ef.Name}, Expression: {ef.Expression}");
                else if (field is LookupFieldDescriptor lf)
                    Console.WriteLine($"Name: {lf.Name}, Table: {lf.Table}, Column: {lf.Column}");
                else throw new ArgumentException(
                    message: "Unknown field type",
                    paramName: nameof(field));
            }

            // example of parsing the tables file
            string tables_path = "../../../../../../Scratch_And_Prototypes/Test_Input_Files/tables-tags.yml";
            var tables_input = new StreamReader(tables_path);
            var tables_deserializer = new DeserializerBuilder()
                .WithTagMapping("!file", typeof(FileTableDescriptor))
                .Build();

            var tables = tables_deserializer.Deserialize<List<object>>(tables_input);
            tables_input.Close();
            Console.WriteLine("\nI parsed these table descriptors:\n-----");
            foreach (var table in tables)
            {
                if (table is FileTableDescriptor ft)
                    Console.WriteLine($"Name: {ft.Name}, Path: {ft.Path}");
                else throw new ArgumentException(
                    message: "Unknown field type",
                    paramName: nameof(table));
            }

            // example of parsing derived field descriptors into a single class with nulls
            string derived_notags_path = "../../../../../../Scratch_And_Prototypes/Test_Input_Files/derivedfields-notags.yml";
            var notags_input = new StreamReader(derived_notags_path);
            var deserializer = new Deserializer();
            List<NotagsDescriptor> fields_notags = deserializer.Deserialize<List<NotagsDescriptor>>(notags_input);
            notags_input.Close();
            Console.WriteLine("\nI parsed these notags field descriptors:\n-----");
            foreach (NotagsDescriptor nd in fields_notags) Console.WriteLine(nd);

            // test using a concrete parent class
            // THIS DOES NOT WORK AS WRITTEN
            /*
            string derived_concrete_path = "../../../../../../Scratch_And_Prototypes/Test_Input_Files/derivedfields-notags.yml";
            var concrete_input = new StreamReader(derived_concrete_path);
            List<ConcreteDescriptor> fields_concrete = deserializer.Deserialize<List<ConcreteDescriptor>>(concrete_input);
            concrete_input.Close();
            Console.WriteLine("\nI parsed these concrete field descriptors:\n-----");
            foreach (ConcreteDescriptor cd in fields_concrete) Console.WriteLine(cd);
            */
        }
    }

    public interface IDerivedFieldDescriptor
    {
        string Name { get; }
    }

    public class ExpressionFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, expr={Expression}";
    }

    public class LookupFieldDescriptor : IDerivedFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}";
    }

    public interface ITableDescriptor
    {
        string Name { get; }
    }

    public class FileTableDescriptor : ITableDescriptor
    {
        public string Name { get; set; }
        public string Path { get; set; }
    }

    public class NotagsDescriptor
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public override string ToString() => $"name={Name}, expression={Expression}, table={Table}, Column={Column}";
    }

    public class ConcreteDescriptor
    {
        public string Name { get; set; }
    }

    public class ConcreteExpressionDescriptor : ConcreteDescriptor
    {
        public string Expression { get; set; }
    }

    public class ConcreteLookupDescriptor : ConcreteDescriptor
    {
        public string Table { get; set; }
        public string Column { get; set; }
    }
}
