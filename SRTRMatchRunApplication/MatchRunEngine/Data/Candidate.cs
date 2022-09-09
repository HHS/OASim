using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.DataFile;
using static MatchRunEngine.TableHelper;
using System.IO;
using System.Diagnostics;

namespace MatchRunEngine
{
    /// <summary>
    /// Candidate stores a single set of data (id, organ(s) needed, and data parsed as fields) for a single candidate; in the context of a simulation a candidate object only represents values as of the last processed candidate event. 
    /// </summary>
    public class Candidate
    {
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
        /// The dictionary containg all the values for the candidate 
        /// </summary>
        public Dictionary<string, object> Values { get; set; }

        /// <summary>
        /// The latest matchrun result for the candidate
        /// </summary>
        public IMRResult MatchRunResult { get; set; }

        /// <summary>
        /// The constructor used to create a Candidate from the given data
        /// </summary>
        /// <param name="id">The Id in string format</param>
        /// <param name="organsNeeded">The string array of organs needed by candidate</param>
        /// <param name="dictionary">The dictionary containing the candidate values</param>
        public Candidate(string id, string[] organsNeeded, Dictionary<string, object> dictionary)
        {
            Id = id;
            OrgansNeeded.AddRange(organsNeeded);
            Values = dictionary;
        }

        /// <summary>
        /// Creates a list of Candidates with their dictionaries filled by required fields from the given table
        /// </summary>
        /// <param name="table">The DataSourceTable to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <returns>The list of Candidates created from the table</returns>
        public static List<Candidate> ParseCandidateTable(DataSourceTable table, Dictionary<string, RequiredField> requiredfields)
        {
            var candidatelist = new List<Candidate>();
            var listofrows = ParseTableForData(table, requiredfields, candid);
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
        /// <param name="cand_files">List of Candidate DataFiles to parse</param>
        /// <param name="all_events">List of Events to check</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <returns></returns>
        public static Dictionary<string, Candidate> CreateCandidatesForSimulation(List<DataFile> cand_files, Queue<IEvent> all_events, Dictionary<string, RequiredField> requiredfields)
        {
            var cand_events = all_events.Where(x => x is Cand_Event).Select(y => y as Cand_Event);

            var cand_fields = GetHeaders(cand_files.Where(x => x.Type == FileType.cand_stable || x.Type == FileType.cand_timevarying).ToList());
            var cand_req_fields = requiredfields.Where(x => cand_fields.Contains(x.Key)).Select(x => x.Value).ToList();

            var cand_dictionary = new Dictionary<string, Candidate>();

            // create candidates from static files
            foreach (var file in cand_files.Where(x => x.Type == FileType.cand_stable))
            {
                try
                {
                    var headerfound = false;
                    var reqheaders = new List<(int index, string name)>();
                    var idcolindex = 0;

                    var linecount = 0;
                    var stopwatch = new Stopwatch();
                    stopwatch.Start();

                    foreach (var line in File.ReadLines(file.FilePath))
                    {
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                        // find the index of each required field
                        if (!headerfound)
                        {
                            var cells = line.Replace("\"", "").Trim().Split(',');
                            for (int i = 0; i < cells.Length; i++)
                            {
                                if (cells[i] == candid) idcolindex = i;

                                if (requiredfields.ContainsKey(cells[i]))
                                {
                                    reqheaders.Add((i, cells[i]));
                                }
                            }
                            headerfound = true;
                        }
                        // parse the values and add to the candidate dictionary
                        else
                        {
                            var cells = line.Replace("\"", "").Trim().Split(',');
                            var dictionary = new Dictionary<string, object>();

                            var patid = cells[idcolindex];

                            foreach (var (index, name) in reqheaders)
                            {
                                var value = cells[index];

                                if (value == "") value = "NULL";

                                ParseField(patid, value, requiredfields[name], dictionary);
                            }

                            if (cand_dictionary.TryGetValue(patid, out Candidate cand))
                            {
                                cand.Values = MergeDictionaries(cand.Values, dictionary);
                            }
                            else
                            {
                                var new_cand = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, CreateNullDictionary(cand_req_fields));
                                new_cand.Values = MergeDictionaries(new_cand.Values, dictionary);
                                cand_dictionary[patid] = new_cand;
                            }

                            linecount++;
                        }
                    }

                    stopwatch.Stop();
                    query_info.Add((Path.GetFileName(file.FilePath), stopwatch.Elapsed.TotalSeconds, linecount));
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error parsing {file.Name}: {ex.Message}");
                }
            }
            // add candidates only found in cand_timevarying files
            var newcands = cand_events.Select(x => x.Id).Distinct().Except(cand_dictionary.Keys);
            foreach (var cand_id in newcands)
            {
                var cand = new Candidate(cand_id, new[] { "", "" }, CreateNullDictionary(cand_req_fields));
                cand_dictionary[cand_id] = cand;
            }

            // get the event_datetimes of first events for each candidate
            var first_events = cand_events.GroupBy(x => x.Id).Select(y => y.FirstOrDefault());
            var event_dict = new Dictionary<string, DateTime?>();
            foreach (var first_event in first_events)
            {
                event_dict.Add(first_event.Id, first_event.Event_datetime);
            }

            // set cand eligiblity date based on their first events      
            foreach (var cand in cand_dictionary)
            {
                if (event_dict.ContainsKey(cand.Key))
                {
                    cand.Value.Eligibility_date = event_dict[cand.Key];
                }
            }

            return cand_dictionary;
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

        /// <summary>
        /// Creates a dictionary filled with null values for the given list of required fields
        /// </summary>
        /// <param name="fields">The list of required fields to parse</param>
        /// <returns>The dictionary created from the list</returns>
        /// <exception cref="NotImplementedException">thrown if the type of field is not implemented</exception>
        private static Dictionary<string, object> CreateNullDictionary(List<RequiredField> fields)
        {
            var dict = new Dictionary<string, object>();
            foreach (var field in fields)
            {
                switch (field.Type)
                {
                    case DataType.categorical:
                        dict.Add(field.Name, null);
                        break;
                    case DataType.numeric:
                        dict.Add(field.Name, null);
                        break;
                    case DataType.boolean:
                        dict.Add(field.Name, false);
                        break;
                    case DataType.datetime:
                        dict.Add(field.Name, null);
                        break;
                    default:
                        throw new NotImplementedException();
                }
            }
            return dict;
        }
    }
}
