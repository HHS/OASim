using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Table;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Data.ValueDictionary;
using MatchRunEngine.Data;

namespace MatchRunEngine
{
    /// <summary>
    /// Candidate represents a single candidate and all of their
    /// input data (id, organ(s) needed, and input values - numeric, 
    /// datetime, categorical, and boolean)
    /// </summary>
    public class Candidate
    {
        public static readonly string candid = "cand_id";
        public static readonly string cand_event_datetime = "cand_event_datetime";

        public string id { get; set; }
        public List<string> organsNeeded { get; set; } = new List<string>();
        public DateTime? Eligibility_date { get; set; }
        public bool transplanted { get; set; }

        public ValueDictionary dictionaries { get; set; }

        public Dictionary<string, MRFunction.IMRResult> MatchRunResults { get; set; }

        public Candidate(string id, string[] organsNeeded, ValueDictionary dictionaries)
        {
            this.id = id;
            this.organsNeeded.AddRange(organsNeeded);
            this.dictionaries = dictionaries;

            MatchRunResults = new Dictionary<string, MRFunction.IMRResult>();
        }

        /// <summary>
        /// Creates a list of candidate objects with required fields from given table. Use allfields flag to save the original fields
        /// </summary>
        public static List<Candidate> ParseCandidateTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<Candidate>();
            if (!table.Values.Columns.Contains(candid))
            {
                throw new Exception(string.Format("candidate id must be specified in the input data as {0}", candid));
            }
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[candid] };
            foreach (DataRow row in table.Values.Rows)
            {
                var rowindex = table.Values.Rows.IndexOf(row);
                var patid = table.Values.Rows[rowindex][candid].ToString().Trim();

                var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);
                var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, dictionaries);
                candidatelist.Add(candidate);
            }
            return candidatelist;
        }


        /// <summary>
        /// Creates a list of candidate objects with required fields from given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        public static List<Candidate> ParseCandidateTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<Candidate>();
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                if (!ReturnTableColumns(table).Contains(candid))
                {
                    throw new Exception(string.Format("candidate id must be specified in the input data as {0}", candid));
                }
                table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[candid] };
                foreach (DataRow row in table.Values.Rows)
                {
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][candid].ToString().Trim();

                    var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);

                    if (!candidatelist.Exists(x => x.id == patid))
                    {
                        var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, dictionaries);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.id == patid).FirstOrDefault();
                        candidate.dictionaries.MergeValueDictionaries(dictionaries);
                    }
                }
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a dictionary of candidates with their events checked for duplicates and eligibilty dates set based on the required fields
        /// </summary>
        public static Dictionary<string, Candidate> CreateCandidatesForSimulation(List<Table> cand_tables, List<IEvent> all_events, Dictionary<string, RequiredField> requiredfields)
        {
            var first_event = all_events.First().Event_datetime;
            var cand_events = all_events.Where(x => x is Cand_Event).Select(y => y as Cand_Event);
            var cand_dict = new Dictionary<string, Candidate>();
            var cand_req_fields = ReturnTableColumns(cand_tables).Intersect(requiredfields.Select(x => x.Key));
            // create candidates from static tables
            var candidates = ParseCandidateTables(cand_tables, requiredfields, false);
            // add candidates only found in timevarying tables
            var newcands = cand_events.Select(x => x.Id).Distinct().Except(candidates.Select(y => y.id));
            foreach (var cand_id in newcands)
            {
                var cand = new Candidate(cand_id, new[] { "", "" }, new ValueDictionary());
                candidates.Add(cand);
            }
            // determine each candidates eligiblity and add to dictionary
            foreach (var cand in candidates)
            {
                // set initial eligiblity to first event for everyone
                cand.Eligibility_date = first_event;
                // get required fields not found in static data
                var candfields = new List<string>();
                candfields.AddRange(cand.dictionaries.BooleanValues.Keys.ToList());
                candfields.AddRange(cand.dictionaries.CategoricalValues.Keys.ToList());
                candfields.AddRange(cand.dictionaries.DatetimeValues.Keys.ToList());
                candfields.AddRange(cand.dictionaries.NumericValues.Keys.ToList());
                var missing_req_fields = cand_req_fields.Except(candfields);
                // parse candidate events
                var selected_events = cand_events.Where(x => x.Id == cand.id);
                // check for duplicates
                var same_eventtime = selected_events.GroupBy(x => x.Event_datetime).Where(y => y.Count() > 1);
                if (same_eventtime.Any())
                {
                    var fields = new List<string>();
                    foreach (var eventtime in same_eventtime)
                    {
                        foreach (Cand_Event candevent in eventtime)
                        {
                            fields.AddRange(candevent.Dictionaries.BooleanValues.Keys.ToList());
                            fields.AddRange(candevent.Dictionaries.CategoricalValues.Keys.ToList());
                            fields.AddRange(candevent.Dictionaries.DatetimeValues.Keys.ToList());
                            fields.AddRange(candevent.Dictionaries.NumericValues.Keys.ToList());
                        }
                    }
                    if (fields.Count != fields.Distinct().Count())
                    {
                        throw new Exception("duplicate field values with the same event_datetime " + same_eventtime.First().Key);
                    }
                }
                // find first event for each missing required field
                var first_events = new List<DateTime>();
                foreach (var field in missing_req_fields)
                {
                    Cand_Event cand_field = null;
                    if (requiredfields[field].Type == DataType.boolean)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.Dictionaries.BooleanValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.categorical)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.Dictionaries.CategoricalValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.datetime)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.Dictionaries.DatetimeValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.numeric)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.Dictionaries.NumericValues.ContainsKey(field));
                    }
                    if (cand_field != null)
                    {
                        first_events.Add(cand_field.Event_datetime);
                    }
                }
                // if found, set eligiblity to be latest one
                if (first_events.Any())
                {
                    cand.Eligibility_date = first_events.OrderByDescending(x => x).First();
                }
                // add candidate to dictionary
                cand_dict.Add(cand.id, cand);
            }
            return cand_dict;
        }

        public static List<Candidate> ReturnEligibleCandidates(Dictionary<string, Candidate> candidates, DateTime update)
        {
            return candidates.Where(x => x.Value.Eligibility_date <= update).Select(y => y.Value).ToList();
        }
    }
}
