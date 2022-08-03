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
        /// <summary>
        /// The dictionary of equivalencies for each donor and candidate pairing
        /// </summary>
        private Dictionary<(string don_id, string cand_id), int> NumEquivalencies { get; set; }
        /// <summary>
        /// The dictionary of default equivalencies, used when candidates had no HLA data
        /// </summary>
        private Dictionary<string, int> DefaultEquivalencies { get; set; }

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

            // tables identified as containing candidate, donor, and equivalency data
            DataTable don_table = null;
            DataTable cand_table = null;
            DataTable equiv_table = null;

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
            List<string> common_between_cand_and_equiv = cand_columns.Select(x => x.Trim()).Intersect(equiv_columns.Select(x => x.Trim())).ToList();
            List<string> common_between_equiv_and_don = equiv_columns.Select(x => x.Trim()).Intersect(don_columns.Select(x => x.Trim())).ToList();

            if (common_between_cand_and_equiv.Count != 2 || common_between_equiv_and_don.Count != 2)
                throw new Exception("improper column names for HLA tables");

            // clean the tables to ensure the equivalency counting functions correctly
            cand_table = cand_table.AsEnumerable().Distinct(DataRowComparer.Default).CopyToDataTable();
            don_table = don_table.AsEnumerable().Distinct(DataRowComparer.Default).CopyToDataTable();
            equiv_table = equiv_table.AsEnumerable().Distinct(DataRowComparer.Default).CopyToDataTable();
            // whitespace trimming LINQ syntax based on https://stackoverflow.com/a/12111647
            cand_table.AsEnumerable().ToList()
                .ForEach(row => row.ItemArray = row.ItemArray.ToList().Select(x => x.ToString().Trim()).ToArray());
            don_table.AsEnumerable().ToList()
                .ForEach(row => row.ItemArray = row.ItemArray.ToList().Select(x => x.ToString().Trim()).ToArray());
            equiv_table.AsEnumerable().ToList()
                .ForEach(row => row.ItemArray = row.ItemArray.ToList().Select(x => x.ToString().Trim()).ToArray());

            // precalculate the donor counts (maximum mismatches possible)
            var mismatches =
                from d in don_table.AsEnumerable()
                orderby d[donid]
                group d by d[donid] into grp
                select new { don_id = (string) grp.Key, max_mismatch = grp.Count() };

            // trigger eager evaluation
            mismatches = mismatches.ToList();

            // precalculate the candidate equivalencies
            var cand_equivs =
                from c_table in cand_table.AsEnumerable()
                join e_table in equiv_table.AsEnumerable()
                on new
                {
                    A = c_table[common_between_cand_and_equiv[0]],
                    B = c_table[common_between_cand_and_equiv[1]]
                }
                equals new
                {
                    A = e_table[common_between_cand_and_equiv[0]],
                    B = e_table[common_between_cand_and_equiv[1]]
                }
                select new
                {
                    cand_id = (string)c_table[candid],
                    cand_locus = (string)e_table[0],
                    antigen = (string)e_table[1],
                    don_locus = (string)e_table[2],
                    don_hla = (string)e_table[3]
                };

            // trigger eager evaluation
            cand_equivs = cand_equivs.ToList();
               

            // calculate the number of matching equivalencies between candidates and donors
            NumEquivalencies = new Dictionary<(string don_id, string cand_id), int>();
            foreach (string don_id in mismatches.Select(a => a.don_id).Distinct())
            {

                // subset the donor and mismatches tables
                var don_subset =
                    from d_table in don_table.AsEnumerable()
                    where d_table["don_id"].ToString().Equals(don_id)
                    select d_table;

                var mm_subset =
                    from m_table in mismatches
                    where m_table.don_id.ToString().Equals(don_id)
                    select m_table;

                // perform the three-way join
                var query =
                    from ce_table in cand_equivs
                    join d_table in don_subset.AsEnumerable()
                    on new
                    {
                        A = ce_table.don_locus.ToString(),
                        B = ce_table.don_hla.ToString()
                    }
                    equals new
                    {
                        A = d_table[common_between_equiv_and_don[0]].ToString(),
                        B = d_table[common_between_equiv_and_don[1]].ToString()
                    }
                    join m_table in mm_subset
                    on d_table[donid] equals m_table.don_id
                    //orderby d_table[donid]
                    //group d_table by d_table[donid] into grp
                    select new
                    {
                        cand_id = (string)ce_table.cand_id,
                        don_id = (string)d_table[donid],
                        max_mismatches = (int)m_table.max_mismatch,
                        cand_locus = (string)ce_table.cand_locus,
                        antigen = (string)ce_table.antigen,
                        don_locus = (string)ce_table.don_locus,
                        don_hla = (string)ce_table.don_hla
                    };

                // count the matches
                var counts_tbl =
                    from q in query
                    orderby q.don_id, q.cand_id
                    group q by (q.don_id, q.cand_id) into grp
                    select new
                    {
                        key = grp.Key,
                        max_mismatches = grp.FirstOrDefault().max_mismatches,
                        cnt = grp.Count(),
                        mismatches = grp.FirstOrDefault().max_mismatches - grp.Count()
                    };

                Dictionary<(string, string), int> don_equivalencies = Type switch
                {
                    HLAType.screening => counts_tbl.ToDictionary(k => k.key, e => e.cnt),
                    HLAType.mismatch => counts_tbl.ToDictionary(k => k.key, e => e.mismatches),
                    _ => throw new ArgumentException(message: "invalid enum value", paramName: nameof(Type))
                };

                NumEquivalencies = NumEquivalencies.Concat(don_equivalencies).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            }

            // TODO is there a better way of handling screening default than a dictionary full of 0s?
            DefaultEquivalencies = Type switch
            {
                HLAType.screening => mismatches.ToDictionary(k => k.don_id, e => 0),
                HLAType.mismatch  => mismatches.ToDictionary(k => k.don_id, e => e.max_mismatch),
                _                 => throw new ArgumentException(message: "invalid enum value", paramName: nameof(Type))
            };
        }

        /// <summary>
        /// Function for calculating the correct number of equivalencies for a donor/candidate pair given the <paramref name="Type"/> of the field
        /// </summary>
        /// <param name="don_id">The ID of the donor</param>
        /// <param name="cand_id">The ID of the candidate</param>
        /// <returns>The number of equivalencies for the donor/candidate pair; this is the number of matches for a <c>screening</c> field and the number of mismatches calculated as total_donor_entries - number_of_matches for a <c>mismatch field</c> </returns>
        public int GetEquivalencies(string don_id, string cand_id)
        {
            // return the equivalencies count
            return NumEquivalencies.ContainsKey((don_id, cand_id)) ? NumEquivalencies[(don_id, cand_id)] : DefaultEquivalencies[don_id];
        }
    }
}
