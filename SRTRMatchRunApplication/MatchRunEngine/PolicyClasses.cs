using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class PolicyClass
    {
        public string Name { get; set; }
        public List<RuleClass> RuleList = new List<RuleClass>();

        public PolicyClass(string policyname
                           , List<RuleClass> rules)
        {
            Name = policyname;
            RuleList.AddRange(rules);
        }

        public PolicyClass() { }
    }

    public class RuleClass
    {
        public string Name { get; set; }
        public string DonorFilter { get; set; }
        public List<TierClass> TierList = new List<TierClass>();

        public RuleClass(string rulename
                         , string filter
                         , List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilter = filter;
            TierList.AddRange(tiers);
        }

        public RuleClass() { }
    }

    public class TierClass
    {
        public string CandidateFilter { get; set; }
        public List<FieldClasses.NumericField> SortFields = new List<FieldClasses.NumericField>();

        public TierClass(string filter
                         , List<FieldClasses.NumericField> fields)
        {
            CandidateFilter = filter;
            SortFields.AddRange(fields);
        }

        public TierClass() { }
    }


}
