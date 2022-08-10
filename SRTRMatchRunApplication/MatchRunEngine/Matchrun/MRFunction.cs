using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Serilog;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.FieldCache;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the types of output allowed by the system which determines the fields that get parsed and calculated
    /// </summary>
    public enum OutputType { standard, reqfields, derivedfields, allfields };

    /// <summary>
    /// The MRFunction class runs the matchrun, saves calculated values and writes the output
    /// </summary>
    public class MRFunction
    {
        /// <summary>
        /// The FieldCache of values saved and reused during the matchrun
        /// </summary>
        public FieldCache CandDonValues { get; set; }

        /// <summary>
        /// Constructor for the MRFunction which creates a new FieldCache
        /// </summary>
        public MRFunction()
        {
            CandDonValues = new FieldCache();
        }

        /// <summary>
        ///  Runs the matchrun, saves the result in candidates MatchRunResults and returns the sorted candidates
        /// </summary>
        /// <param name="policySystem">The PolicySystem to use</param>
        /// <param name="candidates">The list of candidates to match to the donor</param>
        /// <param name="donor">The donor to match to the candidates</param>
        /// <param name="Fields">The dictionary of Fields to use</param>
        /// <param name="token">The optional CancellationToken to stop the run early</param>
        /// <returns>The list of Candidates sorted by their ranking with their MatchRunResults</returns>
        public List<Candidate> RunMRFunction(PolicySystem policySystem, List<Candidate> candidates, Donor donor, Dictionary<string, IField> Fields, CancellationToken token = default)
        {
            CandDonValues.Clear();
            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                foreach (var field in policySystem.Screens)
                {
                    if ((field.Expression as MRBooleanExpression).Evaluate(donor, candidate, candidates, Fields, CandDonValues))
                    {
                        candidate.MatchRunResults[donor.Id] = new Screened(field.Name, field.ExpressionText);
                        if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                        {
                            Log.Information("Candidate screened out {@candinfo}", new { candidate.Id, field.Name });
                        }
                        break;
                    }
                    if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                    {
                        Log.Information("Candidate passed screen {@candinfo}", new { candidate.Id, field.Name });
                    }
                }
            }
            // find filter that matches donor
            foreach (var Rule in policySystem.Policy.RuleList)
            {
                if (Rule.DonorFilter.Evaluate(donor, null, null, Fields, CandDonValues))
                {
                    if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                    {
                        Log.Information("Donor matches filter {@doninfo}", new { donid = donor.Id, filter = Rule.DonorFilterText });
                    }
                    // go through the candidates and assign them to tiers
                    var cands_passed_screen = candidates.Where(x => !x.MatchRunResults.ContainsKey(donor.Id) || x.MatchRunResults[donor.Id] is Null_Data).ToList();
                    foreach (var candidate in cands_passed_screen)
                    {
                        token.ThrowIfCancellationRequested();
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, candidates, Fields, CandDonValues))
                            {
                                if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                                {
                                    Log.Information("Candidate matches filter {@candinfo}", new { candid = candidate.Id, rulename = Rule.Name, rulenum = i });
                                }
                                candidate.MatchRunResults[donor.Id] = new PotentialRecipient(i, Rule.Name, Rule.TierList[i].CandidateFilterText);
                                break;
                            }
                            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                            {
                                Log.Information("Candidate does not match filter {@candinfo}", new { candid = candidate.Id, rulename = Rule.Name, rulenum = i });
                            }
                        }
                    }
                    // calculate sort fields
                    for (int i = 0; i < Rule.TierList.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var cands = cands_passed_screen.Where(x => (x.MatchRunResults[donor.Id] is PotentialRecipient) && (x.MatchRunResults[donor.Id] as PotentialRecipient).Tier == i).ToList();
                        if (cands.Count() == 0) continue;
                        foreach (var cand in cands)
                        {
                            var sortresults = new List<(string, object)>();
                            foreach (var sortfield in Rule.TierList[i].SortFields)
                            {
                                object value;
                                if (sortfield.SortNumber is MRDatetimeExpression)
                                    value = (sortfield.SortNumber as MRDatetimeExpression).Evaluate(donor, cand, candidates, Fields, CandDonValues);
                                else if (sortfield.SortNumber is MRNumericExpression)
                                    value = (sortfield.SortNumber as MRNumericExpression).Evaluate(donor, cand, candidates, Fields, CandDonValues);
                                else throw new ArgumentException("sort numbers can only be numbers or datetimes: " + sortfield.SortNumberText);

                                sortresults.Add((sortfield.SortNumberText, value));
                            }
                            cand.MatchRunResults[donor.Id] = new PotentialRecipient(i, Rule.Name, Rule.TierList[i].CandidateFilterText, sortresults);
                        }
                    }
                    // verify that all candidates have been assigned (also means donor has been assigned)
                    var unassigned_cands = candidates.Where(x => !x.MatchRunResults.ContainsKey(donor.Id));
                    if (unassigned_cands.Any())
                    {
                        string exception_message = "Error: not all candidates could be assigned. Your policy file is incomplete.";
                        exception_message += "Candidate ids: " + string.Join(',', unassigned_cands.Select(x => x.Id));
                        throw new ArgumentException(exception_message);
                    }
                    // sort the candidates by their tier and then their sort fields
                    var offered_cands = candidates.Where(x => x.MatchRunResults[donor.Id] is PotentialRecipient).Select(x => x.MatchRunResults[donor.Id]).ToList();
                    offered_cands.Sort();
                    // set offer numbers and correct tiers so they start at 1 and not 0
                    int offernum = 1;
                    for (int i = 0; i < offered_cands.Count(); i++)
                    {
                        (offered_cands[i] as PotentialRecipient).Rank = offernum;
                        (offered_cands[i] as PotentialRecipient).Tier += 1;
                        offernum++;
                    }
                    // add screened and null cands to the sorted list
                    offered_cands.AddRange(candidates.Where(x => x.MatchRunResults[donor.Id] is Screened).Select(x => x.MatchRunResults[donor.Id]));
                    offered_cands.AddRange(candidates.Where(x => x.MatchRunResults[donor.Id] is Null_Data).Select(x => x.MatchRunResults[donor.Id]));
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
                    candidates = candidates.OrderBy(x => CandOrder(x.MatchRunResults[donor.Id])).ToList();
                    break;
                }
                if (Log.IsEnabled(Serilog.Events.LogEventLevel.Information))
                {
                    Log.Information("Donor does not match filter {@doninfo}", new { donid = donor.Id, filter = Rule.DonorFilterText });
                }
            }
            return candidates;
        }

        /// <summary>
        /// Writes the list of candidates and their values to the output location
        /// </summary>
        /// <param name="candidates">The list of candidates to write out</param>
        /// <param name="donor">The donor to use for getting values</param>
        /// <param name="Fields">The dictionary of Fields to use</param>
        /// <param name="outputType">The type of output requested</param>
        /// <param name="output">The output location as a string</param>
        /// <param name="token">The optional CancellationToken to stop the writing early</param>
        public void WriteCandidatesToFile(List<Candidate> candidates,Donor donor,Dictionary<string, IField> Fields,OutputType outputType,string output, CancellationToken token = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var candidate_output = new List<string>();
            string headers = "ranking,status,tier,cand_id,rulename,tiername,sortfields,sortvalues";

            var FieldList = new Dictionary<string, IField>(Fields);
            FieldList.Remove(candid);
            // get the right set of headers to use based on the type of output
            if (outputType == OutputType.reqfields)
            {
                List<string> derivedcalcheaders = FieldList.Where(y => !(y.Value is InputField)).Select(x => x.Key).ToList();
                List<string> derivedinputheaders = FieldList.Where(y => y.Value is InputField).Select(x => x.Key).ToList();
                if (derivedcalcheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedcalcheaders);
                if (derivedinputheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedinputheaders);
            }
            else if (outputType == OutputType.derivedfields)
            {
                List<string> derivedheaders = FieldList.Where(x => !(x.Value is InputField)).Select(x => x.Key).ToList();
                if (derivedheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedheaders);
            }
            else if (outputType == OutputType.allfields)
            {
                List<string> derivedcalcheaders = FieldList.Where(y => !(y.Value is InputField)).Select(x => x.Key).ToList();
                List<string> derivedinputheaders = FieldList.Where(y => y.Value is InputField).Select(x => x.Key).ToList();
                List<string> originputheaders = candidates[0].Dictionaries.OriginalFields.Keys.Concat(donor.Dictionaries.OriginalFields.Keys).Where(y => y != candid).Except(derivedinputheaders).ToList();
                if (derivedcalcheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedcalcheaders);
                if (derivedinputheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedinputheaders);
                if (originputheaders.Count > 0) headers += delimiter + string.Join(delimiter, originputheaders);
            };
            candidate_output.Add(headers);
            // get the values for the headers from each candidate
            int position = 1;
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                var values = new List<string>();
                if (outputType != OutputType.standard) {
                    // get non-input values
                    foreach (var field in FieldList.Where(y => !(y.Value is InputField)))
                    {
                        var value = GetCalculatedValue(field.Value, donor, candidate, FieldList, candidates);
                        values.Add(value);
                    }
                    // get calculated input values
                    if (outputType != OutputType.derivedfields) {
                        foreach (var field in FieldList.Where(y => y.Value is InputField))
                        {
                            var value = GetCalculatedValue(field.Value, donor, candidate, FieldList, candidates);
                            values.Add(value);
                        }
                    }
                    // get non-calculated input values
                    if (outputType == OutputType.allfields) {
                        foreach (var field in candidate.Dictionaries.OriginalFields.Where(y => y.Key != candid).Where(x => !FieldList.ContainsKey(x.Key)))
                        {
                            values.Add(field.Value);
                        }
                        foreach (var field in donor.Dictionaries.OriginalFields.Where(x => !FieldList.ContainsKey(x.Key)))
                        {
                            values.Add(field.Value);
                        }
                    }
                }

                string cand_string = "";
                string cand_status = "";
                // create the output line based on the type of matchrunresult the candidate had
                if (candidate.MatchRunResults[donor.Id] is PotentialRecipient)
                {
                    var result = candidate.MatchRunResults[donor.Id] as PotentialRecipient;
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
                else if (candidate.MatchRunResults[donor.Id] is Screened)
                {
                    var result = candidate.MatchRunResults[donor.Id] as Screened;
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
                else if (candidate.MatchRunResults[donor.Id] is Null_Data)
                {
                    var result = candidate.MatchRunResults[donor.Id] as Null_Data;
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
        /// Checks for the value in the FieldCache and if not found calculates it
        /// </summary>
        /// <param name="field">The field to check</param>
        /// <param name="donor">The donor to use for the calculation</param>
        /// <param name="candidate">The candidate the field applies to</param>
        /// <param name="Fields">The dictionary of fields to use</param>
        /// <param name="candidates">The list of candidates to use in case the expression needs it</param>
        /// <returns>The value of the field as a string</returns>
        private string GetCalculatedValue(IField field , Donor donor, Candidate candidate, Dictionary<string, IField> Fields, List<Candidate> candidates)
        {
            CandDonValues.TryGetValue(field, candidate.Id, donor.Id, out object value);
            if (value is null)
            {
                if (field is ExpressionField)
                {
                    var calcfield = field as ExpressionField;
                    if (calcfield.Expression is MRBooleanExpression)
                    {
                        value = (calcfield.Expression as MRBooleanExpression).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else if (calcfield.Expression is MRCategoricalExpression)
                    {
                        value = (calcfield.Expression as MRCategoricalExpression).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else if (calcfield.Expression is MRDatetimeExpression)
                    {
                        value = (calcfield.Expression as MRDatetimeExpression).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else
                        value = (calcfield.Expression as MRNumericExpression).Evaluate(donor, candidate, candidates, Fields,  CandDonValues);
                }
                else if (field is LookupField)
                {
                    value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                }
                else if (field is AggrField)
                {
                    value = null;
                }
                else if (field is HLACheckField)
                {
                    value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                }
                else if (field is InputField)
                {
                    if ((field as InputField).Type is DataType.boolean)
                    {
                        value = new MRBooleanExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.categorical)
                    {
                        value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.datetime)
                    {
                        value = new MRDatetimeExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                    }
                    else
                        value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, candidates, Fields, CandDonValues);
                }

                CandDonValues.Add(field, candidate.Id, donor.Id, value);
            }

            return value.ToString();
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
                string headers = "don_id, cand_id";
                file.WriteLine(headers);
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                file.WriteLine(donor + "," + candidates[i]);
            }
        }
    }
}
