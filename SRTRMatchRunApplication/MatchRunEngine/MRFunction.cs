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

            private static object cache_lock = new object();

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
                lock (cache_lock)
                {
                    var key = CreateKey(field, cand_id, don_id);
                    bool value_found = values.TryGetValue(key, out object value);
                    result = value;
                    return value_found;
                }
            }

            public void Add(IField field, string cand_id, string don_id, object value)
            {
                lock (cache_lock)
                {
                    var key = CreateKey(field, cand_id, don_id);
                    values[key] = value;
                }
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
                        ret = 1;
                    else
                        ret = tier.CompareTo((other as Offered).tier);

                    if (ret == 0)
                    {
                        var other_offer = other as Offered;
                        for (int i = 0; i < sortfields.Count; i++)
                        {
                            if (other_offer.sortfields[i].value is DateTime && sortfields[i].value is DateTime)
                                ret = (Convert.ToDateTime(other_offer.sortfields[i].value)).CompareTo(Convert.ToDateTime(sortfields[i].value));
                            else if (other_offer.sortfields[i].value is double && sortfields[i].value is double)
                                ret = (Convert.ToDouble(other_offer.sortfields[i].value)).CompareTo(Convert.ToDouble(sortfields[i].value));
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
                        ret = -1;
                    else if (other is Null_Data)
                        ret = 1;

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
                        ret = -1;

                    return ret;
                }
            }
        }

        /// <summary>
        /// Returns a sorted list of candidates based on the donor and policy
        /// </summary>
        public (List<DataClasses.Candidate> parsed_candidates, HashSet<string> null_cand_ids) RunMRFunction(PolicyClass policy
                                                                                                        , List<DataClasses.Candidate> candidates
                                                                                                        , DataClasses.Donor donor
                                                                                                        , Dictionary<string, IField> FieldList
                                                                                                        , List<ExpressionField> screened_list
                                                                                                        , CancellationToken token = default)
        {
            var parsed_candidates = new List<DataClasses.Candidate>();
            var removed_candidates = new List<DataClasses.Candidate>();
            var screened_candidates = new List<DataClasses.Candidate>();
            var cands_in_tiers = new List<(int tier, DataClasses.Candidate cand)>();
            var null_cand_ids = new HashSet<string>();
            CandDonValues.Clear();

            Dictionary<string, int> screening_counts = new Dictionary<string, int>();

            foreach (var screen in screened_list)
            {
                //screening_counts.Add(key, new List<string>());
                screening_counts.Add(screen.Name, 0);
            }

            bool screen_passed;
            // remove patients that fail any of the screened fields
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                screen_passed = true;
                foreach (var field in screened_list)
                {
                    var candinfo = new { candidate.id, field.Name };
                    if ((field.Expression as MRBooleanExpression).Evaluate(donor, candidate, FieldList, null, ref null_cand_ids, CandDonValues))
                    {
                        //screening_counts[field.Key].Add(candidate.id);
                        screening_counts[field.Name] += 1;
                        candidate.MatchRunResult = new IMRResult.Screened(field.Name, field.ExpressionText);
                        removed_candidates.Add(candidate);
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
                if (Rule.DonorFilter.Evaluate(donor, null, FieldList, null, ref null_cand_ids, CandDonValues))
                {
                    Log.Information("Donor matches filter {@doninfo}", doninfo);
                    // go through the candidates and assign them to tiers
                    foreach (var candidate in screened_candidates)
                    {
                        token.ThrowIfCancellationRequested();
                        for (int i = 0; i < Rule.TierList.Count; i++)
                        {
                            var candinfo = new { candid = candidate.id, rulename = Rule.Name, rulenum = i };
                            if (Rule.TierList[i].CandidateFilter.Evaluate(donor, candidate, FieldList, screened_candidates, ref null_cand_ids, CandDonValues))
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
                        foreach (var cand in cands)
                        {
                            var sortresults = new List<(string, object)>();
                            foreach (var sortfield in Rule.TierList[i].SortFields)
                            {
                                object value;
                                if (sortfield.SortNumber is MRDatetimeExpression)
                                    value = (sortfield.SortNumber as MRDatetimeExpression).Evaluate(donor, cand, FieldList, cands, ref null_cand_ids, CandDonValues);
                                else if (sortfield.SortNumber is MRNumericExpression)
                                    value = (sortfield.SortNumber as MRNumericExpression).Evaluate(donor, cand, FieldList, cands, ref null_cand_ids, CandDonValues);
                                else throw new ArgumentException("sort numbers can only be numbers or datetimes: " + sortfield.SortNumberText);

                                sortresults.Add((sortfield.SortNumberText, value));
                            }
                            cand.MatchRunResult = new IMRResult.Offered(i + 1, Rule.Name, Rule.TierList[i].CandidateFilterText, sortresults);
                            parsed_candidates.Add(cand);
                        }
                    }
                    // sort the candidates by their tier and then their sort fields
                    var resultlist = parsed_candidates.Select(x => x.MatchRunResult).ToList();
                    resultlist.Sort();
                    int offernum = 1;
                    for (int i = 0; i < resultlist.Count(); i++)
                    {
                        if (resultlist[i] is IMRResult.Offered)
                        {
                            (resultlist[i] as IMRResult.Offered).offer_number = offernum;
                            offernum++;
                        }
                    }
                    parsed_candidates = parsed_candidates.OrderBy(x => resultlist.IndexOf(x.MatchRunResult)).ToList();
                    break;
                }
                Log.Information("Donor does not match filter {@doninfo}", doninfo);
            }
            // add the removed patients to the bottom of the sort list
            parsed_candidates.AddRange(removed_candidates);
            // verify that all candidates have been assigned (also means donor has been assigned)
            if (parsed_candidates.Count != candidates.Count)
            {
                string exception_message = "Error: sorted candidates count doesnt match input candidates count. ";
                if (null_cand_ids.Count > 0)
                {
                    exception_message += null_cand_ids.Count.ToString() + " candidate(s) could not be sorted due to their null data value(s), with id(s) ";
                    foreach (string id in null_cand_ids)
                        exception_message += id + ", ";
                    exception_message = exception_message.Remove(exception_message.Length - 2);
                    exception_message += ".";
                }
                else exception_message += "Your policy file is incomplete.";
                throw new ArgumentException(exception_message);
            }
            return ValueTuple.Create(parsed_candidates, null_cand_ids);
        }

        /// <summary>
        /// Writes a list of MRCandidate objects to the given file location
        /// </summary>
        public void WriteCandidatesToFile(List<DataClasses.Candidate> candidates
                                                ,DataClasses.Donor donor
                                                ,Dictionary<string, IField> Fields
                                                ,OutputType outputType
                                                ,string output
                                                , CancellationToken token = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var candidate_output = new List<string>();
            string headers = "ranking,status,tier,cand_id,rulename,tiername,sortfields,sortvalues";

            var FieldList = new Dictionary<string, IField>(Fields);
            FieldList.Remove(DataClasses.candid);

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
                List<string> originputheaders = candidates[0].OriginalFields.Keys.Concat(donor.OriginalFields.Keys).Where(y => y != DataClasses.candid).Except(derivedinputheaders).ToList();
                if (derivedcalcheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedcalcheaders);
                if (derivedinputheaders.Count > 0) headers += delimiter + string.Join(delimiter, derivedinputheaders);
                if (originputheaders.Count > 0) headers += delimiter + string.Join(delimiter, originputheaders);
            };
            candidate_output.Add(headers);

            var null_cand_ids = new HashSet<string>();
            int position = 1;
            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                var values = new List<string>();
                if (outputType != OutputType.standard) {
                    // get non-input values
                    foreach (var field in FieldList.Where(y => !(y.Value is InputField)))
                    {
                        var value = GetCalculatedValue(field.Value, donor, candidate, FieldList, candidates, null_cand_ids);
                        values.Add(value.ToString());
                    }
                    // get calculated input values
                    if (outputType != OutputType.derivedfields) {
                        foreach (var field in FieldList.Where(y => y.Value is InputField))
                        {
                            var value = GetCalculatedValue(field.Value, donor, candidate, FieldList, candidates, null_cand_ids);
                            values.Add(value.ToString());
                        }
                    }
                    // get non-calculated input values
                    if (outputType == OutputType.allfields) {
                        foreach (var field in candidate.OriginalFields.Where(y => y.Key != DataClasses.candid).Where(x => !FieldList.ContainsKey(x.Key)))
                        {
                            values.Add(field.Value);
                        }
                        foreach (var field in donor.OriginalFields.Where(x => !FieldList.ContainsKey(x.Key)))
                        {
                            values.Add(field.Value);
                        }
                    }
                }

                string cand_string = "";
                string cand_status = "";
                // set rank for candidates with a null result to -2 in the output file
                if (candidate.MatchRunResult is null)
                    candidate.MatchRunResult = new IMRResult.Null_Data();

                if (candidate.MatchRunResult is IMRResult.Offered)
                {
                    var result = candidate.MatchRunResult as IMRResult.Offered;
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
                else if (candidate.MatchRunResult is IMRResult.Screened)
                {
                    var result = candidate.MatchRunResult as IMRResult.Screened;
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
                else if (candidate.MatchRunResult is IMRResult.Null_Data)
                {
                    var result = candidate.MatchRunResult as IMRResult.Null_Data;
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

        private object GetCalculatedValue(IField field
                                , DataClasses.Donor donor
                                , DataClasses.Candidate candidate
                                , Dictionary<string, IField> FieldList
                                , List<DataClasses.Candidate> candidates
                                , HashSet<string> null_cand_ids)
        {
            CandDonValues.TryGetValue(field, candidate.id, donor.id, out object value);
            if (value is null)
            {
                if (field is ExpressionField)
                {
                    var calcfield = field as ExpressionField;
                    if (calcfield.Expression is MRBooleanExpression)
                    {
                        value = (calcfield.Expression as MRBooleanExpression).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                    }
                    else if (calcfield.Expression is MRCategoricalExpression)
                    {
                        value = (calcfield.Expression as MRCategoricalExpression).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                    }
                    else if (calcfield.Expression is MRDatetimeExpression)
                    {
                        value = (calcfield.Expression as MRDatetimeExpression).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids);
                    }
                    else
                        value = (calcfield.Expression as MRNumericExpression).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                }
                else if (field is LookupField)
                {
                    value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                }
                else if (field is AggrField)
                {
                    value = null;
                }
                else if (field is HLACheckField)
                {
                    value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                }
                else if (field is InputField)
                {
                    if ((field as InputField).Type is DataType.boolean)
                    {
                        value = new MRBooleanExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.categorical)
                    {
                        value = new MRCategoricalExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                    }
                    else if ((field as InputField).Type is DataType.datetime)
                    {
                        value = new MRDatetimeExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids);
                    }
                    else
                        value = new MRNumericExpression(field.Name).Evaluate(donor, candidate, FieldList, candidates, ref null_cand_ids, CandDonValues);
                }

                CandDonValues.Add(field, candidate.id, donor.id, value);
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
