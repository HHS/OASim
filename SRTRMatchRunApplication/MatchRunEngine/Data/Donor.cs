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
        public Dictionary<string, double?> NumericValues { get; set; }
        public Dictionary<string, DateTime?> DatetimeValues { get; set; }
        public Dictionary<string, string> CategoricalValues { get; set; }
        public Dictionary<string, bool> BooleanValues { get; set; }
        public Dictionary<string, string> OriginalFields { get; set; }

        public Donor(string id
                    , string organType
                    , Dictionary<string, double?> NumericValues
                    , Dictionary<string, DateTime?> DatetimeValues
                    , Dictionary<string, string> CategoricalValues
                    , Dictionary<string, bool> BooleanValues
                    , Dictionary<string, string> OriginalFields)
        {
            this.id = id;
            this.organType = organType;
            // the ?? null handling allows one to create a new Donor instance with 
            // nulls passed in for any of the dictionaries - 
            // i.e. Donor my_donor = new Donor("id", "organType", null, null, null)
            // ... this functionality is used in unit tests and could hypothetically be used
            // throughout the program
            this.NumericValues = NumericValues ?? new Dictionary<string, double?>();
            this.DatetimeValues = DatetimeValues ?? new Dictionary<string, DateTime?>();
            this.CategoricalValues = CategoricalValues ?? new Dictionary<string, string>();
            this.BooleanValues = BooleanValues ?? new Dictionary<string, bool>();
            this.OriginalFields = OriginalFields ?? new Dictionary<string, string>();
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
                var donor = new Donor(patid, "organ_1", dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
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
                        var donor = new Donor(patid, "organ_1", dictionaries.NumericValues, dictionaries.DatetimeValues, dictionaries.CategoricalValues, dictionaries.BooleanValues, dictionaries.OriginalFields);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == patid).FirstOrDefault();
                        donor.BooleanValues = MergeDictionaries(donor.BooleanValues, dictionaries.BooleanValues);
                        donor.CategoricalValues = MergeDictionaries(donor.CategoricalValues, dictionaries.CategoricalValues);
                        donor.DatetimeValues = MergeDictionaries(donor.DatetimeValues, dictionaries.DatetimeValues);
                        donor.NumericValues = MergeDictionaries(donor.NumericValues, dictionaries.NumericValues);
                        donor.OriginalFields = MergeDictionaries(donor.OriginalFields, dictionaries.OriginalFields);
                    }
                }
            }
            return donorlist;
        }
    }
}
