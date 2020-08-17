using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static MatchRunEngine.DataClasses;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.Table;

namespace SimulationEngine
{
    public class CandidateInfo
    {
        public Candidate Candidate { get; set; }

        public bool Eligible { get; set; }

        public DateTime Eligibility_date { get; set; }

        public CandidateInfo(Candidate cand, bool eligible = false)
        {
            Candidate = cand;
            Eligible = eligible;
        }
    }

    public class CandidateInfoHelper
    {
        public static Dictionary<string, CandidateInfo> CreateCandidateInfo(List<Table> cand_tables, List<Cand_Event> cand_events, Dictionary<string, RequiredField> requiredfields)
        {
            var candinfo_dict = new Dictionary<string, CandidateInfo>();
            var first_event = cand_events.First().Event_datetime;
            var cand_req_fields = ReturnTableColumns(cand_tables).Intersect(requiredfields.Select(x => x.Key)).ToList();
            var candidates = ParseCandidateTables(cand_tables, requiredfields, false);
            foreach (var cand in candidates)
            {
                var candfields = new List<string>();
                candfields.AddRange(cand.BooleanValues.Keys.ToList());
                candfields.AddRange(cand.CategoricalValues.Keys.ToList());
                candfields.AddRange(cand.NumericValues.Keys.ToList());
                if (candfields.Except(cand_req_fields).Any())
                {
                    candinfo_dict.Add(cand.id, new CandidateInfo(cand));
                }
                else
                {
                    var newcandinfo = new CandidateInfo(cand, true)
                    {
                        Eligibility_date = first_event
                    };
                    candinfo_dict.Add(cand.id, newcandinfo);
                }
            }
            foreach (var cand_event in cand_events.GroupBy(x => x.Id))
            {
                // check for event duplicates
                var same_eventtime = cand_event.GroupBy(x => x.Event_datetime).Where(y => y.Count() > 1);
                if (same_eventtime.Any())
                {
                    var fields = new List<string>();
                    foreach (var thing in same_eventtime)
                    {
                        foreach (Cand_Event candevent in thing)
                        {
                            fields.AddRange(candevent.BooleanValues.Keys.ToList());
                            fields.AddRange(candevent.CategoricalValues.Keys.ToList());
                            fields.AddRange(candevent.NumericValues.Keys.ToList());
                        }
                    }
                    if (fields.Count != fields.Distinct().Count())
                    {
                        throw new Exception("duplicate field values with the same event_datetime");
                    }
                }
                // add and/or check eligiblity
                if (!candinfo_dict.ContainsKey(cand_event.First().Id))
                {
                    var cand = new Candidate(cand_event.First().Id, new[] { "", "" }, new Dictionary<string, double?>(), new Dictionary<string, string>(), new Dictionary<string, bool>(), new Dictionary<string, string>());
                    candinfo_dict.Add(cand.id, new CandidateInfo(cand));
                }
                var candidateInfo = candinfo_dict[cand_event.First().Id];
                if (candidateInfo.Eligible) continue;
                var first_events = new List<DateTime>();
                foreach (var field in cand_req_fields)
                {
                    Cand_Event cand_field = null;
                    if (requiredfields[field].Type == DataType.boolean)
                    {
                        cand_field = cand_event.FirstOrDefault(x => x.BooleanValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.categorical)
                    {
                        cand_field = cand_event.FirstOrDefault(x => x.CategoricalValues.ContainsKey(field));
                    }
                    else if (requiredfields[field].Type == DataType.numeric)
                    {
                        cand_field = cand_event.FirstOrDefault(x => x.NumericValues.ContainsKey(field));
                    }
                    if (cand_field != null)
                    {
                        first_events.Add(cand_field.Event_datetime);
                    }
                }
                candidateInfo.Eligibility_date = first_events.OrderByDescending(x => x).First();
            }
            return candinfo_dict;
        }


        public List<Candidate> ReturnEligibleCandidates(List<CandidateInfo> candinfo)
        {
            return candinfo.Where(x => x.Eligible).Select(y => y.Candidate).ToList();
        }
    }
}
