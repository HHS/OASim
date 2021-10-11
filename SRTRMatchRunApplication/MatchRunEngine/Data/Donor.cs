using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Table;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// Donor represents a single donor and all of their
    /// input data (id, organ type, and input values - numeric, 
    /// datetime, categorical, and boolean)
    /// </summary>
    public class Donor
    {
        public static readonly string donid = "don_id";
        public static readonly string don_event_datetime = "don_event_datetime";

        public string id { get; set; }
        public string organType { get; set; }
        public ValueDictionary dictionaries { get; set; }

        public Donor(string id, string organType, ValueDictionary dictionaries)
        {
            this.id = id;
            this.organType = organType;
            this.dictionaries = dictionaries;
        }

        /// <summary>
        /// Creates a list of donor objects with required fields from given input file. Use allfields flag to save the original fields
        /// </summary>
        public static List<Donor> ParseDonorTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            var listofrows = ParseTableForData(table, requiredfields, allfields, donid);
            foreach (var row in listofrows)
            {
                var donor = new Donor(row.id, "organ_1", row.dictionary);
                donorlist.Add(donor);
            }
            return donorlist;
        }


        /// <summary>
        /// Creates a list of donor objects with required fields from given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        public static List<Donor> ParseDonorTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<Donor>();
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                var listofrows = ParseTableForData(table, requiredfields, allfields, donid);
                foreach (var row in listofrows)
                {
                    if (!donorlist.Exists(x => x.id == row.id))
                    {
                        var donor = new Donor(row.id, "organ_1", row.dictionary);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == row.id).FirstOrDefault();
                        donor.dictionaries.MergeValueDictionaries(row.dictionary);
                    }
                }
            }
            return donorlist;
        }
    }
}
