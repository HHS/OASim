using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Serilog;
using static MatchRunEngine.Candidate;

namespace MatchRunEngine
{
    public class MRFunction
    {
        public static readonly string delimiter = ",";

        public enum OutputType { standard, reqfields, derivedfields, allfields };

        public FieldCache CandDonValues { get; set; }

        public MRFunction()
        {
            CandDonValues = new FieldCache();
        }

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

        public interface IMRResult : IComparable<IMRResult>
        {
            public class Offered : IMRResult
            {
                public int offer_number { get; set; }
                public int tier { get; set; }
                public string rulename { get; set; }
                public string tiername { get; set; }
                public List<(string name, object value)> sortfields { get; set; }

                public Offered(int tier, string rulename, string tiername)
                {
                    this.tier = tier;
                    this.rulename = rulename;
                    this.tiername = tiername;
                }

                public Offered(int tier, string rulename, string tiername, List<(string name, object value)> sortfields)
                {
                    this.tier = tier;
                    this.rulename = rulename;
                    this.tiername = tiername;
                    this.sortfields = sortfields;
                }

                public int CompareTo(IMRResult other)
                {
                    int ret;
                    if (other is Screened || other is Null_Data)
                        ret = -1;
                    else
                        ret = tier.CompareTo((other as Offered).tier);

                    if (ret == 0)
                    {
                        var other_offer = other as Offered;
                        for (int i = 0; i < sortfields.Count; i++)
                        {
                            if (other_offer.sortfields[i].value is DateTime && sortfields[i].value is DateTime)
                                ret = Convert.ToDateTime(other_offer.sortfields[i].value).CompareTo(Convert.ToDateTime(sortfields[i].value));
                            else if (other_offer.sortfields[i].value is double && sortfields[i].value is double)
                                ret = Convert.ToDouble(other_offer.sortfields[i].value).CompareTo(Convert.ToDouble(sortfields[i].value));
                            else throw new Exception("candidates could not be compared with these values: " + other_offer.sortfields[i].value + ", " + sortfields[i].value);

                            if (ret != 0)
                            {
                                return ret;
                            }
                        }
                    }
                    return ret;
                }
            }

            public class Screened : IMRResult
            {
                public string fieldname { get; set; }
                public string fieldexpression { get; set; }

                public Screened(string fieldname, string fieldexpression)
                {
                    this.fieldname = fieldname;
                    this.fieldexpression = fieldexpression;
                }

                public int CompareTo(IMRResult other)
                {
                    int ret = 0;

                    if (other is Offered)
                        ret = 1;
                    else if (other is Null_Data)
                        ret = -1;

                    return ret;
                }
            }

            public class Null_Data : IMRResult
            {
                public Null_Data() { }

                public int CompareTo(IMRResult other)
                {
                    int ret = 0;

                    if (other is Screened || other is Offered)
                        ret = 1;

                    return ret;
                }
            }
        }

