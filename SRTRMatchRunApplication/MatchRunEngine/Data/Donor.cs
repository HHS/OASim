using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Table;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Data.ValueDictionary;
using MatchRunEngine.Data;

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
            if (!table.Values.Columns.Contains(donid))
            {
                throw new Exception(string.Format("donor id must be specified in the input data as {0}", donid));
            }
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[donid] };
            foreach (DataRow row in table.Values.Rows)
            {
                var rowindex = table.Values.Rows.IndexOf(row);
                var patid = table.Values.Rows[rowindex][donid].ToString().Trim();

                var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);
                var donor = new Donor(patid, "organ_1", dictionaries);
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
                if (!ReturnTableColumns(table).Contains(donid))
                {
                    throw new Exception(string.Format("donor id must be specified in the input data as {0}", donid));
                }
                table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[donid] };
                foreach (DataRow row in table.Values.Rows)
                {
                    var rowindex = table.Values.Rows.IndexOf(row);
                    var patid = table.Values.Rows[rowindex][donid].ToString().Trim();

                    var dictionaries = ParsePatientRow(patid, table.Values, rowindex, requiredfields, allfields);

                    if (!donorlist.Exists(x => x.id == patid))
                    {
                        var donor = new Donor(patid, "organ_1", dictionaries);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == patid).FirstOrDefault();
                        donor.dictionaries.MergeValueDictionaries(dictionaries);
                    }
                }
            }
            return donorlist;
        }
    }
}
