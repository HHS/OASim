using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class FieldClasses
    {
        /// <value>Property <c>DataSource_EnumValues</c> lists the available sources of input data</value>
        public enum DataSource_EnumValues {candidate, donor};

        /// <summary>
        /// Abstract <c>Field</c> class; all field classes are derived from here. All "data" will be described and stored in these derived classes. 
        /// </summary>
        /// <value>Property <c>FieldName</c> is the field (column) name.</value>
        /// <value>Property <c>DataSource</c> is the source data table, one of: candidate or donor.</value>
        public abstract class Field
        {
            public string FieldName;
            private string dataSource = "candidate"; 
            public string DataSource { get => dataSource; set => dataSource = value; }
        }

        /// <summary>
        /// Describes numeric columns
        /// </summary>
        /// <value>Property <c>FieldName</c> is the field (column) name.</value>
        /// <value>Property <c>DataSource</c> is the source data table, one of: candidate or donor.</value>
        public class NumericField : Field
        {
            public NumericField(string name
                                ,DataSource_EnumValues source)
            {
                this.FieldName = name;
                this.DataSource = source.ToString();
            }

            // required for yaml deserializer
            public NumericField() { }

        }

        /// <summary>
        /// Describes categorical (factor) columns
        /// </summary>
        /// <value>Property <c>FieldName</c> is the field (column) name.</value>
        /// <value>Property <c>DataSource</c> is the source data table, one of: candidate or donor.</value>
        /// <value>Property <c>levels</c> are all of the levels (defined in the policy <see cref="PolicyClass"/>) for the given <c>DataSource</c> and <c>FieldName</c>.</value>
        public class CategoricalField : Field
        {
            List<string> levels = new List<string>();
            //public List<string> levels;
            public CategoricalField(string name
                                    ,DataSource_EnumValues source
                                    ,string[] level)
            {
                this.FieldName = name;
                this.DataSource = source.ToString();
                levels.AddRange(level);
            }
        }
    }


    public class DataClasses
    {

        /// <summary>
        /// Stores all data from a single donor required by the policy, <see cref="PolicyClass"/>
        /// </summary>
        /// <value>Property <c>id</c> is the donor id.</value>
        /// <value>Property <c>organType</c> is the organ type being allocated.</value>
        /// <value>Property <c>NumericValues</c> holds all donor numeric fields <see cref="FieldClasses.NumericField"/>, and the value(s) associated with this given donor.</value>
        /// <value>Property <c>CategoricalValues</c> holds all donor categorical values <see cref="FieldClasses.CategoricalField"/>, and the value(s) associated with this given donor.</value>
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

        /// <summary>
        /// Stores all data from a single candidate required by the policy, <see cref="PolicyClass"/>
        /// </summary>
        /// <value>Property <c>id</c> is the candidate id.</value>
        /// <value>Property <c>organsNeeded</c> are the organ(s) needed by the candidate.</value>
        /// <value>Property <c>NumericValues</c> holds all candidate numeric values <see cref="FieldClasses.NumericField"/>, and the value(s) associated with this given candidate.</value>
        /// <value>Property <c>CategoricalValues</c> holds all candidate categorical values <see cref="FieldClasses.CategoricalField"/>, and the value(s) associated with this given candidate.</value>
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
