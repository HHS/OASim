using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class DataClasses
    {
        public enum DataSource_EnumValues {candidate, donor};
        public abstract class Field
        {
            public string FieldName;
            public string DataSource; 
        }

        public class NumericField : Field
        {
            public NumericField(string name
                                ,string source)
            {
                this.FieldName = name;
                this.DataSource = Enum.Parse(typeof(DataSource_EnumValues), source).ToString();
            }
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
}
