using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores policy objects
    /// </summary>
    /// <value>Property <c>Name</c> is the policy name.</value>
    /// <value>Property <c>RuleList</c> is a <c>List<T></c> of type <c>RuleClass</c> (<see cref="RuleClass"/>), that define allocation rules for all donor types. </value>
    public class PolicyClass
    {
        public string Name { get; set; }
        public List<RuleClass> RuleList { get; set; }

        public PolicyClass(string policyname
                           , List<RuleClass> rules)
        {
            Name = policyname;
            RuleList = new List<RuleClass>();
            RuleList.AddRange(rules);
        }

        public PolicyClass() { }


        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        ///<param name="Policy"></param>
        public static List<(string, HashSet<string>)> GetRequiredFields(PolicyClass Policy
                                                                        , List<string> FileColumns)
        {
            List<(string, HashSet<string>)> requiredfields = new List<(string, HashSet<string>)>();
            // parse each Rule in the Policy
            foreach (var Rule in Policy.RuleList)
            {
                // parse the fields in donorfilter
                foreach (var fieldname in Rule.DonorFilter.FieldNames)
                {
                    AddRequiredFields(requiredfields, fieldname, Rule.DonorFilter.CategoricalPairs);
                }
                // parse the Tier list
                foreach (var Tier in Rule.TierList)
                {
                    // parse the fields in the candidatefilter
                    foreach (var fieldname in Tier.CandidateFilter.FieldNames)
                    {
                        AddRequiredFields(requiredfields, fieldname, Tier.CandidateFilter.CategoricalPairs);
                    }
                    // parse the SortNumber field
                    foreach (var Sort in Tier.SortFields)
                    {
                        // parse the SortNumber numeric fields and add them to the required field list
                        foreach (var numericfield in Sort.SortNumber.FieldNames)
                        {
                            AddRequiredFields(requiredfields, numericfield, Tier.CandidateFilter.CategoricalPairs);
                        }
                    }
                }
            }
            // put something in the dictionary for fields from derived field files 
            // so that they don't get marked as numeric fields later
            foreach (string name in FileColumns)
            {
                Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>();
                HashSet<string> hashset = new HashSet<string>
                {
                    "levels"
                };
                dictionary[name] = hashset;
                AddRequiredFields(requiredfields, name, dictionary);
            }
            return requiredfields;
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) to the required field list
        /// </summary>
        private static void AddRequiredFields(List<(string, HashSet<string>)> requiredfields
                                              ,string fieldname 
                                              ,Dictionary<string
                                              ,HashSet<string>> categoricalfields)
        {
            // if it's a new field, add to required fields
            if (!requiredfields.Exists(x => (x.Item1.Equals(fieldname))))
            {
                requiredfields.Add((fieldname, new HashSet<string>()));
            }
            // if it's a categorical field, also add levels
            if (categoricalfields != null && categoricalfields.ContainsKey(fieldname))
            {
                HashSet<string> currentvalues = new HashSet<string>();
                int fieldindex = requiredfields.FindIndex(x => (x.Item1 == fieldname));
                if (categoricalfields.TryGetValue(fieldname, out currentvalues))
                {
                    requiredfields[fieldindex].Item2.UnionWith(currentvalues.Select(x => x.Trim('\'')));
                }
            }
        }
    }

    /// <summary>
    /// Stores a single rule object, associated with a certain policy object (<see cref="PolicyClass"/>)
    /// </summary>
    /// <value>Property <c>Name</c> is the Rule name.</value>
    /// <value>Property <c>DonorFilter</c> is an expression that defines when this rule is to be implemented based on donor characteristics. </value>
    /// <value>Property <c>TierList</c> is a <c>List<T></c> of type <c>TierClass</c> (<see cref="TierClass"/>), that define how the organ is to be allocated to all candidates.</value>
    public class RuleClass
    {
        public string Name { get; set; }
        public MRBooleanExpression DonorFilter { get; set; }
        public List<TierClass> TierList { get; set; }
        
        public RuleClass(string rulename
                         , string filter
                         , List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilter = new MRBooleanExpression(filter);
            TierList = new List<TierClass>();
            TierList.AddRange(tiers);
        }

        public RuleClass() { }
    }

    /// <summary>
    /// Stores a single tier object, associated with a certain rule object (which is associated with a certain policy object) (<see cref="RuleClass"/>)
    /// </summary>
    /// <value>Property <c>CandidateFilter</c> is an expression that defines which candidates the given tier applies to.</value>
    /// <value>Property <c>SortFields</c> is a <c>List<T></c> of type <c>FieldClasses.NumericField</c> (<see cref="FieldClasses.NumericField"/>), used to sort the selected candidates, in the order in which they appear in the list.</value>
    public class TierClass
    {
        public MRBooleanExpression CandidateFilter { get; set; }
        public List<SortClass> SortFields { get; set; }

        public TierClass(string filter
                         , List<SortClass> fields)
        {
            CandidateFilter = new MRBooleanExpression(filter);
            SortFields = new List<SortClass>();
            SortFields.AddRange(fields);
        }

        public TierClass() { }
    }

    public class SortClass
    {
        public MRNumericExpression SortNumber { get; set; }

        public SortClass(string ExpressionString)
        {
            SortNumber = new MRNumericExpression(ExpressionString);
        }

        public SortClass() { }
    }
}
