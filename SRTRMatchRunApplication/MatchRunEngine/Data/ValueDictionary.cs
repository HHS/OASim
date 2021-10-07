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

        public ValueDictionary(Dictionary<string, double?> NumericValues, Dictionary<string, DateTime?> DatetimeValues, Dictionary<string, string> CategoricalValues, Dictionary<string, bool> BooleanValues, Dictionary<string, string> OriginalFields)
        {
            this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
            this.DatetimeValues = DatetimeValues ?? new Dictionary<string, DateTime?>();
            this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
            this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
            this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
        }

        public void MergeValueDictionaries(ValueDictionary dict_to_merge)
        {
            NumericValues = MergeDictionaries(NumericValues, dict_to_merge.NumericValues);
            DatetimeValues = MergeDictionaries(DatetimeValues, dict_to_merge.DatetimeValues);
            CategoricalValues = MergeDictionaries(CategoricalValues, dict_to_merge.CategoricalValues);
            BooleanValues = MergeDictionaries(BooleanValues, dict_to_merge.BooleanValues);
            OriginalFields = MergeDictionaries(OriginalFields, dict_to_merge.OriginalFields);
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
