using System;
using System.Collections.Generic;

namespace MatchRunEngine.Data
{
    public class ValueDictionary
    {
        public Dictionary<string, double?> NumericValues { get; set; }
        public Dictionary<string, DateTime?> DatetimeValues { get; set; }
        public Dictionary<string, string> CategoricalValues { get; set; }
        public Dictionary<string, bool> BooleanValues { get; set; }
        public Dictionary<string, string> OriginalFields { get; set; }

        public ValueDictionary()
        {
            NumericValues = new Dictionary<string, double?>();
            DatetimeValues = new Dictionary<string, DateTime?>();
            CategoricalValues = new Dictionary<string, string>();
            BooleanValues = new Dictionary<string, bool>();
            OriginalFields = new Dictionary<string, string>();
        }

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
    }
}
