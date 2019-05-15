using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Data;

namespace MatchRunEngine
{
    public class MRFunction
    {
        private static string delimiter = ",";
        /// <summary>
        /// Class to save candidates and their sort information for output
        /// </summary>
        public class MRCandidate : IComparable<MRCandidate>
        {
            public int tier { get; set; }
            public string cand_id { get; set; }
            public string rulename { get; set; }
            public string tiername { get; set; }
            public string sortfieldstring { get; set; }
            public List<double> sortvalues { get; set; }

            public MRCandidate(int tier
                               ,string cand_id
                               ,string rulename
                               ,string tiername
                               ,string sortfieldstring
                               ,List<double> sortvalues)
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

            /// <summary>
            /// Compares candidates by tier and then their sort fields
            /// </summary>
            public int CompareTo(MRCandidate other)
            {
                var ret = this.tier.CompareTo(other.tier);
                if (ret == 0)
                {
                    for (int i = 0; i < this.sortvalues.Count; i++)
                    {
                        ret = other.sortvalues[i].CompareTo(this.sortvalues[i]);
                        if (ret != 0)
                        {
                            return ret;
                        }
                    }
                }
                return ret;            
            }
        }

        /// <summary>
        /// Returns a sorted list of candidates based on the donor and policy
        /// </summary>
        public static List<MRCandidate> RunMRFunction(PolicyClass policy
                                                      , List<DataClasses.CandidateClass> candidates
                                                      , DataClasses.DonorClass donor
                                                      , HashSet<Field> FieldList
                                                      , Dictionary<string, string> screened_list)
        {
            var parsed_candidates = new List<MRCandidate>();
            var removed_candidates = new List<MRCandidate>();
            var screened_candidates = new List<DataClasses.CandidateClass>();
            bool screen_passed;
            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                screen_passed = true;
                foreach (var field in screened_list)
                {
                    var screened_expression = new MRBooleanExpression(field.Value);
                    if (screened_expression.Evaluate(donor, candidate, FieldList))
                    {
                        // TODO: need number for tier, is -1 right?
                        removed_candidates.Add(new MRCandidate(-2, candidate.id, field.Key, field.Value, "", new List<double>()));
                        screen_passed = false;
                        break;
                    }
                }
                // all screened fields passed
                if (screen_passed)
                {
                    screened_candidates.Add(candidate);
                }
            }

            foreach (var Rule in policy.RuleList)
            {
                // the donor matches this rule
                if (Rule.DonorFilter.Evaluate(donor, null, FieldList))
                {
                    // go through the candidates and assign them to tiers
                    foreach (DataClasses.CandidateClass candidate in screened_candidates)
                    {
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, FieldList))
                            {
                                string tierfilter = Rule.TierList[i].CandidateFilter.ParserExpression.ParsedExpression.ToString();
                                List<double> cand_sortfields = new List<double>();
                                string sortfieldnames = "";
                                foreach (var sortfield in Rule.TierList[i].SortFields)
                                {
                                    cand_sortfields.Add(sortfield.SortNumber.Evaluate(donor, candidate, FieldList));
                                    sortfieldnames = sortfieldnames + sortfield.SortNumber.ParserExpression.ParsedExpression.ToString() + delimiter;
                                }
                                sortfieldnames = sortfieldnames.TrimEnd(',');
                                parsed_candidates.Add(new MRCandidate(i, candidate.id, Rule.Name, tierfilter, sortfieldnames, cand_sortfields));
                                break;
                            }
                        }
                    }
                    // sort the candidates by their tier and then their sort fields
                    parsed_candidates.Sort();
                    break;
                }
            }
            // add the removed patients to the bottom of the sort list
            parsed_candidates.AddRange(removed_candidates);
            // verify that all candidates have been assigned (also means donor has been assigned)
            if (parsed_candidates.Count != candidates.Count)
            {
                List<string> missed_candidates = candidates.Select(x => x.id).Except(parsed_candidates.Select(x => x.cand_id)).ToList();
                throw new ArgumentException("Error: sorted candidates count doesnt match input candidates count");
            }
            return parsed_candidates;
        }

        /// <summary>
        /// Writes a list of MRCandidate objects to the given file location
        /// </summary>
        public static void WriteCandidatesToFile(List<MRCandidate> candidates, string output)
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
