using System;
using System.Collections.Generic;
using System.Linq;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.Data.ValueDictionary;
using System.Data;
using MatchRunEngine.Data;

namespace MatchRunEngine
{
    public interface IEvent
    {
        string Id { get; }
        DateTime Event_datetime { get;  }
    }

    public class Cand_Event: IEvent
    {
        public string Id { get; set; }
        public DateTime Event_datetime { get; set; }
        public ValueDictionary Dictionaries { get; set; }

        public Cand_Event(string id, DateTime event_datetime, ValueDictionary dictionaries)
        {
            Id = id;
            Event_datetime = event_datetime;
            Dictionaries = dictionaries;
        }

        public void UpdateCand(Candidate cand)
        {
           Dictionaries.MergeValueDictionaries(cand.dictionaries);
        }
    }

    public class Don_Event : IEvent
    {
        public string Id { get; set; }
        public DateTime Event_datetime { get; set; }
        public ValueDictionary Dictionaries { get; set; }

        public Don_Event(string id, DateTime event_datetime, ValueDictionary dictionaries)
        {
            Id = id;
            Event_datetime = event_datetime;
            Dictionaries = dictionaries;
        }

        public Donor GetDonor()
        {
            return new Donor(Id, "", Dictionaries);
        }
    }

    public class EventHelper
    {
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
    }
}
