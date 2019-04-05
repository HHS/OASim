using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace MatchRunEngine
{
    public class MRFunction
    {
        private static string delimiter = ",";
        /// <summary>
        /// Class to save candidates and their sort information for output
        /// </summary>
        public class MRCandidate
        {
            public int tier { get; set; }
            public string cand_id { get; set; }
            public string rulename { get; set; }
            public string tiername { get; set; }
            public string sortfieldstring { get; set; }
            public List<double> sortvalues { get; set; }

            public MRCandidate(int tier
                            , string cand_id
                            , string rulename
                            , string tiername
                            , string sortfieldstring
                            , List<double> sortvalues)
            {
                this.tier = tier;
                this.cand_id = cand_id;
                this.rulename = rulename;
                this.tiername = tiername;
                this.sortfieldstring = sortfieldstring;
                this.sortvalues = sortvalues;
            }

            /// <summary>
            /// Creates a string from the MRCandidate object and its rank
            /// </summary>
            public string ConvertToString(int rank)
            {
                string cand_string = (rank + 1).ToString() + delimiter
                                     + (this.tier + 1).ToString() + delimiter
                                     + this.cand_id + delimiter
                                     + this.rulename + delimiter
                                     + this.tiername + delimiter
                                     + "\"" + this.sortfieldstring + "\"" + delimiter
                                     + "\"" + string.Join(",", this.sortvalues) + "\"";
                return cand_string;
            }

        }

        /// <summary>
        /// Returns a sorted list of candidates based on the donor and policy
        /// </summary>
        public List<MRCandidate> RunMRFunction(PolicyClass policy
                                          , List<DataClasses.CandidateClass> candidates
                                          , DataClasses.DonorClass donor)
        {
            List<MRCandidate> parsed_candidates = new List<MRCandidate>();
            foreach (var Rule in policy.RuleList)
            {
                // the donor matches this rule
                if (Rule.DonorFilter.Evaluate(donor, null))
                {
                    // go through the candidates and assign them to tiers
                    foreach (DataClasses.CandidateClass candidate in candidates)
                    {
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate))
                            {
                                string tierfilter = Rule.TierList[i].CandidateFilter.ParserExpression.ParsedExpression.ToString();
                                List<double> cand_sortfields = new List<double>();
                                string sortfieldnames = "";
                                foreach (var sortfield in Rule.TierList[i].SortFields)
                                {
                                    cand_sortfields.Add(sortfield.SortNumber.Evaluate(donor, candidate));
                                    sortfieldnames = sortfieldnames + sortfield.SortNumber.ParserExpression.ParsedExpression.ToString() + delimiter;
                                }
                                sortfieldnames = sortfieldnames.TrimEnd(',');
                                parsed_candidates.Add(new MRCandidate(i, candidate.id, Rule.Name, tierfilter, sortfieldnames, cand_sortfields));
                                break;
                            }
                        }
                    }
                    // sort the candidates by their tier and then their sort fields
                    parsed_candidates.Sort(delegate (MRCandidate x, MRCandidate y)
                    {
                        var ret = x.tier.CompareTo(y.tier);
                        if (ret == 0)
                        {
                            for (int i = 0; i < x.sortvalues.Count; i++)
                            {
                                if ((x.sortfieldstring != y.sortfieldstring) && (x.sortvalues.Count != y.sortvalues.Count))
                                {
                                    throw new ArgumentException("Error: " + x.cand_id + " and " + y.cand_id + " should have the same sort string and count");
                                }
                                ret = y.sortvalues[i].CompareTo(x.sortvalues[i]);
                                if (ret != 0)
                                {
                                    return ret;
                                }
                            }
                        }
                        return ret;
                    });
                    break;
                }
            }
            return parsed_candidates;
        }

        /// <summary>
        /// Writes a list of MRCandidate objects to the given file location
        /// </summary>
        public void WriteCandidatesToFile(List<MRCandidate> candidates, string output)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            using (System.IO.StreamWriter file = System.IO.File.CreateText(output))
            {
                string headers = "ranking,tier,cand_id,rulename,tiername,sortfields,sortvalues";
                file.WriteLine(headers);
                for (int i = 0; i < candidates.Count; i++)
                {
                    file.WriteLine(candidates[i].ConvertToString(i));
                }
            }

        }
    }
}
