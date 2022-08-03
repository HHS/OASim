using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MatchRunEngine
{
    public class InSetFieldDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }

        public string Table { get; set; }

        public string Key { get; set; }

        public string Set { get; set; }

        public override string ToString() => $"name={Name}, table={Table}, key={Key}, set={Set}";
    }

    public class InSetField : IField
    {
        public string Name { get; set; }

        public string KeyField { get; set; }

        public string SetField { get; set; }

        public Dictionary<string, HashSet<string>> Set { get; set; }

        public InSetField(string name, string key, string set, FileTableDescriptor tabledesc)
        {
            Name = name;
            KeyField = key;
            SetField = set;

            // create set dictionary from the file
            Set = new Dictionary<string, HashSet<string>>();
            var headerfound = false;
            var keyindex = 0;
            var setindex = 0;
            string currentkey = null;
            foreach (var line in File.ReadLines(tabledesc.Path))
            {
                // skip comment and empty lines
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                // split on comma and replace double quotes
                var cells = line.Replace("\"", "").Trim().Split(',');
                // set headers
                if (!headerfound)
                {
                    if (cells.Length != 2 || !cells.Contains(KeyField) || !cells.Contains(SetField))
                    {
                        throw new Exception($"Table {tabledesc.Name} must only contain two columns with the same names as the key and set");
                    }

                    keyindex = Array.IndexOf(cells, KeyField);
                    setindex = Array.IndexOf(cells, SetField);

                    headerfound = true;
                }
                // add data to set based on header
                else
                {
                    var keystring = cells[keyindex];
                    var setstring = cells[setindex];

                    // when the key changes trim excess for that set
                    // assumes the keys in the file are in order
                    if (currentkey == null)
                        currentkey = keystring;
                    else if (currentkey != keystring)
                    {
                        Set[currentkey].TrimExcess();
                        currentkey = keystring;
                    }

                    if (Set.ContainsKey(keystring))
                    {
                        Set[keystring].Add(setstring);
                    }
                    else
                    {
                        Set[keystring] = new HashSet<string>
                        {
                            setstring
                        };
                    }
                }
            }
        }

        /// <summary>
        /// Check to see if a given pair is contained in the field's dictionary. Handles the case where the key is not found.
        /// </summary>
        /// <param name="keyval">The key value to use.</param>
        /// <param name="setval">The set value to check for that key.</param>
        /// <returns></returns>
        public bool Lookup(string keyval, string setval)
        {
            return Set.ContainsKey(keyval) && Set[keyval].Contains(setval);
        }
    }
}