        /// <summary>
        /// Runs the matchrun, saves the result in candidates MatchRunResults and returns the sorted candidates
        /// </summary>
        public List<Candidate> RunMRFunction(PolicyClass policy, List<Candidate> candidates, Donor donor, Dictionary<string, IField> FieldList, List<ExpressionField> screened_list, CancellationToken token = default)
        {
            CandDonValues.Clear();

            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                foreach (var field in screened_list)
                {
                    var candinfo = new { candidate.id, field.Name };
                    if ((field.Expression as MRBooleanExpression).Evaluate(donor, candidate, candidates, FieldList, CandDonValues))
                    {
                        candidate.MatchRunResults[donor.Id] = new IMRResult.Screened(field.Name, field.ExpressionText);
                        Log.Information("Candidate screened out {@candinfo}", candinfo);
                        break;
                    }
                    Log.Information("Candidate passed screen {@candinfo}", candinfo);
                }
            }
            // find filter that matches donor
            foreach (var Rule in policy.RuleList)
            {
                var doninfo = new { donid = donor.Id, filter = Rule.DonorFilterText };
                if (Rule.DonorFilter.Evaluate(donor, null, null, FieldList, CandDonValues))
                {
                    Log.Information("Donor matches filter {@doninfo}", doninfo);
                    // go through the candidates and assign them to tiers
                    var cands_passed_screen = candidates.Where(x => !x.MatchRunResults.ContainsKey(donor.Id) || x.MatchRunResults[donor.Id] is IMRResult.Null_Data).ToList();
                    foreach (var candidate in cands_passed_screen)
                    {
                        token.ThrowIfCancellationRequested();
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            var candinfo = new { candid = candidate.id, rulename = Rule.Name, rulenum = i };
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, candidates, FieldList))
                            {
                                Log.Information("Candidate matches filter {@candinfo}", candinfo);
                                candidate.MatchRunResults[donor.Id] = new IMRResult.Offered(i, Rule.Name, Rule.TierList[i].CandidateFilterText);
                                break;
                            }
                            Log.Information("Candidate does not match filter {@candinfo}", candinfo);
                        }
                    }
                    // calculate sort fields
                    for (int i = 0; i < Rule.TierList.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var cands = cands_passed_screen.Where(x => (x.MatchRunResults[donor.Id] is IMRResult.Offered) && (x.MatchRunResults[donor.Id] as IMRResult.Offered).tier == i).ToList();
                        if (cands.Count() == 0) continue;
                        foreach (var cand in cands)
                        {
                            var sortresults = new List<(string, object)>();
                            foreach (var sortfield in Rule.TierList[i].SortFields)
                            {
                                object value;
                                if (sortfield.SortNumber is MRDatetimeExpression)
                                    value = (sortfield.SortNumber as MRDatetimeExpression).Evaluate(donor, cand, candidates, FieldList, CandDonValues);
                                else if (sortfield.SortNumber is MRNumericExpression)
                                    value = (sortfield.SortNumber as MRNumericExpression).Evaluate(donor, cand, candidates, FieldList, CandDonValues);
                                else throw new ArgumentException("sort numbers can only be numbers or datetimes: " + sortfield.SortNumberText);

                                sortresults.Add((sortfield.SortNumberText, value));
                            }
                            cand.MatchRunResults[donor.Id] = new IMRResult.Offered(i, Rule.Name, Rule.TierList[i].CandidateFilterText, sortresults);
                        }
                    }
                    // verify that all candidates have been assigned (also means donor has been assigned)
                    var unassigned_cands = candidates.Where(x => !x.MatchRunResults.ContainsKey(donor.Id));
                    if (unassigned_cands.Any())
                    {
                        string exception_message = "Error: not all candidates could be assigned. Your policy file is incomplete.";
                        exception_message += "Candidate ids: " + string.Join(',', unassigned_cands.Select(x => x.id));
                        throw new ArgumentException(exception_message);
                    }
                    // sort the candidates by their tier and then their sort fields
                    var offered_cands = candidates.Where(x => x.MatchRunResults[donor.Id] is IMRResult.Offered).Select(x => x.MatchRunResults[donor.Id]).ToList();
                    offered_cands.Sort();
                    // set offer numbers and correct tiers so they start at 1 and not 0
                    int offernum = 1;
                    for (int i = 0; i < offered_cands.Count(); i++)
                    {
                        (offered_cands[i] as IMRResult.Offered).offer_number = offernum;
                        (offered_cands[i] as IMRResult.Offered).tier += 1;
                        offernum++;
                    }
                    // add screened and null cands to the sorted list
                    offered_cands.AddRange(candidates.Where(x => x.MatchRunResults[donor.Id] is IMRResult.Screened).Select(x => x.MatchRunResults[donor.Id]));
                    offered_cands.AddRange(candidates.Where(x => x.MatchRunResults[donor.Id] is IMRResult.Null_Data).Select(x => x.MatchRunResults[donor.Id]));
                    // order candidates by the sorted list
                    candidates = candidates.OrderBy(x => offered_cands.IndexOf(x.MatchRunResults[donor.Id])).ToList();
                    break;
                }
                Log.Information("Donor does not match filter {@doninfo}", doninfo);
            }
            return candidates;
        }

        /// <summary>
        /// Writes a list of MRCandidate objects to the given file location
        /// </summary>
        public void WriteCandidatesToFile(List<Candidate> candidates,Donor donor,Dictionary<string, IField> Fields,OutputType outputType,string output, CancellationToken token = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var candidate_output = new List<string>();
            string headers = "ranking,status,tier,cand_id,rulename,tiername,sortfields,sortvalues";

            var FieldList = new Dictionary<string, IField>(Fields);
            FieldList.Remove(candid);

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
                List<string> originputheaders = candidates[0].dictionaries.OriginalFields.Keys.Concat(donor.Dictionaries.OriginalFields.Keys).Where(y => y != candid).Except(derivedinputheaders).ToList();
                if (derivedcalcheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedcalcheaders);
                if (derivedinputheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedinputheaders);
                if (originputheaders.Count > 0) headers += delimiter + string.Join(delimiter, originputheaders);
            };
            candidate_output.Add(headers);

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
                        values.Add(value.ToString());
                    }
                    // get calculated input values
                    if (outputType != OutputType.derivedfields) {
                        foreach (var field in FieldList.Where(y => y.Value is InputField))
                        {
                            var value = GetCalculatedValue(field.Value, donor, candidate, FieldList, candidates);
                            values.Add(value.ToString());
                        }
                    }
                    // get non-calculated input values
                    if (outputType == OutputType.allfields) {
                        foreach (var field in candidate.dictionaries.OriginalFields.Where(y => y.Key != candid).Where(x => !FieldList.ContainsKey(x.Key)))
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

                if (candidate.MatchRunResults[donor.Id] is IMRResult.Offered)
                {
                    var result = candidate.MatchRunResults[donor.Id] as IMRResult.Offered;
                    cand_status = "offered";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , result.tier.ToString()
                            , candidate.id
                            , result.rulename
                            , result.tiername
                            , "\"" + string.Join(",", result.sortfields.Select(x => x.name)) + "\""
                            , "\"" + string.Join(",", result.sortfields.Select(x => x.value)) + "\""
                         );
                    if (values.Count > 0) cand_string = string.Join(delimiter, cand_string, string.Join(delimiter, values));
                }
                else if (candidate.MatchRunResults[donor.Id] is IMRResult.Screened)
                {
                    var result = candidate.MatchRunResults[donor.Id] as IMRResult.Screened;
                    cand_status = "screened";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , ""
                            , candidate.id
                            , result.fieldname
                            , result.fieldexpression
                            , ""
                            , ""
                         );
                    if (values.Count > 0) cand_string = string.Join(delimiter, cand_string, string.Join(delimiter, values));
                }
                else if (candidate.MatchRunResults[donor.Id] is IMRResult.Null_Data)
                {
                    var result = candidate.MatchRunResults[donor.Id] as IMRResult.Null_Data;
                    cand_status = "null_data";
                    cand_string = string.Join(
                            delimiter
                            , position.ToString()
                            , cand_status
                            , ""
                            , candidate.id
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

        private object GetCalculatedValue(IField field , Donor donor, Candidate candidate, Dictionary<string, IField> FieldList, List<Candidate> candidates)
        {
            CandDonValues.TryGetValue(field, candidate.id, donor.Id, out object value);
            if (value is null)
            {
                if (field is ExpressionField)
                {
                    var calcfield = field as ExpressionField;
                    if (calcfield.Expression is MRBooleanExpression)
                    {
                        value = (calcfield.Expression as MRBooleanExpression).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else if (calcfield.Expression is MRCategoricalExpression)
                    {
                        value = (calcfield.Expression as MRCategoricalExpression).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else if (calcfield.Expression is MRDatetimeExpression)
                    {
                        value = (calcfield.Expression as MRDatetimeExpression).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else
                        value = (calcfield.Expression as MRNumericExpression).Evaluate(donor, candidate, candidates, FieldList,  CandDonValues);
                }
                else if (field is LookupField)
                {
                    value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                }
                else if (field is AggrField)
                {
                    value = null;
                }
                else if (field is HLACheckField)
                {
                    value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                }
                else if (field is InputField)
                {
                    if ((field as InputField).Type is DataType.boolean)
                    {
                        value = new MRBooleanExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.categorical)
                    {
                        value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.datetime)
                    {
                        value = new MRDatetimeExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                    }
                    else
                        value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, candidates, FieldList, CandDonValues);
                }

                CandDonValues.Add(field, candidate.id, donor.Id, value);
            }

            return value;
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
