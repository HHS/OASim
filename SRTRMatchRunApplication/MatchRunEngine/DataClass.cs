using System;
using System.Collections.Generic;

namespace MatchRunEngine
{
    public class DataClasses
    {

        public static readonly string donid = "don_id";
        public static readonly string candid = "cand_id";

        /// <summary>
        /// DonorClass represents a single donor and all of their
        /// input data (id, organ type, and input values - numeric, 
        /// categorical, and boolean)
        /// </summary>
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, string> CategoricalValues
                              , Dictionary<string, bool> BooleanValues
                              , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organType = organType;
                // the ?? null handling allows one to create a new DonorClass instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. DonorClass my_donor = new DonorClass("id", "organType", null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
            }

        }

        /// <summary>
        /// CandidateClass represents a single candidate and all of their
        /// input data (id, organ(s) needed, and input values - numeric, 
        /// categorical, and boolean)
        /// </summary>
        public class CandidateClass : IComparable<CandidateClass>
        {
            public string id { get; set; }
            public List<string> organsNeeded { get; set; } = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public MRFunction.MRResult MatchRunResult { get; set; }

            public CandidateClass(string id
                                  , string[] organsNeeded
                                  , Dictionary<string, double?> NumericValues
                                  , Dictionary<string, string> CategoricalValues
                                  , Dictionary<string, bool> BooleanValues
                                  , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                // the ?? null handling allows one to create a new CandidateClass instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. CandidateClass my_donor = new CandidateClass("id", { "organ" }, null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
            }

            /// <summary>
            /// Compares candidates by tier and then their sort fields
            /// </summary>
            public int CompareTo(CandidateClass other)
            {
                var ret = MatchRunResult.tier.CompareTo(other.MatchRunResult.tier);
                if (ret == 0)
                {
                    for (int i = 0; i < MatchRunResult.sortvalues.Count; i++)
                    {
                        ret = other.MatchRunResult.sortvalues[i].CompareTo(MatchRunResult.sortvalues[i]);
                        if (ret != 0)
                        {
                            return ret;
                        }
                    }
                }
                return ret;
            }
        }

    }
}
