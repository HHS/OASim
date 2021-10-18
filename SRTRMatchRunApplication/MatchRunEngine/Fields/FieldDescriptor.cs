using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    public interface IFieldDescriptor
    {
        string Name { get; }
    }

    public class ExpressionFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public string Expression { get; set; }
        public bool SpecificTier { get; set; }
        public override string ToString() => $"name={Name}, expr={Expression}, spectier={SpecificTier}";
    }

    public class LookupFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}";
    }

    public class LookupMultipleFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public string Table { get; set; }
        public string Column { get; set; }
        public string Where { get; set; }
        public override string ToString() => $"name={Name}, table={Table}, column={Column}, condition={Where}";
    }

    public enum AggrType { sum, max, min, mean, median };
    public enum FromType { transplanted_candidates, match_candidates, tier_candidates }

    public class AggrFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public AggrType? Type { get; set; }
        public FromType? From { get; set; }
        public string Where { get; set; }
        public string Expression { get; set; }
        public override string ToString() => $"name={Name}, type={Type}, from={From}, where={Where}, expression={Expression}";
    }

    public enum HLAType { mismatch, screening };

    public class HLACheckFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }
        public HLAType? Type { get; set; }
        public string Table1 { get; set; }
        public string Table2 { get; set; }
        public string Table3 { get; set; }
        public override string ToString() => $"name={Name}, type={Type}";
    }

    public class FieldDescriptor
    {

        public static List<IFieldDescriptor> DeseralizeDerivedInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .WithTagMapping("!lookup", typeof(LookupFieldDescriptor))
                .WithTagMapping("!lookup_multiple", typeof(LookupMultipleFieldDescriptor))
                .WithTagMapping("!aggr", typeof(AggrFieldDescriptor))
                .WithTagMapping("!hlacheck", typeof(HLACheckFieldDescriptor))
                .Build();
            var fields = derived_deserializer.Deserialize<List<IFieldDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<IFieldDescriptor>();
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
    }
}
