using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class FieldClasses
    {
        public enum DataSource_EnumValues {candidate, donor};
        public abstract class Field
        {
            public string FieldName;
            private string dataSource = "candidate"; 
            public string DataSource { get => dataSource; set => dataSource = value; }
        }

        public class NumericField : Field
        {
            public NumericField(string name=null
                                ,string source=null)
            {
                this.FieldName = name;
                this.DataSource = Enum.Parse(typeof(DataSource_EnumValues), source).ToString();
            }

            // required for yaml deserializer
            public NumericField() { }

        }
        
        public class CategoricalField : Field
        {
            List<string> levels = new List<string>();
            //public List<string> levels;
            public CategoricalField(string name
                                    ,string source
                                    ,string[] level)
            {
                this.FieldName = name;
                this.DataSource = Enum.Parse(typeof(DataSource_EnumValues), source).ToString();
                levels.AddRange(level);
            }
        }
    }

    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<FieldClasses.NumericField, double> NumericValues { get; set; }
            public Dictionary<FieldClasses.CategoricalField, string> CategoricalValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<FieldClasses.NumericField, double> NumericValues
                              , Dictionary<FieldClasses.CategoricalField, string> CategoricalValues)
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
            public Dictionary<FieldClasses.NumericField, double> NumericValues { get; set; }
            public Dictionary<FieldClasses.CategoricalField, string> CategoricalValues { get; set; }
           
            public CandidateClass(string id
                                  ,string[] organsNeeded
                                  ,Dictionary<FieldClasses.NumericField, double> NumericValues
                                  ,Dictionary<FieldClasses.CategoricalField, string> CategoricalValues)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }

        }

    }
}
