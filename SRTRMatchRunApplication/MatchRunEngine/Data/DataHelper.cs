using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;

namespace MatchRunEngine
{
    public class DataHelper
    {
        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        public static ValueDictionary ParsePatientRow(string patid, DataTable table, int rowindex, Dictionary<string, RequiredField> requiredfields, bool allfields)
        {
            var dictionaries = new ValueDictionary();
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
        private static void ParseField(string id, string file_value, RequiredField requiredfield, ValueDictionary dictionaries)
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

        /// <summary>
        /// Parses and creates a list of events from the given tables
        /// </summary>
        public static List<IEvent> ParseEvents(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var eventlist = new List<IEvent>();
            string idcol;
            string eventcol;

            foreach (var table in tables.Where(x => x.Type == tabletype.timevarying))
            {
                if (table.Values.Columns.Contains(candid))
                {
                    idcol = candid;
                    eventcol = cand_event_datetime;
                }
                else if (table.Values.Columns.Contains(donid))
                {
                    idcol = donid;
                    eventcol = don_event_datetime;
                }
                else
                {
                    throw new Exception(string.Format("Cand or don id must be specified in the {0} table", table.Name));
                }

                table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[idcol], table.Values.Columns[eventcol] };
                foreach (DataRow row in table.Values.Rows)
                {
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][idcol].ToString().Trim();
                    var event_datetime = DateTime.Parse(table.Values.Rows[rowindex][eventcol].ToString());

                    var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);
                    if (idcol == candid)
                    {
                        eventlist.Add(new Cand_Event(patid, event_datetime, dictionaries));
                    }
                    else if (idcol == donid)
                    {
                        eventlist.Add(new Don_Event(patid, event_datetime, dictionaries));
                    }
                }
            }
            return eventlist.OrderBy(x => x.Event_datetime).ToList();
        }

        /// <summary>
        /// Gets the first candidate event matching the given field. Returns null if none found
        /// </summary>
        public static Cand_Event GetFirstCandEvent(string field, IEnumerable<Cand_Event> selected_events, Dictionary<string, RequiredField> requiredfields)
        {
            Cand_Event cand_field = null;
            cand_field = requiredfields[field].Type switch
            {
                DataType.boolean => selected_events.FirstOrDefault(x => x.Dictionaries.BooleanValues.ContainsKey(field)),
                DataType.categorical => selected_events.FirstOrDefault(x => x.Dictionaries.CategoricalValues.ContainsKey(field)),
                DataType.numeric => selected_events.FirstOrDefault(x => x.Dictionaries.NumericValues.ContainsKey(field)),
                DataType.datetime => selected_events.FirstOrDefault(x => x.Dictionaries.DatetimeValues.ContainsKey(field)),
                DataType.collection => throw new NotImplementedException(),
                _ => throw new NotImplementedException(),
            };

            if (cand_field != null)
            {
                return cand_field;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Returns a list of data (cand or don) given a table, primary key and requiredfields
        /// </summary>
        public static List<(string id, ValueDictionary dictionary)> ParseTableForData(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields, string id)
        {
            if (!table.Values.Columns.Contains(id))
            {
                throw new Exception(string.Format("table {0} must have an id specified in the input data as {1}", table.Name, id));
            }
            var listofrows = new List<(string id, ValueDictionary dictionary)>();
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[id] };
            foreach (DataRow row in table.Values.Rows)
            {
                var rowindex = table.Values.Rows.IndexOf(row);
                var patid = table.Values.Rows[rowindex][id].ToString().Trim();

                var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);

                listofrows.Add((patid, dictionaries));
            }
            return listofrows;
        }
    }
}
