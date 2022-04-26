using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.ValueDictionary;

namespace MatchRunEngine
{
    /// <summary>
    /// Candidate stores a single set of data (id, organ(s) needed, and data parsed as fields) for a single candidate; in the context of a simulation a candidate object only represents values as of the last processed candidate event. 
    /// </summary>
    public class Candidate
    {
        /// <summary>
        /// The string "cand_id" which is used to identify the id of the candidate in the data 
        /// </summary>
        public static readonly string candid = "cand_id";
        /// <summary>
        /// The string "cand_event_datetime" which is used to identify when the candidate event takes place
        /// </summary>
        public static readonly string cand_event_datetime = "cand_event_datetime";

        /// <summary>
        /// The Id is used to identify the candidate
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// The list of organs needed by the candidate
        /// </summary>
        public List<string> OrgansNeeded { get; set; } = new List<string>();
        /// <summary>
        /// The DateTime on and after which the candidate is eligible to be allocated
        /// </summary>
        public DateTime? Eligibility_date { get; set; }
        /// <summary>
        /// Candidate's transplant status which is set to true after it gets the organ
        /// </summary>
        public bool Transplanted { get; set; }
        /// <summary>
        /// The ValueDictionary containg all the values for the candidate 
        /// </summary>
        public ValueDictionary Dictionaries { get; set; }

        /// <summary>
        /// A dictionary of match run results with the donor id as the key
        /// </summary>
        public Dictionary<string, IMRResult> MatchRunResults { get; set; }

        /// <summary>
        /// The constructor used to create a Candidate from the given data
        /// </summary>
        /// <param name="id">The Id in string format</param>
        /// <param name="organsNeeded">The string array of organs needed by candidate</param>
        /// <param name="dictionaries">The Dictionaries containing the candidate values in ValueDictionary format</param>
        public Candidate(string id, string[] organsNeeded, ValueDictionary dictionaries)
        {
            Id = id;
            OrgansNeeded.AddRange(organsNeeded);
            Dictionaries = dictionaries;

            MatchRunResults = new Dictionary<string, IMRResult>();
        }

        /// <summary>
        /// Creates a list of Candidates with their dictionaries filled by required fields from the given table. Use allfields flag to save the original fields
        /// </summary>
        /// <param name="table">The DataSourceTable to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <param name="allfields">Flag used to save the fields in their original string format in the OriginalFields dictionary if set to true. False by default</param>
        /// <returns>The list of Candidates created from the table</returns>
        public static List<Candidate> ParseCandidateTable(DataSourceTable table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<Candidate>();
            var listofrows = ParseTableForData(table, requiredfields, allfields, candid);
            foreach (var (id, dictionary) in listofrows)
            {
                var candidate = new Candidate(id, new string[2] { "organ_1", "organ_2" }, dictionary);
                candidatelist.Add(candidate);
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a list of Candidates with their dictionaries filled by required fields from the given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        /// <param name="tables">List of DataSourceTables to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <param name="allfields">Flag used to save the fields in their original string format in the OriginalFields dictionary if set to true. False by default</param>
        /// <returns>The list of Candidates created from the table</returns>
        public static List<Candidate> ParseCandidateTables(List<DataSourceTable> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<Candidate>();
            foreach (var table in tables.Where(x => x.Type == TableType.stable))
            {
                var listofrows = ParseTableForData(table, requiredfields, allfields, candid);
                foreach (var (id, dictionary) in listofrows)
                {
                    if (!candidatelist.Exists(x => x.Id == id))
                    {
                        var candidate = new Candidate(id, new string[2] { "organ_1", "organ_2" }, dictionary);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.Id == id).FirstOrDefault();
                        candidate.Dictionaries.MergeValueDictionaries(dictionary);
                    }
                }
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a dictionary of candidates with their events checked for duplicates and eligibilty dates set based on the required fields
        /// </summary>
        /// <param name="cand_tables">List of Candidate DataSourceTables to parse</param>
        /// <param name="all_events">List of Events to check</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <returns></returns>
        public static Dictionary<string, Candidate> CreateCandidatesForSimulation(List<DataSourceTable> cand_tables, List<IEvent> all_events, Dictionary<string, RequiredField> requiredfields)
        {
            var first_event = all_events.First().Event_datetime;
            var cand_events = all_events.Where(x => x is Cand_Event).Select(y => y as Cand_Event);
            var cand_dict = new Dictionary<string, Candidate>();
            var cand_req_fields = GetHeaders(cand_tables).Intersect(requiredfields.Select(x => x.Key));
            // create candidates from static tables
            var candidates = ParseCandidateTables(cand_tables, requiredfields, false);
            // add candidates only found in timevarying tables
            var newcands = cand_events.Select(x => x.Id).Distinct().Except(candidates.Select(y => y.Id));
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
                AddKeysToList(candfields, cand.Dictionaries);
                var missing_req_fields = cand_req_fields.Except(candfields);
                // parse candidate events
                var selected_events = cand_events.Where(x => x.Id == cand.Id);
                // check for duplicates
                var same_eventtime = selected_events.GroupBy(x => x.Event_datetime).Where(y => y.Count() > 1);
                if (same_eventtime.Any())
                {
                    var fields = new List<string>();
                    foreach (var eventtime in same_eventtime)
                    {
                        foreach (Cand_Event candevent in eventtime)
                        {
                            AddKeysToList(fields, candevent.Dictionaries);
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
                    var cand_event = GetFirstCandEvent(field, selected_events, requiredfields);
                    if (cand_event != null)
                    {
                        first_events.Add(cand_event.Event_datetime);
                    }
                }
                // if found, set eligiblity to be latest one
                if (first_events.Any())
                {
                    cand.Eligibility_date = first_events.OrderByDescending(x => x).First();
                }
                // add candidate to dictionary
                cand_dict.Add(cand.Id, cand);
            }
            return cand_dict;
        }

        /// <summary>
        /// Returns list of candidates with eligiblity date before or at the time of the event
        /// </summary>
        /// <param name="candidates">List of candidates to check</param>
        /// <param name="event_datetime">The date and time of the event</param>
        /// <returns>List of candidates eligible for the event</returns>
        public static List<Candidate> ReturnEligibleCandidates(Dictionary<string, Candidate> candidates, DateTime event_datetime)
        {
            return candidates.Where(x => x.Value.Eligibility_date <= event_datetime & !x.Value.Transplanted).Select(y => y.Value).ToList();
        }
    }
}
