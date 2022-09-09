using System;
using System.Collections.Generic;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// The interface for Events requires an Id and Event_datetime
    /// </summary>
    public interface IEvent
    {
        /// <summary>
        /// the Id as a string identifies which candidate or donor the event applies to
        /// </summary>
        string Id { get; }
        /// <summary>
        /// The Event_datetime as a DateTime identifies when the event takes place
        /// </summary>
        DateTime Event_datetime { get;  }
    }

    /// <summary>
    /// The Cand_Event class stores the event information and uses it to update candidates
    /// </summary>
    public class Cand_Event: IEvent
    {
        /// <summary>
        /// The Id is used to identify which candidate the event applies to
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// The Event_datetime is used to apply the event at the appropriate time 
        /// </summary>
        public DateTime Event_datetime { get; set; }
        /// <summary>
        /// The Dictionaries contain the values provided by parsing the event
        /// </summary>
        public Dictionary<string, object> Values { get; set; }

        /// <summary>
        /// The constuctor for the Cand_Event that saves all the information provided 
        /// </summary>
        /// <param name="id">Id in string format</param>
        /// <param name="event_datetime">Event_datetime in DateTime format</param>
        /// <param name="dictionary">the dictionary of values</param>
        public Cand_Event(string id, DateTime event_datetime, Dictionary<string, object> dictionary)
        {
            Id = id;
            Event_datetime = event_datetime;
            Values = dictionary;
        }
        /// <summary>
        /// Updates the given candidate by merging the Cand_Event dictionary values with it
        /// </summary>
        /// <param name="cand">Candidate to update</param>
        public void UpdateCand(Candidate cand)
        {
            cand.Values = MergeDictionaries(cand.Values, Values);
        }
    }

    /// <summary>
    /// The Don_Event stores the information for the donor arrival event
    /// </summary>
    public class Don_Event : IEvent
    {
        /// <summary>
        /// The Id is used as a donor id
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// The Event_datetime is used to specify when the donor arrival occurs
        /// </summary>
        public DateTime Event_datetime { get; set; }
        /// <summary>
        /// The list of organs associated with the donor for this event
        /// </summary>
        public List<string> Organs { get; set; }
        /// <summary>
        /// The dictionary contain the values for the donor
        /// </summary>
        public Dictionary<string, object> Values { get; set; }
        /// <summary>
        /// The constructor for the Don_Event that saves all the information provided
        /// </summary>
        /// <param name="id">The Id of the donor in string format</param>
        /// <param name="event_datetime">The DateTime that the donor arrival will occur</param>
        /// <param name="dictionaries">The values of the donor saved as a ValueDictionary</param>
        public Don_Event(string id, DateTime event_datetime, List<string> organs, Dictionary<string, object> dictionary)
        {
            Id = id;
            Event_datetime = event_datetime;
            Organs = organs;
            Values = dictionary;
        }

        /// <summary>
        /// Creates a donor from the information saved in the Don_Event
        /// </summary>
        /// <returns>A donor with the Id and ValueDictionary from the Don_Event</returns>
        public Donor CreateDonor()
        {
            return new Donor(Id, Organs, Values);
        }
    }
}
