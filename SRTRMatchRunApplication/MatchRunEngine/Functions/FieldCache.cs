using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores results of expression evaluations 
    /// </summary>
    public class FieldCache
    {
        public static readonly string delimiter = ",";

        private readonly Dictionary<string, object> values;

        public FieldCache()
        {
            values = new Dictionary<string, object>();
        }

        public void Clear()
        {
            values.Clear();
        }

        public static string CreateKey(IField field, string cand_id, string don_id)
        {
            Type fieldtype = field.GetType();
            string key = string.Join(delimiter, new string[] { field.Name, cand_id, don_id });
            if (fieldtype.Equals(typeof(AggrField)))
                key = string.Join(delimiter, new string[] { field.Name, "_aggr_", don_id });

            return key;
        }

        public bool TryGetValue(IField field, string cand_id, string don_id, out object result)
        {
            var key = CreateKey(field, cand_id, don_id);
            bool value_found = values.TryGetValue(key, out object value);
            result = value;
            return value_found;
        }

        public void Add(IField field, string cand_id, string don_id, object value)
        {
            var key = CreateKey(field, cand_id, don_id);
            values[key] = value;
        }
    }
}
