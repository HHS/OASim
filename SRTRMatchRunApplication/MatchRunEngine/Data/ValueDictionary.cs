using System;
using System.Collections.Generic;

namespace MatchRunEngine
{
    /// <summary>
    /// The ValueDictionary class contains dictionaries of different types of values and functions to update them 
    /// </summary>
    public class ValueDictionary
    {
        /// <summary>
        /// The dictionary of numeric values represented as nullable doubles
        /// </summary>
        public Dictionary<string, double?> NumericValues { get; set; }
        /// <summary>
        /// The dictionary of datetime values represented as nullable DateTimes
        /// </summary>
        public Dictionary<string, DateTime?> DatetimeValues { get; set; }
        /// <summary>
        /// The dictionary of categorical values represented as strings 
        /// </summary>
        public Dictionary<string, string> CategoricalValues { get; set; }
        /// <summary>
        /// The dictionary of boolean values represented as bools
        /// </summary>
        public Dictionary<string, bool> BooleanValues { get; set; }
        /// <summary>
        /// The dictionary of unconverted original values represented as strings 
        /// </summary>
        public Dictionary<string, string> OriginalFields { get; set; }

        /// <summary>
        /// A constructor for ValueDictionary that creates new blank dictionaries  
        /// </summary>
        public ValueDictionary()
        {
            NumericValues = new Dictionary<string, double?>();
            DatetimeValues = new Dictionary<string, DateTime?>();
            CategoricalValues = new Dictionary<string, string>();
            BooleanValues = new Dictionary<string, bool>();
            OriginalFields = new Dictionary<string, string>();
        }

        /// <summary>
        /// A constructor for ValueDictionary that allows for passed in dictionaries to be set and creates empty ones for the rest.
        /// </summary>
        /// <param name="NumericValues">A dictionary of nullable doubles or null</param>
        /// <param name="DatetimeValues">A dictionary of nullable datetimes or null</param>
        /// <param name="CategoricalValues">A dictionary of stringss or null</param>
        /// <param name="BooleanValues">A dictionary of booleans or null</param>
        /// <param name="OriginalFields">A dictionary of strings or null</param>
        public ValueDictionary(Dictionary<string, double?> NumericValues, Dictionary<string, DateTime?> DatetimeValues, Dictionary<string, string> CategoricalValues, Dictionary<string, bool> BooleanValues, Dictionary<string, string> OriginalFields)
        {
            this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
            this.DatetimeValues = DatetimeValues ?? new Dictionary<string, DateTime?>();
            this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
            this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
            this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
        }

        /// <summary>
        /// Merges the values with the given ValueDictionary
        /// </summary>
        /// <param name="dict_to_merge">ValueDictionary to merge into the existing one</param>
        public void MergeValueDictionaries(ValueDictionary dict_to_merge)
        {
            NumericValues = MergeDictionaries(NumericValues, dict_to_merge.NumericValues);
            DatetimeValues = MergeDictionaries(DatetimeValues, dict_to_merge.DatetimeValues);
            CategoricalValues = MergeDictionaries(CategoricalValues, dict_to_merge.CategoricalValues);
            BooleanValues = MergeDictionaries(BooleanValues, dict_to_merge.BooleanValues);
            OriginalFields = MergeDictionaries(OriginalFields, dict_to_merge.OriginalFields);
        }

        /// <summary>
        /// Merges two given two dictionaries of any type into one and returns it
        /// </summary>
        /// <typeparam name="T">Any type of value, for ex string or double</typeparam>
        /// <param name="dict1">The dictionary to merge values into</param>
        /// <param name="dict2">The dictionary that contains the values to be merged</param>
        /// <returns>dict1 with values merged from dict2</returns>
        public static Dictionary<string, T> MergeDictionaries<T>(Dictionary<string, T> dict1, Dictionary<string, T> dict2)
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
        /// Returns a list of keys from the given ValueDictionary
        /// </summary>
        /// <param name="dictionary">A ValueDictionary to parse for keys</param>
        /// <returns>the list of keys</returns>
        public static List<string> GetListOfKeys(ValueDictionary dictionary)
        {
            var keys = new List<string>();
            keys.AddRange(dictionary.BooleanValues.Keys);
            keys.AddRange(dictionary.CategoricalValues.Keys);
            keys.AddRange(dictionary.DatetimeValues.Keys);
            keys.AddRange(dictionary.NumericValues.Keys);

            return keys;
        }


        /// <summary>
        /// Creates a ValueDictionary filled with null values for the given list of required fields
        /// </summary>
        /// <param name="fields">The list of required fields to parse</param>
        /// <returns>The ValueDictionary created from the list</returns>
        /// <exception cref="NotImplementedException">thrown if the type of field is not implemented</exception>
        public static ValueDictionary CreateNullDictionary(List<RequiredField> fields)
        {
            var dict = new ValueDictionary();
            foreach (var field in fields)
            {
                switch (field.Type)
                {
                    case DataType.categorical:
                        dict.CategoricalValues.Add(field.Name, null);
                        break;
                    case DataType.numeric:
                        dict.NumericValues.Add(field.Name, null);
                        break;
                    case DataType.boolean:
                        dict.BooleanValues.Add(field.Name, false);
                        break;
                    case DataType.datetime:
                        dict.DatetimeValues.Add(field.Name, null);
                        break;
                    default:
                        throw new NotImplementedException();
                }
            }
            return dict;
        }
    }
}
