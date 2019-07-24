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
            string file_path = "H:/repositories/SAMs/Gamgee/Scratch_And_Prototypes/Test_Input_Files/derivedfields-tags.yml";
            var input = new StreamReader(file_path);
            var deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionField))
                .WithTagMapping("!lookup", typeof(LookupField))
                .Build();

            var fields = deserializer.Deserialize<object>(input);
            input.Close();
            foreach (var field in (IEnumerable)fields)
            {
                if (field is ExpressionField ef)
                    Console.WriteLine($"Name: {ef.Name}, Expression: {ef.Expression}");
                else if (field is LookupField lf)
                    Console.WriteLine($"Name: {lf.Name}, Table: {lf.Table}, Column: {lf.Column}");
                else throw new ArgumentException(
                    message: "Unknown field type",
                    paramName: nameof(field));
            }
        }
    }

    public interface IDerivedField
    {
        string Name { get; }
    }

    public class ExpressionField : IDerivedField
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, expr={Expression}";
    }

    public class LookupField : IDerivedField
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}";
    }
}
