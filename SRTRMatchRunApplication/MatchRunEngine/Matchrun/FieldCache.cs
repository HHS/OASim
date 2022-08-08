using System;
using System.Collections.Generic;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores results of expression evaluations so they can be reused during the matchrun
    /// </summary>
    public class FieldCache
    {
        /// <summary>
        /// The delimiter used to create keys
        /// </summary>
        public static readonly string delimiter = ",";
        /// <summary>
        /// The dictionary of stored values
        /// </summary>
        private readonly Dictionary<(string field, string candid, string donid), object> values;

        /// <summary>
        /// Constructor that creates a new dictionary of values
        /// </summary>
        public FieldCache()
        {
            values = new Dictionary<(string, string, string), object>();
        }

        /// <summary>
        /// Clears the dictonary of values
        /// </summary>
        public void Clear()
        {
            values.Clear();
        }

        /// <summary>
        /// Creates a key used to look up values by combining the field name, cand_id and don_id
        /// </summary>
        /// <param name="field">The name of the field to look up</param>
        /// <param name="cand_id">The candidate id to look up</param>
        /// <param name="don_id">The donor id to look up</param>
        /// <returns>The key to use to get the stored value</returns>
        public static (string, string, string) CreateKey(IField field, string cand_id, string don_id)
        {
            /*
            Type fieldtype = field.GetType();
            string key = string.Join(delimiter, new string[] { field.Name, cand_id, don_id });
            if (fieldtype.Equals(typeof(AggrField)))
                key = string.Join(delimiter, new string[] { field.Name, "_aggr_", don_id });
            */

            var key = (field.Name, cand_id, don_id);
            return key;
        }

        /// <summary>
        /// Checks if the cache has the value and returns it if it does
        /// </summary>
        /// <param name="field">The field to look up</param>
        /// <param name="cand_id">The candidate id to look up</param>
        /// <param name="don_id">The donor id to look up</param>
        /// <param name="result">The value stored in the cache if it exists, null otherwise</param>
        /// <returns>True if the value exists, false otherwise</returns>
        public bool TryGetValue(IField field, string cand_id, string don_id, out object result)
        {
            var key = CreateKey(field, cand_id, don_id);
            bool value_found = values.TryGetValue(key, out object value);
            result = value;
            return value_found;
        }

        /// <summary>
        /// Add or override a new value to the cache
        /// </summary>
        /// <param name="field">The field to add</param>
        /// <param name="cand_id">The candidate id to add</param>
        /// <param name="don_id">The donor id to add</param>
        /// <param name="value">The value of the field to add</param>
        public void Add(IField field, string cand_id, string don_id, object value)
        {
            var key = CreateKey(field, cand_id, don_id);
            values[key] = value;
        }
    }
}
