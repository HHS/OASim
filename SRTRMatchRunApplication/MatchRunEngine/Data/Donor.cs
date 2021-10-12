using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Donor represents a single donor and all of their input data (id, organ type, and input values)
    /// </summary>
    public class Donor
    {
        /// <summary>
        /// The string "don_id" which is used to identify the id of the donor in the data 
        /// </summary>
        public static readonly string donid = "don_id";
        /// <summary>
        /// The string "don_event_datetime" which is used to identify when the donor event takes place
        /// </summary>
        public static readonly string don_event_datetime = "don_event_datetime";

        /// <summary>
        /// The Id is used to identify the donor
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// The type of organ that is being allocated in string format
        /// </summary>
        public string OrganType { get; set; }
        /// <summary>
        /// The ValueDictionary containg all the values for the Donor 
        /// </summary>
        public ValueDictionary Dictionaries { get; set; }

        /// <summary>
        /// The constructor used to create a Donor from the given data
        /// </summary>
        /// <param name="id">The Id in string format</param>
        /// <param name="organType">The OrganType in string format</param>
        /// <param name="dictionaries">The Dictionaries containing the donor values in ValueDictionary format</param>
        public Donor(string id, string organType, ValueDictionary dictionaries)
        {
            Id = id;
            OrganType = organType;
            Dictionaries = dictionaries;
        }

        /// <summary>
        /// Creates a list of Donors with their dictionaries filled by required fields from the given table. Use allfields flag to save the original fields
        /// </summary>
        /// <param name="table">The Table file to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <param name="allfields">Flag used to save the fields in their original string format in the OriginalFields dictionary if set to true. False by default</param>
        /// <returns>The list of Donors created from the table</returns>
        public static List<Donor> ParseDonorTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            var listofrows = ParseTableForData(table, requiredfields, allfields, donid);
            foreach (var (id, dictionary) in listofrows)
            {
                var donor = new Donor(id, "organ_1", dictionary);
                donorlist.Add(donor);
            }
            return donorlist;
        }

        /// <summary>
        /// Creates a list of Donors with their dictionaries filled by required fields from the given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        /// <param name="tables">List of Tables to parse to get the values</param>
        /// <param name="requiredfields">The RequiredField dictionary used to identify and convert the values</param>
        /// <param name="allfields">Flag used to save the fields in their original string format in the OriginalFields dictionary if set to true. False by default</param>
        /// <returns>The list of Donors created from the table</returns>
        public static List<Donor> ParseDonorTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                var listofrows = ParseTableForData(table, requiredfields, allfields, donid);
                foreach (var (id, dictionary) in listofrows)
                {
                    if (!donorlist.Exists(x => x.Id == id))
                    {
                        var donor = new Donor(id, "organ_1", dictionary);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.Id == id).FirstOrDefault();
                        donor.Dictionaries.MergeValueDictionaries(dictionary);
                    }
                }
            }
            return donorlist;
        }
    }
}
