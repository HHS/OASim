using System.Collections.Generic;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Donor represents a single donor and all of their input data (id, organ type, and input values)
    /// </summary>
    public class Donor
    {
        /// <summary>
        /// The Id is used to identify the donor
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// The type of organ that is being allocated in string format
        /// </summary>
        public List<string> Organs { get; set; }
        /// <summary>
        /// The dictionary containg all the values for the Donor 
        /// </summary>
        public Dictionary<string, object> Values { get; set; }

        /// <summary>
        /// The constructor used to create a Donor from the given data
        /// </summary>
        /// <param name="id">The Id in string format</param>
        /// <param name="organs">The list of organs in string format</param>
        /// <param name="dictionary">The dictionary containing the donor values</param>
        public Donor(string id, List<string> organs, Dictionary<string, object> dictionary)
        {
            Id = id;
            Organs = organs;
            Values = dictionary;
        }

        /// <summary>
        /// Creates a list of Donors with their dictionaries filled by required fields from the given table
        /// </summary>
        /// <param name="table">The DataSourceTable to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <returns>The list of Donors created from the table</returns>
        public static List<Donor> ParseDonorTable(DataSourceTable table, Dictionary<string, RequiredField> requiredfields)
        {
            var donorlist = new List<Donor>();
            var listofrows = ParseTableForData(table, requiredfields, donid);
            foreach (var (id, dictionary) in listofrows)
            {
                var donor = new Donor(id, new List<string>(), dictionary);
                donorlist.Add(donor);
            }
            return donorlist;
        }
    }
}
