using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MatchRunEngine
{
    public interface Field
    {
        string Name { get; }
    }

    public class InputField : Field
    {
        public enum InputType { cand_numeric, cand_categorical, don_numeric, don_categorical };
        public InputType Type { get; set; }
        public string Name { get; set; }
        public InputField(string name, InputType type)
        {
            Name = name;
            Type = type;
        }
    }

    public class ExpressionField : Field
    {
        public string Name { get; set; }
        public MRGenericExpression Expression { get; set; }
        public ExpressionField(string name, MRGenericExpression expression)
        {
            Name = name;
            Expression = expression;
        }
    }

    public class LookupField : Field
    {
        public string Name { get; set; }
        public string Column { get; set; }
        public string TableName { get; set; }
        public LookupField(string name, string column, string table)
        {
            Name = name;
            Column = column;
            TableName = table;
        }
    }

    public class Table
    {
        public string Name { get; set; }
        public DataTable Values { get; set; }
    }

    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organType = organType;
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }
          
        }

        public class CandidateClass
        {
            public string id { get; set; }
            public List<string> organsNeeded = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
           
            public CandidateClass(string id
                                  ,string[] organsNeeded
                                  ,Dictionary<string, double?> NumericValues
                                  ,Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }

        }

    }
}
