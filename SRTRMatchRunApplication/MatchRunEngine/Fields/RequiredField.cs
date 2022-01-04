using System.Collections.Generic;
using System.Linq;

namespace MatchRunEngine
{
    /// <summary>
    /// The RequiredField class contains information about the field and the levels required to exist to run the policy
    /// </summary>
    public class RequiredField
    {
        /// <summary>
        /// The name of the field as defined in the files
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// What type of field it is, such as boolean or numeric
        /// </summary>
        public DataType Type { get; set; }
        /// <summary>
        /// True if user input for categorical field must be found in the policy files
        /// </summary>
        public bool CheckLevels { get; set; } = true;
        /// <summary>
        /// Set of values found for the categorical field in the policy files
        /// </summary>
        public HashSet<string> Levels { get; set; }

        /// <summary>
        /// Constructor for the Required Field 
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="type">The type of the field</param>
        /// <param name="levels">The set of levels for the field found in the data</param>
        public RequiredField(string name, DataType type, HashSet<string> levels)
        {
            Name = name;
            Type = type;
            Levels = levels;
        }

        /// <summary>
        /// Adds the given set of levels to the existing set
        /// </summary>
        /// <param name="levels">The set of levels to add</param>
        public void AddLevels(HashSet<string> levels)
        {
            if (levels != null)
            {
                Levels.UnionWith(levels.Select(x => x.Trim('\'')));
            }
        }

        /// <summary>
        /// Returns a string with the field name, type and if its categorical its levels.
        /// Used to generate the required fields report
        /// </summary>
        /// <param name="source">The source of the field as found by GetFieldSources</param>
        /// <returns>The field information in string format</returns>
        public string ToString(string source)
        {
            if (Type is DataType.categorical)
                return string.Join(',', Name, Type.ToString(), source, "\"" + string.Join(", ", Levels) + "\"", CheckLevels.ToString());
            else
                return string.Join(',', Name, Type.ToString(), source);
        }
    }
}
