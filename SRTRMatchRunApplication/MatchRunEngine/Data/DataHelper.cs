using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using static MatchRunEngine.ValueDictionary;
using static MatchRunEngine.TableHelper;


namespace MatchRunEngine
{
    /// <summary>
    /// Provides functions to parse data for use with candidates, donors and events
    /// </summary>
    public class DataHelper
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
        /// The string "don_id" which is used to identify the id of the donor in the data 
        /// </summary>
        public static readonly string donid = "don_id";
        /// <summary>
        /// The string "don_event_datetime" which is used to identify when the donor event takes place
        /// </summary>
        public static readonly string don_event_datetime = "don_event_datetime";
        /// <summary>
        /// The string "don_organs" which is used to identify the organs made available by the donor
        /// </summary>
        public static readonly string don_organs = "don_organs";

        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        /// <param name="id">Id (cand or don) used to identify patient for error messages</param>
        /// <param name="file_value">The value to parse in string format</param>
        /// <param name="requiredfield">The required field corresponding to the value</param>
        /// <param name="dictionaries">The ValueDictionary to add the parsed value to</param>
        public static void ParseField(string id, string file_value, RequiredField requiredfield, ValueDictionary dictionaries)
        {
            // check for null value
            if (file_value == "NULL")
            {
                switch (requiredfield.Type)
                {
                    case DataType.categorical:
                        dictionaries.CategoricalValues.Add(requiredfield.Name, null);
                        break;
                    case DataType.numeric:
                        dictionaries.NumericValues.Add(requiredfield.Name, null);
                        break;
                    case DataType.boolean:
                        dictionaries.BooleanValues.Add(requiredfield.Name, false);
                        break;
                    case DataType.datetime:
                        dictionaries.DatetimeValues.Add(requiredfield.Name, null);
                        break;
                    case DataType.collection:
                        throw new NotImplementedException();
                    default:
                        throw new NotImplementedException();
                }
            }
            else
            {
                switch (requiredfield.Type)
                {
                    case DataType.categorical:
                        // if we need to verify that the value is eligible, check if the requiredfield levels contain it
                        if (requiredfield.CheckLevels && !requiredfield.Levels.Contains(file_value))
                        {
                            throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + requiredfield.Name);
                        }
                        dictionaries.CategoricalValues.Add(requiredfield.Name, file_value);
                        break;
                    case DataType.numeric:
                        // try parsing the value as a double and exit with an error message if it fails
                        if (!double.TryParse(file_value, out double numeric_value))
                        {
                            throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + requiredfield.Name);
                        }
                        dictionaries.NumericValues.Add(requiredfield.Name, numeric_value); 
                        break;
                    case DataType.boolean:
                        // try converting the string to a bool
                        var boolval = file_value.ToLower() switch
                        {
                            "1" => true,
                            "0" => false,
                            "t" => true,
                            "f" => false,
                            _ => Convert.ToBoolean(file_value),
                        };
                        dictionaries.BooleanValues.Add(requiredfield.Name, boolval);
                        break;
                    case DataType.datetime:
                        // try parsing the value as a DateTime and exit with an error message if it fails
                        if (!DateTime.TryParse(file_value, out DateTime datetime_value))
                        {
                            throw new ArgumentException("Error: Candidate with ID " + id + " has an unparsable value of " + file_value + " for " + requiredfield.Name);
                        }
                        dictionaries.DatetimeValues.Add(requiredfield.Name, datetime_value); 
                        break;
                    case DataType.collection:
                        throw new NotImplementedException();
                    default:
                        throw new NotImplementedException();
                }
            }
        }

        /// <summary>
        /// Parses and creates a list of events (cand and don) from the given files
        /// </summary>
        /// <param name="files">List of DataFiles to parse</param>
        /// <param name="requiredfields">Dictionary of RequiredFields to check values</param>
        /// <param name="allfields">Flag to check if it should save the original values in string format</param>
        /// <returns>Queue of Events (Cand_Event and Don_Event) ordered by Event_datetime</returns>
        public static Queue<IEvent> ParseEvents(List<DataFile> files, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var eventlist = new List<IEvent>();
            string idcol;
            string eventcol;

            // get organs table by combining all the don_organs files
            var organs_tbl = GetOrganTable(files.Where(x => x.Type == FileType.don_organs).ToList());

            // parse each time varying file to create events
            foreach (var file in files.Where(x => x.Type == FileType.cand_timevarying || x.Type == FileType.don_info))
            {
                if (file.Type is FileType.cand_timevarying)
                {
                    idcol = candid;
                    eventcol = cand_event_datetime;
                }
                else if (file.Type is FileType.don_info)
                {
                    idcol = donid;
                    eventcol = don_event_datetime;
                }
                else
                {
                    throw new Exception($"Cand or don id must be specified in the {file.Name} file");
                }

                try
                {
                    var headerfound = false;
                    var reqheaders = new List<(int index, string name)>();
                    var idcolindex = 0;
                    var eventcolindex = 0;

                    var linecount = 0;
                    var stopwatch = new Stopwatch();
                    stopwatch.Start();

                    foreach (var line in File.ReadLines(file.FilePath))
                    {
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                        if (!headerfound)
                        {
                            var cells = line.Replace("\"", "").Trim().Split(',');
                            for (int i = 0; i < cells.Length; i++)
                            {
                                if (cells[i] == idcol) idcolindex = i;
                                else if (cells[i] == eventcol) eventcolindex = i;

                                if (requiredfields.ContainsKey(cells[i]))
                                {
                                    reqheaders.Add((i, cells[i]));
                                }
                            }
                            headerfound = true;
                        }
                        else
                        {
                            var cells = line.Replace("\"", "").Trim().Split(',');
                            var dictionaries = new ValueDictionary();

                            var patid = cells[idcolindex];
                            var eventtime = DateTime.Parse(cells[eventcolindex]);

                            foreach (var (index, name) in reqheaders)
                            {
                                var value = cells[index];
                                if (allfields) dictionaries.OriginalFields.Add(name, cells[index]);

                                if (value == "") value = "NULL";

                                ParseField(patid, value, requiredfields[name], dictionaries);
                            }

                            if (idcol == candid)
                            {
                                eventlist.Add(new Cand_Event(patid, eventtime, dictionaries));
                            }
                            else if (idcol == donid)
                            {
                                List<string> organs = (
                                    from orow in organs_tbl.AsEnumerable()
                                    let organ = orow.Field<string>(don_organs)
                                    where orow[donid].Equals(cells[idcolindex])
                                    select organ
                                    ).ToList();
                                eventlist.Add(new Don_Event(patid, eventtime, organs, dictionaries));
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

            // check for duplicate cand events
            var cand_events = eventlist.Where(x => x is Cand_Event).Select(y => y as Cand_Event);
            var same_eventtime = cand_events.GroupBy(x => new { x.Event_datetime, x.Id }).Where(y => y.Count() > 1);
            if (same_eventtime.Any())
            {
                foreach (var eventtime in same_eventtime)
                {
                    var fields = new List<string>();
                    foreach (Cand_Event candevent in eventtime)
                    {
                        fields.AddRange(GetListOfKeys(candevent.Dictionaries));
                    }
                    if (fields.Count != fields.Distinct().Count())
                    {
                        throw new Exception("duplicate field values with the same event_datetime " + same_eventtime.First().Key);
                    }
                }
            }

            return new Queue<IEvent>(eventlist.OrderBy(x => x.Event_datetime));
        }

        /// <summary>
        /// Returns a list of data (cand or don) given a table, primary key and requiredfields
        /// </summary>
        /// <param name="table">The DataSourceTable to parse for values</param>
        /// <param name="requiredfields">Dictionary of RequiredFields to check values</param>
        /// <param name="allfields">Flag to check if it should save the original values in string format</param>
        /// <param name="id">Patient Id used as a key</param>
        /// <returns>List of tuples of the patient id and its dictionary</returns>
        public static List<(string id, ValueDictionary dictionary)> ParseTableForData(DataSourceTable table, Dictionary<string, RequiredField> requiredfields, bool allfields, string id)
        {
            if (!table.Values.Columns.Contains(id))
            {
                throw new Exception($"table {table.Name} must have an id specified in the input data as {id}");
            }
            try
            {
                var listofrows = new List<(string id, ValueDictionary dictionary)>();
                table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[id] };
                foreach (DataRow row in table.Values.Rows)
                {
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][id].ToString().Trim();


                    var dictionaries = new ValueDictionary();
                    foreach (DataColumn col in table.Values.Columns)
                    {
                        if (requiredfields.ContainsKey(col.ColumnName))
                        {
                            var origval = table.Values.Rows[rowindex][col.ColumnName];
                            var value = origval.ToString().Trim();
                            if (allfields)
                                dictionaries.OriginalFields.Add(col.ColumnName, value);
                            if (value == "") value = "NULL";
                            ParseField(patid, value, requiredfields[col.ColumnName], dictionaries);
                        }
                    }
                    listofrows.Add((patid, dictionaries));
                }
                return listofrows;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error parsing {table.Name}: {ex.Message}");
            }
        }

        public static DataTable GetOrganTable(List<DataFile> datafiles)
        {
            // construct a merged table of all donor organ input data
            var organs_tbl = new DataTable();
            organs_tbl.Columns.Add(donid, typeof(string));
            organs_tbl.Columns.Add(don_organs, typeof(string));
            foreach (var table in datafiles)
            {
                try
                {
                    var foundheader = false;
                    var idcolindex = 0;
                    var donorgansindex = 0;

                    var stopwatch = new Stopwatch();
                    stopwatch.Start();

                    foreach (var line in File.ReadLines(table.FilePath))
                    {
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                        var cells = line.Replace("\"", "").Split(',');
                        if (!foundheader)
                        {
                            idcolindex = Array.IndexOf(cells, donid);
                            donorgansindex = Array.IndexOf(cells, don_organs);
                            foundheader = true;
                        }
                        else
                        {
                            var dr = organs_tbl.NewRow();
                            dr[0] = cells[idcolindex];
                            dr[1] = cells[donorgansindex];
                            organs_tbl.Rows.Add(dr);
                        }
                    }
                    organs_tbl.AcceptChanges();

                    stopwatch.Stop();
                    query_info.Add((Path.GetFileName(table.FilePath), stopwatch.Elapsed.TotalSeconds, organs_tbl.Rows.Count));
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error parsing {table.Name}: {ex.Message}");
                }
            }

            return organs_tbl;
        }
    }
}
