using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using static MatchRunEngine.Table;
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

        public Cand_Event(string id, DateTime event_datetime, Dictionary<string, double?> numericValues, Dictionary<string, string> categoricalValues, Dictionary<string, bool> booleanValues)
        {
            Id = id;
            Event_datetime = event_datetime;
            NumericValues = numericValues ?? new Dictionary<string, double?>();
            CategoricalValues = categoricalValues ?? new Dictionary<string, string>();
            BooleanValues = booleanValues ?? new Dictionary<string, bool>();
        }

        public void AddOrUpdateCand(List<Candidate> candidates)
        {
            
        }
    }

    public class Don_Event : IEvent
    {
        public string Id { get; set; }
        public DateTime Event_datetime { get; set; }
        public Dictionary<string, double?> NumericValues { get; set; }
        public Dictionary<string, string> CategoricalValues { get; set; }
        public Dictionary<string, bool> BooleanValues { get; set; }

        public Don_Event(string id, DateTime event_datetime, Dictionary<string, double?> numericValues, Dictionary<string, string> categoricalValues, Dictionary<string, bool> booleanValues)
        {
            Id = id;
            Event_datetime = event_datetime;
            NumericValues = numericValues ?? new Dictionary<string, double?>();
            CategoricalValues = categoricalValues ?? new Dictionary<string, string>();
            BooleanValues = booleanValues ?? new Dictionary<string, bool>();
        }

        public Donor CreateDonor()
        {
            return null;
        }
    }

    public class EventHelper
    {
        public static List<IEvent> ParseEvents(List<Table> cand_tables, List<Table> don_tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var eventlist = new List<IEvent>();
            
            foreach (var table in cand_tables.Where(x => x.Type == tabletype.timevarying))
            {
                if (!table.Values.Columns.Contains(candid))
                {
                    throw new Exception(string.Format("candidate id must be specified in the input data as {0}", candid));
                }
                var reqtable = CreateRequiredTimeVaryingDataTable(candid, cand_event_datetime, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][candid].ToString().Trim();
                    var event_datetime = DateTime.Parse(reqtable.Rows[rowindex][cand_event_datetime].ToString());

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);

                    eventlist.Add(new Cand_Event(patid, event_datetime, numericfields, categoricalfields, booleanvalues));
                }
            }
            foreach (var table in don_tables.Where(x => x.Type == tabletype.timevarying))
            {
                if (!table.Values.Columns.Contains(donid))
                {
                    throw new Exception(string.Format("donor id must be specified in the input data as {0}", donid));
                }
                var reqtable = CreateRequiredTimeVaryingDataTable(donid, don_event_datetime, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][donid].ToString().Trim();
                    var event_datetime = DateTime.Parse(reqtable.Rows[rowindex][don_event_datetime].ToString());

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);

                    eventlist.Add(new Don_Event(patid, event_datetime, numericfields, categoricalfields, booleanvalues));
                }
            }

            return eventlist.OrderBy(x => x.Event_datetime).ToList();
        }
    }
}
