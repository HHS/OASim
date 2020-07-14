using System;
using System.Collections.Generic;

namespace MatchRunEngine
{
    public class DataClasses
    {

        public static readonly string donid = "don_id";
        public static readonly string candid = "cand_id";
        public static readonly string eventtime = "eventdatetime";

        /// <summary>
        /// Donor represents a single donor and all of their
        /// input data (id, organ type, and input values - numeric, 
        /// categorical, and boolean)
        /// </summary>
        public class Donor
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public Donor(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, string> CategoricalValues
                              , Dictionary<string, bool> BooleanValues
                              , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organType = organType;
                // the ?? null handling allows one to create a new Donor instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. Donor my_donor = new Donor("id", "organType", null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
            }

        }

        /// <summary>
        /// Candidate represents a single candidate and all of their
        /// input data (id, organ(s) needed, and input values - numeric, 
        /// categorical, and boolean)
        /// </summary>
        public class Candidate : IComparable<Candidate>
        {
            public string id { get; set; }
            public List<string> organsNeeded { get; set; } = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public MRFunction.MRResult MatchRunResult { get; set; }

            public Candidate(string id
                                  , string[] organsNeeded
                                  , Dictionary<string, double?> NumericValues
                                  , Dictionary<string, string> CategoricalValues
                                  , Dictionary<string, bool> BooleanValues
                                  , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                // the ?? null handling allows one to create a new Candidate instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. Candidate my_donor = new Candidate("id", { "organ" }, null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
            }

            /// <summary>
            /// Compares candidates by tier and then their sort fields. Either candidate can be null
            /// </summary>
            public int CompareTo(Candidate other)
            {
                int ret;
                if (other.MatchRunResult is null)
                    ret = 1;
                else if (MatchRunResult is null)
                    ret = -1;
                else
                    ret = MatchRunResult.tier.CompareTo(other.MatchRunResult.tier);

                if (ret == 0)
                {
                    for (int i = 0; i < MatchRunResult.sortfields.Count; i++)
                    {
                        ret = other.MatchRunResult.sortfields[i].value.CompareTo(MatchRunResult.sortfields[i].value);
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
