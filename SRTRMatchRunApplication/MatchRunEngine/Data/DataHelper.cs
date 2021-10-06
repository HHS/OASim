using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Table;

namespace MatchRunEngine
{
    public class DataHelper
    {
        public struct Dictionaries
        {
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, DateTime?> DatetimeValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }
        }

        public static Dictionary<string,T> MergeDictionaries<T>(Dictionary<string, T> dict1, Dictionary<string, T> dict2)
        {
            foreach (var entry in dict2)
            {
                if (dict1.ContainsKey(entry.Key))
                {
                    dict1[entry.Key] = entry.Value;
                }
                else
                {
                    dict1.Add(entry.Key, entry.Value);
                }
            }

            return dict1;
        }

        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        public static Dictionaries ParsePatientRow(string patid, DataTable table, int rowindex, Dictionary<string, RequiredField> requiredfields, bool allfields)
        {
            var dictionaries = new Dictionaries
            {
                NumericValues = new Dictionary<string, double?>(),
                DatetimeValues = new Dictionary<string, DateTime?>(),
                CategoricalValues = new Dictionary<string, string>(),
                BooleanValues = new Dictionary<string, bool>(),
                OriginalFields = new Dictionary<string, string>()
            };
            foreach (DataColumn col in table.Columns)
            {
                if (requiredfields.ContainsKey(col.ColumnName))
                {
                    var origval = table.Rows[rowindex][col.ColumnName];
                    var value = origval.ToString().Trim();
                    if (allfields)
                        dictionaries.OriginalFields.Add(col.ColumnName, value);
                    if (value == "") value = "NULL";
                    ParseField(patid, value, requiredfields[col.ColumnName], dictionaries);
                }
            }
            return dictionaries;
        }


        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        private static void ParseField(string id, string file_value, RequiredField requiredfield, Dictionaries dictionaries)
        {
            // check for null value
            if (file_value == "NULL")
            {
                if (requiredfield.Type == DataType.numeric)
                {
                    dictionaries.NumericValues.Add(requiredfield.Name, null);
                }
                else if (requiredfield.Type == DataType.datetime)
                {
                    dictionaries.DatetimeValues.Add(requiredfield.Name, null);
                }
                else if (requiredfield.Type == DataType.categorical)
                {
                    dictionaries.CategoricalValues.Add(requiredfield.Name, null);
                }
                else
                {
                    dictionaries.BooleanValues.Add(requiredfield.Name, false);
                }
            }
            else
            {
                if (requiredfield.Type == DataType.numeric)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.NumericValues.Add(requiredfield.Name, numeric_value);
                }
                else if (requiredfield.Type == DataType.datetime)
                {
                    if (!DateTime.TryParse(file_value, out DateTime datetime_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an unparsable value of " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.DatetimeValues.Add(requiredfield.Name, datetime_value);

                }
                else if (requiredfield.Type == DataType.categorical)
                {
                    if (requiredfield.checkLevels && !requiredfield.Levels.Contains(file_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.CategoricalValues.Add(requiredfield.Name, file_value);
                }
                else
                {
                    var boolval = file_value.ToLower() switch
                    {
                        "1" => true,
                        "0" => false,
                        "t" => true,
                        "f" => false,
                        _ => Convert.ToBoolean(file_value),
                    };
                    dictionaries.BooleanValues.Add(requiredfield.Name, boolval);
                }
            }
        }
    }
}
