using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Serilog;

namespace MatchRunEngine
{
    public class MRFunction
    {
        public static readonly string delimiter = ",";

        public enum OutputType { standard, reqfields, derivedfields, allfields };

        public static FieldCache CandDonValues = new FieldCache();

        /// <summary>
        /// Stores results of expression evaluations 
        /// </summary>
        public class FieldCache
        {
            private readonly Dictionary<string, object> values;

            public FieldCache()
            {
                values = new Dictionary<string, object>();
            }

            public void Clear()
            {
                values.Clear();
            }

            public static string CreateKey(IField field, string cand_id, string don_id)
            {
                Type fieldtype = field.GetType();
                string key = string.Join(delimiter, new string[] { field.Name, cand_id, don_id });
                if (fieldtype.Equals(typeof(AggrField)))
                    key = string.Join(delimiter, new string[] { field.Name, "_aggr_", don_id });

                return key;
            }

            public bool TryGetValue(IField field, string cand_id, string don_id, out object result)
            {
                var key = CreateKey(field, cand_id, don_id);
                bool value_found = values.TryGetValue(key, out object value);
                result = value;
                return value_found;
            }

            public void Add(IField field, string cand_id, string don_id, object value)
            {
                var key = CreateKey(field, cand_id, don_id);
                values[key] = value;
            }
        }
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
                                     + (tier + 1).ToString() + delimiter
                                     + cand_id + delimiter
                                     + rulename + delimiter
                                     + tiername + delimiter
                                     + "\"" + sortfieldstring + "\"" + delimiter
                                     + "\"" + string.Join(", ", sortvalues) + "\"";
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
        public static (List<MRCandidate> parsed_candidates, HashSet<string> null_cand_ids) RunMRFunction(PolicyClass policy
                                                                                                        , List<DataClasses.CandidateClass> candidates
                                                                                                        , DataClasses.DonorClass donor
                                                                                                        , Dictionary<string, IField> FieldList
                                                                                                        , Dictionary<string, ExpressionField> screened_list
                                                                                                        , CancellationToken token = default)
        {
            var parsed_candidates = new List<MRCandidate>();
            var removed_candidates = new List<MRCandidate>();
            var screened_candidates = new List<DataClasses.CandidateClass>();
            var cands_in_tiers = new List<(int tier, DataClasses.CandidateClass cand)>();
            var null_cand_ids = new HashSet<string>();
            CandDonValues.Clear();

            Dictionary<string, int> screening_counts = new Dictionary<string, int>();

            foreach (string key in screened_list.Keys)
            {
                //screening_counts.Add(key, new List<string>());
                screening_counts.Add(key, 0);
            }

            bool screen_passed;
            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                screen_passed = true;
                foreach (var field in screened_list.Values)
                {
                    var candinfo = new { candidate.id, field.Name };
                    if ((field.Expression as MRBooleanExpression).Evaluate(donor, candidate, FieldList, null, ref null_cand_ids))
                    {
                        //screening_counts[field.Key].Add(candidate.id);
                        screening_counts[field.Name] += 1;
                        // TODO: need number for tier, is -1 right?
                        var expression_string = field.ExpressionText;
                        removed_candidates.Add(new MRCandidate(-2, candidate.id, field.Name, expression_string, "", new List<double>()));
                        screen_passed = false;
                        Log.Information("Candidate screened out {@candinfo}", candinfo);
                        break;
                    }
                    Log.Information("Candidate passed screen {@candinfo}", candinfo);
                }
                // all screened fields passed
                if (screen_passed)
                {
                    screened_candidates.Add(candidate);
                }
            }

            null_cand_ids = new HashSet<string>();

