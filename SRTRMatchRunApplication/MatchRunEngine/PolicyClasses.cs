using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores policy objects
    /// </summary>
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
    }

    /// <summary>
    /// Stores rule objects, associated with a certain policy object
    /// </summary>
    public class RuleClass
    {
        public string Name { get; set; }
        public string DonorFilter { get; set; }
        public List<TierClass> TierList { get; set; }

        public RuleClass(string rulename
                            , string filter
                            , List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilter = filter;
            TierList = new List<TierClass>();
            TierList.AddRange(tiers);
        }

        public RuleClass() { }
    }

    /// <summary>
    /// Stores tier objects, associated with a rule policy
    /// </summary>
    public class TierClass
    {
        public string CandidateFilter { get; set; }
        public List<FieldClasses.NumericField> SortFields { get; set; }

        public TierClass(string filter
                            , List<FieldClasses.NumericField> fields)
        {
            CandidateFilter = filter;
            SortFields = new List<FieldClasses.NumericField>();
            SortFields.AddRange(fields);
        }

        public TierClass() { }
    }
}
