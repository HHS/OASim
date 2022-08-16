using System.Collections.Generic;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores results of expression evaluations so they can be reused during the matchrun
    /// </summary>
    public class FieldCache
    {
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
        /// Checks if the cache has the value and returns it if it does
        /// </summary>
        /// <param name="field">The field to look up</param>
        /// <param name="cand_id">The candidate id to look up</param>
        /// <param name="don_id">The donor id to look up</param>
        /// <param name="result">The value stored in the cache if it exists, null otherwise</param>
        /// <returns>True if the value exists, false otherwise</returns>
        public bool TryGetValue(IField field, string cand_id, string don_id, out object result)
        {
            bool value_found = values.TryGetValue((field.Name, cand_id, don_id), out object value);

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
            values[(field.Name, cand_id, don_id)] = value;
        }
    }
}