            foreach (var Rule in policy.RuleList)
            {
                var doninfo = new { donid = donor.id, filter = Rule.DonorFilterText };
                // the donor matches this rule
                if (Rule.DonorFilter.Evaluate(donor, null, FieldList, null, ref null_cand_ids))
                {
                    Log.Information("Donor matches filter {@doninfo}", doninfo);
                    // go through the candidates and assign them to tiers
                    foreach (var candidate in screened_candidates)
                    {
                        token.ThrowIfCancellationRequested();
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            var candinfo = new { candid = candidate.id, rulename = Rule.Name, rulenum = i };
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, FieldList, screened_candidates, ref null_cand_ids))
                            {
                                Log.Information("Candidate matches filter {@candinfo}", candinfo);
                                cands_in_tiers.Add((i, candidate));
                                null_cand_ids.Remove(candidate.id);
                                break;
                            }
                            Log.Information("Candidate does not match filter {@candinfo}", candinfo);
                        }
                    }
                    // calculate sort fields
                    for (int i = 0; i < Rule.TierList.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var cands = cands_in_tiers.Where(x => x.tier == i).Select(x => x.cand).ToList();
                        if (cands.Count == 0) continue;
                        string sortfieldnames = string.Join(delimiter, Rule.TierList[i].SortFields.Select(x => x.SortNumberText));
                        foreach (var cand in cands)
                        {
                            var cand_sortfields = new List<double>();
                            foreach (var sortfield in Rule.TierList[i].SortFields)
                            {
                                cand_sortfields.Add(sortfield.SortNumber.Evaluate(donor, cand, FieldList, cands, ref null_cand_ids));
                            }
                            parsed_candidates.Add(new MRCandidate(i, cand.id, Rule.Name, Rule.TierList[i].CandidateFilterText, sortfieldnames, cand_sortfields));
                        }
                    }
                    // sort the candidates by their tier and then their sort fields
                    parsed_candidates.Sort();
                    break;
                }
                Log.Information("Donor does not match filter {@doninfo}", doninfo);
            }
            // add the removed patients to the bottom of the sort list
            parsed_candidates.AddRange(removed_candidates);
            // verify that all candidates have been assigned (also means donor has been assigned)
            if ((parsed_candidates.Count + null_cand_ids.Count) != candidates.Count)
            {
                throw new ArgumentException("Error: sorted candidates count doesnt match input candidates count");
            }
            return ValueTuple.Create(parsed_candidates, null_cand_ids);
        }

        /// <summary>
        /// Writes a list of MRCandidate objects to the given file location
        /// </summary>
        public static void WriteCandidatesToFile(List<MRCandidate> candidates, 
                                                List<DataClasses.CandidateClass> candidates2, 
                                                DataClasses.DonorClass donor, 
                                                string output, 
                                                Dictionary<string, IField> FieldList,
                                                Table cand_table,
                                                Table don_table,
                                                OutputType outputType
                                                ,CancellationToken token = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var candidate_output = new List<string>();
            string headers = "ranking,tier,cand_id,rulename,tiername,sortfields,sortvalues,";

            if (outputType == OutputType.reqfields)
            {
                headers += string.Join(',', FieldList.Keys.Where(x => x != DataClasses.candid));
            }
            else if (outputType == OutputType.derivedfields)
            {
                var derivedheaders = FieldList.Where(x => !(x.Value is InputField)).Select(x => x.Key).Where(y => y != DataClasses.candid);
                headers += string.Join(',', derivedheaders);
            }
            else if (outputType == OutputType.allfields)
            {
                var derivedheaders = FieldList.Where(x => x.Key != DataClasses.candid).Where(y => !(y.Value is InputField)).Select(x => x.Key).ToList();
                var inputheaders = Table.ReturnTableColumns(cand_table).Concat(Table.ReturnTableColumns(don_table)).Where(y => y != DataClasses.candid).ToList();
                var anotherlist = inputheaders.Except(derivedheaders).ToList();
                headers += string.Join(',', derivedheaders) + ',';
                headers += string.Join(',', anotherlist);
            };
            candidate_output.Add(headers);

            var null_cand_ids = new HashSet<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                var values = new List<string>();
                foreach (var field in FieldList.Where(x => x.Key != DataClasses.candid))
                {
                    if ((outputType is OutputType.derivedfields) && (field.Value is InputField)) continue;
                    if ((outputType is OutputType.allfields) && (field.Value is InputField)) continue;
                    CandDonValues.TryGetValue(field.Value, candidates[i].cand_id, donor.id, out object value);
                    if (value is null)
                    {
                        if (field.Value is ExpressionField)
                        {
                            var calcfield = field.Value as ExpressionField;
                            if (calcfield.Expression is MRBooleanExpression)
                            {
                                value = (calcfield.Expression as MRBooleanExpression).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                            }
                            else if (calcfield.Expression is MRCategoricalExpression)
                            {
                                value = (calcfield.Expression as MRCategoricalExpression).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                            }
                            else
                                value = (calcfield.Expression as MRNumericExpression).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                        }
                        else if (field.Value is InputField)
                        {
                            if ((field.Value as InputField).Type is DataType.boolean)
                            {
                                value = new MRBooleanExpression(field.Key.ToString()).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                            }
                            else if ((field.Value as InputField).Type is DataType.categorical)
                            {
                                value = new MRCategoricalExpression(field.Key.ToString()).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                            }
                            else
                                value = new MRNumericExpression(field.Key.ToString()).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                        }
                        else if (field.Value is LookupField)
                        {
                            value = new MRCategoricalExpression(field.Key.ToString()).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                        }
                        else if (field.Value is AggrField)
                        {
                            value = null;
                        }
                        else if (field.Value is HLACheckField)
                        {
                            value = new MRNumericExpression(field.Key.ToString()).Evaluate(donor, candidates2[i], FieldList, candidates2, ref null_cand_ids);
                        }
                    }
                    values.Add(value.ToString());
                    CandDonValues.Add(field.Value, candidates[i].cand_id, donor.id, value);
                }
                // add non-calculated input fields
                var candheaders = Table.ReturnTableColumns(cand_table);
                var donheaders = Table.ReturnTableColumns(don_table);
                var inputheaders = candheaders.Concat(donheaders).Where(y => y != DataClasses.candid).ToList();
                foreach (var field in inputheaders)
                {
                    string origval;
                    if (candheaders.Contains(field))
                        origval = cand_table.Values.Rows[i][field].ToString().Trim();
                    else
                        origval = don_table.Values.Rows[0][field].ToString().Trim();

                    values.Add(origval);
                }
                string cand_string = (i + 1).ToString() + delimiter
                     + (candidates[i].tier + 1).ToString() + delimiter
                     + candidates[i].cand_id + delimiter
                     + candidates[i].rulename + delimiter
                     + candidates[i].tiername + delimiter
                     + "\"" + candidates[i].sortfieldstring + "\"" + delimiter
                     + "\"" + string.Join(", ", candidates[i].sortvalues) + "\"" + delimiter
                     + string.Join(',', values);

                candidate_output.Add(cand_string);
            }
            File.WriteAllLines(output, candidate_output);
        }

        public static void WriteNullCandidateIDsToFile(List<string> candidates, string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            using (StreamWriter file = File.CreateText(output))
            {
                string headers = "candidate id";
                file.WriteLine(headers);
                for (int i = 0; i < candidates.Count; i++)
                {
                    file.WriteLine(candidates[i]);
                }
            }
        }
    }
}
