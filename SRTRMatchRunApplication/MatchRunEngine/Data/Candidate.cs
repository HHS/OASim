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
        /// Creates a dictionary of candidates with their events checked for duplicates and eligibilty dates set based on the required fields
        /// </summary>
        /// <param name="cand_tables">List of Candidate tables to parse</param>
        /// <param name="all_events">List of Events to check</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <returns></returns>
        public static Dictionary<string, Candidate> CreateCandidatesForSimulation(List<DataSourceTable> cand_tables, List<IEvent> all_events, Dictionary<string, RequiredField> requiredfields)
        {
            var cand_events = all_events.Where(x => x is Cand_Event).Select(y => y as Cand_Event);

            var cand_fields = GetHeaders(cand_tables.Where(x => x.Type == TableType.cand_stable || x.Type == TableType.cand_timevarying).ToList());
            var cand_req_fields = requiredfields.Where(x => cand_fields.Contains(x.Key)).Select(x => x.Value).ToList();

            var candidatelist = new List<Candidate>();
            // create candidates from static tables
            foreach (var table in cand_tables.Where(x => x.Type == TableType.cand_stable))
            {
                var listofrows = ParseTableForData(table, requiredfields, false, candid);
                foreach (var (id, dictionary) in listofrows)
                {
                    if (!candidatelist.Exists(x => x.Id == id))
                    {
                        var candidate = new Candidate(id, new string[2] { "organ_1", "organ_2" }, CreateNullDictionary(cand_req_fields));
                        candidate.Dictionaries.MergeValueDictionaries(dictionary);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.Id == id).FirstOrDefault();
                        candidate.Dictionaries.MergeValueDictionaries(dictionary);
                    }
                }
            }
            // add candidates only found in cand_timevarying tables
            var newcands = cand_events.Select(x => x.Id).Distinct().Except(candidatelist.Select(y => y.Id));
            foreach (var cand_id in newcands)
            {
                var cand = new Candidate(cand_id, new[] { "", "" }, CreateNullDictionary(cand_req_fields));
                candidatelist.Add(cand);
            }

            // get the event_datetimes of first events for each candidate
            var first_events = cand_events.GroupBy(x => x.Id).Select(y => y.FirstOrDefault());
            var event_dict = new Dictionary<string, DateTime?>();
            foreach (var first_event in first_events)
            {
                event_dict.Add(first_event.Id, first_event.Event_datetime);
            }

            // create candidate dictionary and set its eligibility date if it exists
            var cand_dict = candidatelist.ToDictionary(keySelector: x => x.Id, elementSelector: x => x);         
            foreach (var cand in cand_dict)
            {
                if (event_dict.ContainsKey(cand.Key))
                {
                    cand.Value.Eligibility_date = event_dict[cand.Key];
                }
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
