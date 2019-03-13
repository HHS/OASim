using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class PolicyClass
    {
        public string Name { get; set; }
        public List<RuleClass> RuleList = new List<RuleClass>();
    }

    public class RuleClass
    {
        public string Name { get; set; }
        public string DonorFilter { get; set; }
        public List<TierClass> TierList = new List<TierClass>();
    }

    public class TierClass
    {
        public string CandidateFilter { get; set; }
        public List<FieldClasses.NumericField> SortFields = new List<FieldClasses.NumericField>();
    }


}
