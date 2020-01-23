using System.Collections.Generic;

namespace MatchRunEngine
{
    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, string> CategoricalValues
                              , Dictionary<string, bool> BooleanValues)
            {
                this.id = id;
                this.organType = organType;
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
            }

        }

        public class CandidateClass
        {
            public string id { get; set; }
            public List<string> organsNeeded = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }

            public CandidateClass(string id
                                  , string[] organsNeeded
                                  , Dictionary<string, double?> NumericValues
                                  , Dictionary<string, string> CategoricalValues
                                  , Dictionary<string, bool> BooleanValues)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
            }

        }

    }
}
