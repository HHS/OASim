using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Table;

namespace MatchRunEngine
{
    public class DataClasses
    {
        public static readonly string candid = "cand_id";
        public static readonly string cand_event_datetime = "cand_event_datetime";

        public static readonly string donid = "don_id";
        public static readonly string don_event_datetime = "don_event_datetime";

        public static Dictionary<string,T> MergeDictionaries<T>(Dictionary<string, T> dict1, Dictionary<string, T> dict2)
        {
            foreach (var entry in dict2)
            {
                if (dict1.ContainsKey(entry.Key))
                {
                    dict1[entry.Key] = entry.Value;
                }
                else
                {
                    dict1.Add(entry.Key, entry.Value);
                }
            }

            return dict1;
        }

        public struct Dictionaries
        {
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, DateTime?> DatetimeValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }
        }

        /// <summary>
        /// Donor represents a single donor and all of their
        /// input data (id, organ type, and input values - numeric, 
        /// datetime, categorical, and boolean)
        /// </summary>
        public class Donor
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, DateTime?> DatetimeValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public Donor(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, DateTime?> DatetimeValues
                              , Dictionary<string, string> CategoricalValues
                              , Dictionary<string, bool> BooleanValues
                              , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organType = organType;
                // the ?? null handling allows one to create a new Donor instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. Donor my_donor = new Donor("id", "organType", null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.DatetimeValues = DatetimeValues ?? new Dictionary<string, DateTime?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
            }

        }

        /// <summary>
        /// Candidate represents a single candidate and all of their
        /// input data (id, organ(s) needed, and input values - numeric, 
        /// datetime, categorical, and boolean)
        /// </summary>
        public class Candidate
        {
            public string id { get; set; }
            public List<string> organsNeeded { get; set; } = new List<string>();
            public DateTime? Eligibility_date { get; set; }
            public bool transplanted { get; set; }

            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, DateTime?> DatetimeValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public Dictionary<string, MRFunction.IMRResult> MatchRunResults { get; set; }

            public Candidate(string id
                                  , string[] organsNeeded
                                  , Dictionary<string, double?> NumericValues
                                  , Dictionary<string, DateTime?> DatetimeValues
                                  , Dictionary<string, string> CategoricalValues
                                  , Dictionary<string, bool> BooleanValues
                                  , Dictionary<string, string> OriginalFields)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                // the ?? null handling allows one to create a new Candidate instance with 
                // nulls passed in for any of the dictionaries - 
                // i.e. Candidate my_donor = new Candidate("id", { "organ" }, null, null, null)
                // ... this functionality is used in unit tests and could hypothetically be used
                // throughout the program
                this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
                this.DatetimeValues = DatetimeValues ?? new Dictionary<string, DateTime?>();
                this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
                this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
                this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();

                MatchRunResults = new Dictionary<string, MRFunction.IMRResult>();
            }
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
                var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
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
                        var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.id == patid).FirstOrDefault();
                        candidate.BooleanValues = MergeDictionaries(candidate.BooleanValues, dictionaries.BooleanValues);
                        candidate.CategoricalValues = MergeDictionaries(candidate.CategoricalValues, dictionaries.CategoricalValues);
                        candidate.DatetimeValues = MergeDictionaries(candidate.DatetimeValues, dictionaries.DatetimeValues);
                        candidate.NumericValues = MergeDictionaries(candidate.NumericValues, dictionaries.NumericValues);
                        candidate.OriginalFields = MergeDictionaries(candidate.OriginalFields, dictionaries.OriginalFields);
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
                var cand = new Candidate(cand_id, new[] { "", "" }, new Dictionary<string, double?>(), new Dictionary<string, DateTime?>(), new Dictionary<string, string>(), new Dictionary<string, bool>(), new Dictionary<string, string>());
                candidates.Add(cand);
            }
            // determine each candidates eligiblity and add to dictionary
            foreach (var cand in candidates)
            {
                // set initial eligiblity to first event for everyone
                cand.Eligibility_date = first_event;
                // get required fields not found in static data
                var candfields = new List<string>();
                candfields.AddRange(cand.BooleanValues.Keys.ToList());
                candfields.AddRange(cand.CategoricalValues.Keys.ToList());
                candfields.AddRange(cand.DatetimeValues.Keys.ToList());
                candfields.AddRange(cand.NumericValues.Keys.ToList());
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
                            fields.AddRange(candevent.BooleanValues.Keys.ToList());
                            fields.AddRange(candevent.CategoricalValues.Keys.ToList());
                            fields.AddRange(candevent.DatetimeValues.Keys.ToList());
                            fields.AddRange(candevent.NumericValues.Keys.ToList());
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
                        cand_field = selected_events.FirstOrDefault(x => x.BooleanValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.categorical)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.CategoricalValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.datetime)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.DatetimeValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.numeric)
                    {
                        cand_field = selected_events.FirstOrDefault(x => x.NumericValues.ContainsKey(field));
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

        /// <summary>
        /// Creates a list of donor objects with required fields from given input file. Use allfields flag to save the original fields
        /// </summary>
        public static List<Donor> ParseDonorTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            if (!table.Values.Columns.Contains(donid))
            {
                throw new Exception(string.Format("donor id must be specified in the input data as {0}", donid));
            }
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[donid] };
            foreach (DataRow row in table.Values.Rows)
            {
                var rowindex = table.Values.Rows.IndexOf(row);
                var patid = table.Values.Rows[rowindex][donid].ToString().Trim();

                var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);
                var donor = new Donor(patid, "organ_1", dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
                donorlist.Add(donor);
            }
            return donorlist;
        }


        /// <summary>
        /// Creates a list of donor objects with required fields from given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        public static List<Donor> ParseDonorTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                if (!ReturnTableColumns(table).Contains(donid))
                {
                    throw new Exception(string.Format("donor id must be specified in the input data as {0}", donid));
                }
                table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[donid] };
                foreach (DataRow row in table.Values.Rows)
                {
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][donid].ToString().Trim();

                    var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);

                    if (!donorlist.Exists(x => x.id == patid))
                    {
                        var donor = new Donor(patid, "organ_1", dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == patid).FirstOrDefault();
                        donor.BooleanValues = MergeDictionaries(donor.BooleanValues, dictionaries.BooleanValues);
                        donor.CategoricalValues = MergeDictionaries(donor.CategoricalValues, dictionaries.CategoricalValues);
                        donor.DatetimeValues = MergeDictionaries(donor.DatetimeValues, dictionaries.DatetimeValues);
                        donor.NumericValues = MergeDictionaries(donor.NumericValues, dictionaries.NumericValues);
                        donor.OriginalFields = MergeDictionaries(donor.OriginalFields, dictionaries.OriginalFields);
                    }
                }
            }
            return donorlist;
        }


        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        public static Dictionaries ParsePatientRow(string patid, DataTable table, int rowindex, Dictionary<string, RequiredField> requiredfields, bool allfields)
        {
            var dictionaries = new Dictionaries
            {
                NumericValues = new Dictionary<string, double?>(),
                DatetimeValues = new Dictionary<string, DateTime?>(),
                CategoricalValues = new Dictionary<string, string>(),
                BooleanValues = new Dictionary<string, bool>(),
                OriginalFields = new Dictionary<string, string>()
            };
            foreach (DataColumn col in table.Columns)
            {
                if (requiredfields.ContainsKey(col.ColumnName))
                {
                    var origval = table.Rows[rowindex][col.ColumnName];
                    var value = origval.ToString().Trim();
                    if (allfields)
                        dictionaries.OriginalFields.Add(col.ColumnName, value);
                    if (value == "") value = "NULL";
                    ParseField(patid, value, requiredfields[col.ColumnName], dictionaries);
                }
            }
            return dictionaries;
        }


        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        private static void ParseField(string id, string file_value, RequiredField requiredfield, Dictionaries dictionaries)
        {
            // check for null value
            if (file_value == "NULL")
            {
                if (requiredfield.Type == DataType.numeric)
                {
                    dictionaries.NumericValues.Add(requiredfield.Name, null);
                }
                else if (requiredfield.Type == DataType.datetime)
                {
                    dictionaries.DatetimeValues.Add(requiredfield.Name, null);
                }
                else if (requiredfield.Type == DataType.categorical)
                {
                    dictionaries.CategoricalValues.Add(requiredfield.Name, null);
                }
                else
                {
                    dictionaries.BooleanValues.Add(requiredfield.Name, false);
                }
            }
            else
            {
                if (requiredfield.Type == DataType.numeric)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.NumericValues.Add(requiredfield.Name, numeric_value);
                }
                else if (requiredfield.Type == DataType.datetime)
                {
                    if (!DateTime.TryParse(file_value, out DateTime datetime_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an unparsable value of " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.DatetimeValues.Add(requiredfield.Name, datetime_value);

                }
                else if (requiredfield.Type == DataType.categorical)
                {
                    if (requiredfield.checkLevels && !requiredfield.Levels.Contains(file_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + requiredfield.Name);
                    }
                    dictionaries.CategoricalValues.Add(requiredfield.Name, file_value);
                }
                else
                {
                    var boolval = file_value.ToLower() switch
                    {
                        "1" => true,
                        "0" => false,
                        "t" => true,
                        "f" => false,
                        _ => Convert.ToBoolean(file_value),
                    };
                    dictionaries.BooleanValues.Add(requiredfield.Name, boolval);
                }
            }
        }
    }
}
