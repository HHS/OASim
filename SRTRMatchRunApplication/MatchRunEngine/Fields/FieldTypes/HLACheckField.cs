using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;

namespace MatchRunEngine
{
    /// <summary>
    /// Defines the type of HLA to calculate
    /// </summary>
    public enum HLAType { mismatch, screening };

    /// <summary>
    /// The descriptor for the HLA Check Field which is used to deserialize from yaml
    /// </summary>
    public class HLACheckFieldDescriptor : IFieldDescriptor
    {
        /// <summary>
        /// The name of the field as defined in the input
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The type of HLA to calculate
        /// </summary>
        public HLAType? Type { get; set; }
        /// <summary>
        /// The first table
        /// </summary>
        public string Table1 { get; set; }
        /// <summary>
        /// The second table
        /// </summary>
        public string Table2 { get; set; }
        /// <summary>
        /// The third table
        /// </summary>
        public string Table3 { get; set; }
        /// <summary>
        /// The descriptor information converted to a string
        /// </summary>
        /// <returns>string representation of the descriptor</returns>
        public override string ToString() => $"name={Name}, type={Type}";
    }

    /// <summary>
    /// The HLA Check field used to evaluate the given tables
    /// </summary>
    public class HLACheckField : IField
    {
        /// <summary>
        /// The name of the field as defined in the data
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The type of HLA this field is evaluating
        /// </summary>
        public HLAType? Type { get; set; }
        // internal storage for the table identified as containing donor data
        private DataTable don_table { get; set; }
        // internal storage for the table identified as containing candidate data
        private DataTable cand_table { get; set; }
        // internal storage for the table identified as containing equivalency data
        private DataTable equiv_table { get; set; }
        // columns identified as common between the candidate and equivalency tables
        private List<string> common_between_cand_and_equiv { get; set; }
        // columns identified as common between the equivalency and donor tables
        private List<string> common_between_equiv_and_don { get; set; }
        /// <summary>
        /// The constructor for the HLA Check field that evaluates the tables and fills in the common column names
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="type">The type of the field</param>
        /// <param name="datatable1">The first table</param>
        /// <param name="datatable2">The second table</param>
        /// <param name="datatable3">The third table</param>
        public HLACheckField(string name, HLAType? type, DataTable datatable1, DataTable datatable2, DataTable datatable3)
        {
            Name = name;
            Type = type;

            List<string> cand_columns = new List<string>();
            List<string> don_columns = new List<string>();
            List<string> equiv_columns = new List<string>();

            List<DataTable> datatables = new List<DataTable>
            {
                datatable1
                , datatable2
                , datatable3
            };

            // find and assign the cand table
            foreach (DataTable table in datatables)
            {
                if (table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList().Contains(candid))
                {
                    cand_table = table;
                    datatables.Remove(table);
                    break;
                }
            }

            // find and assign the donor table
            foreach (DataTable table in datatables)
            {
                if (table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList().Contains(donid))
                {
                    don_table = table;
                    datatables.Remove(table);
                    break;
                }
            }

            if (cand_table == null || don_table == null)
                throw new Exception($"candidate id must be specified in the HLA tables as {candid} and donor id must be specified in the HLA tables as {donid}");

            // the equivalency table is whatever table is left over
            equiv_table = datatables[0];

            // trim the column names so that extra white space won't mess things up
            foreach (DataColumn column in cand_table.Columns)
                column.ColumnName = column.ColumnName.Trim();

            foreach (DataColumn column in don_table.Columns)
                column.ColumnName = column.ColumnName.Trim();

            foreach (DataColumn column in equiv_table.Columns)
                column.ColumnName = column.ColumnName.Trim();

            cand_columns = cand_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            don_columns = don_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            equiv_columns = equiv_table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            // find common column names to join on
            common_between_cand_and_equiv = cand_columns.Select(x => x.Trim()).Intersect(equiv_columns.Select(x => x.Trim())).ToList();
            common_between_equiv_and_don = equiv_columns.Select(x => x.Trim()).Intersect(don_columns.Select(x => x.Trim())).ToList();

            if (common_between_cand_and_equiv.Count != 2 || common_between_equiv_and_don.Count != 2)
                throw new Exception("improper column names for HLA tables");
        }

        /// <summary>
        /// Function for calculating the correct number of equivalencies for a donor/candidate pair given the <paramref name="Type"/> of the field
        /// </summary>
        /// <param name="don_id">The ID of the donor</param>
        /// <param name="cand_id">The ID of the candidate</param>
        /// <returns>The number of equivalencies for the donor/candidate pair; this is the number of matches for a <c>screening</c> field and the number of mismatches calculated as total_donor_entries - number_of_matches for a <c>mismatch field</c> </returns>
        public int GetEquivalencies(string don_id, string cand_id)
        {
            // subset the candidate table down to just the candidate requested
            var cand_subset =
                from c_table in cand_table.AsEnumerable().Distinct(DataRowComparer.Default)
                where c_table["cand_id"].ToString().Equals(cand_id)
                select c_table;
            // subset the donor table down to just the donor requested
            var don_subset =
                from d_table in don_table.AsEnumerable().Distinct(DataRowComparer.Default)
                where d_table["don_id"].ToString().Equals(don_id)
                select d_table;
            // perform the three-way join
            // uses Distinct(DataRowComparer.Default) to eliminate duplicate rows in each of the source tables
            var query =
                from c_table in cand_subset
                join e_table in equiv_table.AsEnumerable().Distinct(DataRowComparer.Default)
                on new
                {
                    // data needs to be trimmed so that a candidate with locus "A ", value "1 "
                    // is still seen as equivalent to a donor with locus "A", value "1" (only difference is whitespace)
                    A = c_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                    B = c_table[common_between_cand_and_equiv[1]].ToString().Trim()
                }
                equals new
                {
                    A = e_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                    B = e_table[common_between_cand_and_equiv[1]].ToString().Trim()
                }
                join d_table in don_subset
                on new
                {
                    A = e_table[common_between_equiv_and_don[0]].ToString().Trim(),
                    B = e_table[common_between_equiv_and_don[1]].ToString().Trim()
                }
                equals new
                {
                    A = d_table[common_between_equiv_and_don[0]].ToString().Trim(),
                    B = d_table[common_between_equiv_and_don[1]].ToString().Trim()
                }
                select (c_table[candid],
                        d_table[donid],
                        e_table[0],
                        e_table[1],
                        e_table[2],
                        e_table[3]);

            // calculate and return the equivalencies count based on Type
            return Type switch
            {
                HLAType.mismatch	=> don_subset.Count() - query.Count(),
                HLAType.screening	=> query.Count(),
                _                   => throw new ArgumentException(message: "invalid enum value", paramName: nameof(Type))
            };
        }
    }
}
