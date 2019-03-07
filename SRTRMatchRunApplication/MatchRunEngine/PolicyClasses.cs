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
    }

    public class RuleClass
    {
        public string Name { get; set; }
        public string DonorFilter { get; set; }
        public List<TierClass> TierList = new List<TierClass>();

        public RuleClass(string rulename
                         ,string filter
                         ,List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilter = filter;
            TierList.AddRange(tiers);
        }
    }

    public class TierClass
    {
        public string CandidateFilter { get; set; }
        public List<FieldClasses.Field> SortFields = new List<FieldClasses.Field>();

        public TierClass(string filter
                         , List<FieldClasses.Field> fields)
        {
            CandidateFilter = filter;
            SortFields.AddRange(fields);
        }
    }


}
