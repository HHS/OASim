using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using static MatchRunEngine.DataClasses;
using System.Data;

namespace SimulationEngine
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
        public Dictionary<string, double?> NumericValues { get; set; }
        public Dictionary<string, string> CategoricalValues { get; set; }
        public Dictionary<string, bool> BooleanValues { get; set; }
        public Dictionary<string, string> OriginalFields { get; set; }

        public Cand_Event(string id, DateTime event_datetime, Dictionary<string, double?> numericvalues, Dictionary<string, string> categoricalvalues, Dictionary<string, bool> booleanvalues, Dictionary<string, string> originalfields)
        {
            Id = id;
            Event_datetime = event_datetime;
            NumericValues = numericvalues;
            CategoricalValues = categoricalvalues;
            BooleanValues = booleanvalues;
            OriginalFields = originalfields;
        }

        public void AddOrUpdateCand(List<Candidate> candidates)
        {
            if (!candidates.Exists(x => x.id == Id))
            {
                candidates.Add(new Candidate(Id, new[] { "", "" }, NumericValues, CategoricalValues, BooleanValues, OriginalFields));
            }
            else
            {
                var cand = candidates.Where(x => x.id == Id).FirstOrDefault();
                cand.BooleanValues = MergeDictionaries(cand.BooleanValues, BooleanValues);
                cand.CategoricalValues = MergeDictionaries(cand.CategoricalValues,CategoricalValues);
                cand.NumericValues = MergeDictionaries(cand.NumericValues, NumericValues);
                cand.OriginalFields = MergeDictionaries(cand.OriginalFields, OriginalFields);
            }
        }
    }

    public class Don_Event : IEvent
    {
        public string Id { get; set; }
        public DateTime Event_datetime { get; set; }
        public Dictionary<string, double?> NumericValues { get; set; }
        public Dictionary<string, string> CategoricalValues { get; set; }
        public Dictionary<string, bool> BooleanValues { get; set; }
        public Dictionary<string, string> OriginalFields { get; set; }

        public Don_Event(string id, DateTime event_datetime, Dictionary<string, double?> numericvalues, Dictionary<string, string> categoricalvalues, Dictionary<string, bool> booleanvalues, Dictionary<string, string> originalfields)
        {
            Id = id;
            Event_datetime = event_datetime;
            NumericValues = numericvalues;
            CategoricalValues = categoricalvalues;
            BooleanValues = booleanvalues;
            OriginalFields = originalfields;
        }

        public Donor GetDonor()
        {
            return new Donor(Id, "", NumericValues, CategoricalValues, BooleanValues, OriginalFields);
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
                    var numericfields = new Dictionary<string, double?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][idcol].ToString().Trim();
                    var event_datetime = DateTime.Parse(table.Values.Rows[rowindex][eventcol].ToString());

                    ParsePatientRow(patid, table.Values, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);
                    if (idcol == candid)
                    {
                        var candidate = new Candidate(patid, new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields, booleanvalues, origfields);
                        eventlist.Add(new Cand_Event(patid, event_datetime, numericfields, categoricalfields, booleanvalues, origfields));
                    }
                    else if (idcol == donid)
                    {
                        var donor = new Donor(patid, "organ_1", numericfields, categoricalfields, booleanvalues, origfields);
                        eventlist.Add(new Don_Event(patid, event_datetime, numericfields, categoricalfields, booleanvalues, origfields));
                    }
                }
            }
            return eventlist.OrderBy(x => x.Event_datetime).ToList();
        }
    }
}
