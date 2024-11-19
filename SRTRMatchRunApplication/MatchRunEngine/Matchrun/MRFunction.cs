using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Serilog;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// The MRFunction class runs the matchrun, saves calculated values and writes the output
    /// </summary>
    public class MRFunction
    {
        /// <summary>
        /// The FieldCache of values saved and reused during the matchrun
        /// </summary>
        public FieldCache CandDonValues { get; set; }

        public bool loginfo {get; set; }

        public CancellationToken cancelToken;


        /// <summary>
        /// Constructor for the MRFunction which creates a new FieldCache
        /// </summary>
        public MRFunction(CancellationToken token = default)
        {
            CandDonValues = new FieldCache();
            loginfo = Log.IsEnabled(Serilog.Events.LogEventLevel.Information);
            cancelToken = token;
        }

        /// <summary>
        ///  Runs the matchrun, saves the result in candidates MatchRunResults and returns the sorted candidates
        /// </summary>
        /// <param name="policySystem">The PolicySystem to use</param>
        /// <param name="candidates">The list of candidates to match to the donor</param>
        /// <param name="donor">The donor to match to the candidates</param>
        /// <param name="Fields">The dictionary of Fields to use</param>
        /// <returns>The list of Candidates sorted by their ranking with their MatchRunResults</returns>
        public List<Candidate> RunMRFunction(PolicySystem policySystem, List<Candidate> candidates, Donor donor, Dictionary<string, IField> Fields)
        {
            CandDonValues.Clear();
            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                foreach (var field in policySystem.Screens)
                {
                    if ((field.Expression as MRBooleanExpression).Evaluate(donor, candidate, candidates, Fields, CandDonValues))
                    {
                        candidate.MatchRunResult = new Screened(field.Name, field.ExpressionText);
                        if (loginfo) Log.Information("Candidate screened out {@candinfo}", new { candidate.Id, field.Name });
                        break;
                    }
                    else if (loginfo) Log.Information("Candidate passed screen {@candinfo}", new { candidate.Id, field.Name });
                }
            }
            cancelToken.ThrowIfCancellationRequested();
            // find filter that matches donor
            Rule rule = null;
            foreach (var Rule in policySystem.Policy.RuleList)
            {
                if (Rule.DonorFilter.Evaluate(donor, null, null, Fields, CandDonValues))
                {
                    if (loginfo) Log.Information("Donor matches filter {@doninfo}", new { donid = donor.Id, filter = Rule.DonorFilterText });
                    rule = Rule;
                    break;
                }
                else if (loginfo) Log.Information("Donor does not match filter {@doninfo}", new { donid = donor.Id, filter = Rule.DonorFilterText });
            }
            if (rule is null) throw new Exception($"Donor {donor.Id} does not match any filters");
            // go through the candidates and assign them to tiers
            var cands_passed_screen = candidates.Where(x => x.MatchRunResult is null || x.MatchRunResult is Null_Data).ToList();
            foreach (var candidate in cands_passed_screen)
            {
                candidate.MatchRunResult = null;
                for (int i = 0; i < rule.TierList.Count; i++)
                {
                    if (rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, candidates, Fields, CandDonValues))
                    {
                        if (loginfo) Log.Information("Candidate matches filter {@candinfo}", new { candid = candidate.Id, rulename = rule.Name, rulenum = i });
                        candidate.MatchRunResult = new PotentialRecipient(i, rule.Name, rule.TierList[i].CandidateFilterText);
                        break;
                    }
                    else if (loginfo) Log.Information("Candidate does not match filter {@candinfo}", new { candid = candidate.Id, rulename = rule.Name, rulenum = i });
                }
            }
            cancelToken.ThrowIfCancellationRequested();
            // verify that all candidates have been assigned
            var unassigned_cands = candidates.Where(x => x.MatchRunResult is null);
            if (unassigned_cands.Any())
            {
                string exception_message = "Error: not all candidates could be assigned. Your policy file is incomplete.";
                exception_message += "Candidate ids: " + string.Join(',', unassigned_cands.Select(x => x.Id));
                throw new ArgumentException(exception_message);
            }
            // calculate sort fields
            var potentialrecipients = cands_passed_screen.Where(x => x.MatchRunResult is PotentialRecipient);
            for (int i = 0; i < rule.TierList.Count; i++)
            {
                foreach (var cand in potentialrecipients.Where(x => (x.MatchRunResult as PotentialRecipient).Tier == i))
                {
                    var sortresults = new List<(string, object)>();
                    foreach (var sortfield in rule.TierList[i].SortFields)
                    {
                        object value;
                        if (sortfield.SortNumber is MRDatetimeExpression)
                            value = (sortfield.SortNumber as MRDatetimeExpression).Evaluate(donor, cand, candidates, Fields, CandDonValues);
                        else if (sortfield.SortNumber is MRNumericExpression)
                            value = (sortfield.SortNumber as MRNumericExpression).Evaluate(donor, cand, candidates, Fields, CandDonValues);
                        else throw new ArgumentException("sort numbers can only be numbers or datetimes: " + sortfield.SortNumberText);

                        sortresults.Add((sortfield.SortNumberText, value));
                    }
                    cand.MatchRunResult = new PotentialRecipient(i, rule.Name, rule.TierList[i].CandidateFilterText, sortresults);
                }
            }
            cancelToken.ThrowIfCancellationRequested();
            // sort the candidates by their tier and then their sort fields
            var offered_cands = potentialrecipients.Select(x => x.MatchRunResult as PotentialRecipient).ToList();
            offered_cands.Sort();
            // set offer numbers and correct tiers so they start at 1 and not 0
            int offernum = 1;
            for (int i = 0; i < offered_cands.Count; i++)
            {
                offered_cands[i].Rank = offernum;
                offered_cands[i].Tier += 1;
                offernum++;
            }
            // order candidates by the sorted list
            int CandOrder(IMRResult result)
            {
                if (result is PotentialRecipient)
                    return (result as PotentialRecipient).Rank;
                else if (result is Screened)
                    return offernum + 1;
                else
                    return offernum + 2;
            }

            return candidates.OrderBy(x => CandOrder(x.MatchRunResult)).ToList();
        }

        /// <summary>
        /// Writes the list of candidates and their values to the output location
        /// </summary>
        /// <param name="candidates">The list of candidates to write out</param>
        /// <param name="Fields">The dictionary of Fields to use</param>
        /// <param name="output">The output location as a string</param>
        /// <param name="token">The optional CancellationToken to stop the writing early</param>
        public static void WriteCandidatesToFile(List<Candidate> candidates,Dictionary<string, IField> Fields, string output, CancellationToken token = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var candidate_output = new List<string>();
            string headers = $"ranking,status,tier,{candid},rulename,tiername,sortfields,sortvalues";
            var delimiter = ",";

            var FieldList = new Dictionary<string, IField>(Fields);
            FieldList.Remove(candid);

            candidate_output.Add(headers);
            // get the values for the headers from each candidate
            int position = 1;
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                var values = new List<string>();
 
                string cand_string = "";
                string cand_status = "";
                // create the output line based on the type of matchrunresult the candidate had
                if (candidate.MatchRunResult is PotentialRecipient)
                {
                    var result = candidate.MatchRunResult as PotentialRecipient;
                    cand_status = "offered";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , result.Tier.ToString()
                            , candidate.Id
                            , result.RuleName
                            , result.TierName
                            , "\"" + string.Join(",", result.SortFields.Select(x => x.name)) + "\""
                            , "\"" + string.Join(",", result.SortFields.Select(x => x.value)) + "\""
                         );
                    if (values.Count > 0) cand_string = string.Join(delimiter, cand_string, string.Join(delimiter, values));
                }
                else if (candidate.MatchRunResult is Screened)
                {
                    var result = candidate.MatchRunResult as Screened;
                    cand_status = "screened";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , ""
                            , candidate.Id
                            , result.FieldName
                            , result.FieldExpression
                            , ""
                            , ""
                         );
                    if (values.Count > 0) cand_string = string.Join(delimiter, cand_string, string.Join(delimiter, values));
                }
                else if (candidate.MatchRunResult is Null_Data)
                {
                    var result = candidate.MatchRunResult as Null_Data;
                    cand_status = "null_data";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , ""
                            , candidate.Id
                            , ""
                            , ""
                            , ""
                            , ""
                         );
                    if (values.Count > 0) cand_string = string.Join(delimiter, cand_string, string.Join(delimiter, values));
                }

                candidate_output.Add(cand_string);

                position++;
            }

            File.WriteAllLines(output, candidate_output);
        }

        /// <summary>
        /// Writes the Null Candidate ids to a file
        /// </summary>
        /// <param name="candidates">The list of candidates to write out</param>
        /// <param name="donor">The donor associated with the null candidates</param>
        /// <param name="output">The location of the output</param>
        public static void WriteNullCandidateIDsToFile(List<string> candidates, string donor, string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            using StreamWriter file = File.AppendText(output);
            if (new FileInfo(output).Length == 0)
            {
                string headers = $"{donid},{candid}";
                file.WriteLine(headers);
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                file.WriteLine(donor + "," + candidates[i]);
            }
        }
    }
}
