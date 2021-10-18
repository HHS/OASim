using System.Collections.Generic;
using System.IO;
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

    public class AggrFieldDescriptor : IDerivedFieldDescriptor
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

    public class FieldDescriptor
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
    }
}
