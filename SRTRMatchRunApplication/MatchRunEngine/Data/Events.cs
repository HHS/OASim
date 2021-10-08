using System;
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
}
