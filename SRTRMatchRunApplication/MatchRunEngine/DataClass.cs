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
        public class Candidate : IComparable<Candidate>
        {
            public string id { get; set; }
            public List<string> organsNeeded { get; set; } = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, DateTime?> DatetimeValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
            public Dictionary<string, bool> BooleanValues { get; set; }
            public Dictionary<string, string> OriginalFields { get; set; }

            public MRFunction.MRResult MatchRunResult { get; set; }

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
            }

            /// <summary>
            /// Compares candidates by tier and then their sort fields. Either candidate can be null
            /// </summary>
            public int CompareTo(Candidate other)
            {
                int ret;
                if (other.MatchRunResult is null)
                    ret = 1;
                else if (MatchRunResult is null)
                    ret = -1;
                else
                    ret = MatchRunResult.tier.CompareTo(other.MatchRunResult.tier);

                if (ret == 0)
                {
                    for (int i = 0; i < MatchRunResult.sortfields.Count; i++)
                    {
                        if (other.MatchRunResult.sortfields[i].value is DateTime && MatchRunResult.sortfields[i].value is DateTime)
                            ret = (Convert.ToDateTime(other.MatchRunResult.sortfields[i].value)).CompareTo(Convert.ToDateTime(MatchRunResult.sortfields[i].value));
                        else if (other.MatchRunResult.sortfields[i].value is double && MatchRunResult.sortfields[i].value is double)
                            ret = (Convert.ToDouble(other.MatchRunResult.sortfields[i].value)).CompareTo(Convert.ToDouble(MatchRunResult.sortfields[i].value));
                        else throw new Exception("candidates could not be compared: " + other.id + ", " + id);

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
        /// Creates a list of candidate objects with required fields from given table. Use allfields flag to save the original fields
        /// </summary>
        public static List<Candidate> ParseCandidateTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<Candidate>();
            if (!table.Values.Columns.Contains(candid))
            {
                throw new Exception(string.Format("candidate id must be specified in the input data as {0}", candid));
            }
            var reqtable = CreateRequiredDataTable(candid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var datetimefields = new Dictionary<string, DateTime?>();
                var categoricalfields = new Dictionary<string, string>();
                var booleanvalues = new Dictionary<string, bool>();
                var origfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][candid].ToString().Trim();

                ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, datetimefields, categoricalfields, booleanvalues, origfields, allfields);
                var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, numericfields, datetimefields, categoricalfields, booleanvalues, origfields);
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
                var reqtable = CreateRequiredDataTable(candid, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var datetimefields = new Dictionary<string, DateTime?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][candid].ToString().Trim();

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, datetimefields, categoricalfields, booleanvalues, origfields, allfields);

                    if (!candidatelist.Exists(x => x.id == patid))
                    {
                        var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, numericfields, datetimefields, categoricalfields, booleanvalues, origfields);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.id == patid).FirstOrDefault();
                        candidate.BooleanValues.Concat(booleanvalues);
                        candidate.CategoricalValues.Concat(categoricalfields);
                        candidate.DatetimeValues.Concat(datetimefields);
                        candidate.NumericValues.Concat(numericfields);
                        candidate.OriginalFields.Concat(origfields);
                    }
                }
            }
            return candidatelist;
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
            var reqtable = CreateRequiredDataTable(donid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var datetimefields = new Dictionary<string, DateTime?>();
                var categoricalfields = new Dictionary<string, string>();
                var booleanvalues = new Dictionary<string, bool>();
                var origfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][donid].ToString().Trim();

                ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, datetimefields, categoricalfields, booleanvalues, origfields, allfields);
                var donor = new Donor(patid, "organ_1", numericfields, datetimefields, categoricalfields, booleanvalues, origfields);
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
                var reqtable = CreateRequiredDataTable(donid, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var datetimefields = new Dictionary<string, DateTime?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][donid].ToString().Trim();

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, datetimefields, categoricalfields, booleanvalues, origfields, allfields);

                    if (!donorlist.Exists(x => x.id == patid))
                    {
                        var donor = new Donor(patid, "organ_1", numericfields, datetimefields, categoricalfields, booleanvalues, origfields);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == patid).FirstOrDefault();
                        donor.BooleanValues.Concat(booleanvalues);
                        donor.CategoricalValues.Concat(categoricalfields);
                        donor.DatetimeValues.Concat(datetimefields);
                        donor.NumericValues.Concat(numericfields);
                        donor.OriginalFields.Concat(origfields);
                    }
                }
            }
            return donorlist;
        }

        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        private static void ParsePatientRow(string patid
                                            , DataTable table
                                            , int rowindex
                                            , Dictionary<string, RequiredField> requiredfields
                                            , Dictionary<string, double?> numericfields
                                            , Dictionary<string, DateTime?> datetimefields
                                            , Dictionary<string, string> categoricalfields
                                            , Dictionary<string, bool> booleanfields
                                            , Dictionary<string, string> origfields
                                            , bool allfields)
        {
            foreach (DataColumn col in table.Columns)
            {
                var origval = table.Rows[rowindex][col.ColumnName];
                var value = origval.ToString().Trim();
                if (allfields)
                    origfields.Add(col.ColumnName, value);
                if (value == "") value = "NULL";
                ParseField(value, col.ColumnName, requiredfields, numericfields, datetimefields, categoricalfields, booleanfields, patid);
            }
        }

        /// <summary>
        /// Returns a DataTable with only the required columns and the index as the primary key
        /// </summary>
        private static DataTable CreateRequiredDataTable(string index, Table table, Dictionary<string, RequiredField> requiredfields)
        {
            var reqid = new Dictionary<string, RequiredField>(requiredfields);
            if (!reqid.ContainsKey(index))
            {
                reqid.Add(index, new RequiredField(index, DataType.categorical, new HashSet<string>()));
            }
            var headers = ReturnTableColumns(table);
            var removecolumns = headers.Except(reqid.Select(x => x.Key));
            foreach (var col in removecolumns)
            {
                table.Values.Columns.Remove(col);
            }
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[index] };
            return table.Values;
        }

        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        private static void ParseField(string file_value
                                      , string fieldname
                                      , Dictionary<string, RequiredField> requiredfields
                                      , Dictionary<string, double?> numericfields
                                      , Dictionary<string, DateTime?> datetimefields
                                      , Dictionary<string, string> categoricalfields
                                      , Dictionary<string, bool> booleanfields
                                      , string id)
        {
            var field = requiredfields[fieldname];
            // check for null value
            if (file_value == "NULL")
            {
                if (field.Type == DataType.numeric)
                {
                    numericfields.Add(fieldname, null);
                }
                else if (field.Type == DataType.datetime)
                {
                    datetimefields.Add(fieldname, null);
                }
                else if (field.Type == DataType.categorical)
                {
                    categoricalfields.Add(fieldname, null);
                }
                else
                {
                    booleanfields.Add(fieldname, false);
                }
            }
            else
            {
                if (field.Type == DataType.numeric)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an unparsable value of " + file_value + " for " + fieldname);
                    }
                    numericfields.Add(fieldname, numeric_value);
                }
                else if (field.Type == DataType.datetime)
                {
                    if (!DateTime.TryParse(file_value, out DateTime datetime_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an unparsable value of " + file_value + " for " + fieldname);
                    }
                    datetimefields.Add(fieldname, datetime_value);
                }
                else if (field.Type == DataType.categorical)
                {
                    if (field.checkLevels && !field.Levels.Contains(file_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + fieldname);
                    }
                    categoricalfields.Add(fieldname, file_value);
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
                    booleanfields.Add(fieldname, boolval);
                }
            }
        }
    }
}
