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
        public Dictionary<(string don_id, string cand_id), int> NumEquivalencies { get; set; }
        /// <summary>
        /// The constructor for the HLA Check field that evaluates the tables and fills in the NumEquivalencies dictionary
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

            DataTable cand_table = null;
            DataTable equiv_table = null;
            DataTable don_table = null;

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
                throw new Exception(string.Format("candidate id must be specified in the HLA tables as {0} and donor id must be specified in the HLA tables as {1}"
                    , candid, donid));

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

            // group by donor id
            Dictionary<string, HashSet<(string, string)>> query = don_table.AsEnumerable().GroupBy(x => x[0].ToString(), x => (x[1].ToString(), x[2].ToString())).ToDictionary(x => x.Key, x => new HashSet<(string, string)>(x));

            Dictionary<(string, string), string> rows1 = new Dictionary<(string, string), string>();
            Dictionary<(string, string), string> rows2 = new Dictionary<(string, string), string>();

            // find how many unique hla values each donor has
            foreach (KeyValuePair<string, HashSet<(string, string)>> entry in query)
            {
                foreach ((string, string) pair in entry.Value)
                {
                    if (!rows1.ContainsKey((entry.Key, pair.Item1)))
                        rows1.Add((entry.Key, pair.Item1), pair.Item2);
                    else rows2.Add((entry.Key, pair.Item1), pair.Item2);
                }
            }

            Dictionary<string, int> counts_per_donor = query.ToDictionary(x => x.Key, x => x.Value.Count);

            Dictionary<(string don_id, string cand_id), int> num_mismatches = new Dictionary<(string don_id, string cand_id), int>();
            Dictionary<(string don_id, string cand_id), int> num_matches = new Dictionary<(string don_id, string cand_id), int>();

            // create hashsets of all don_ids and cand_ids
            HashSet<string> don_ids = new HashSet<string>(query.Keys);
            HashSet<string> cand_ids = new HashSet<string>(cand_table.AsEnumerable().Select(x => x.Field<string>(candid)));

            // fill num_mismatches with the number of unique hla values as the default value
            // since that's the max number of mismatches possible 
            foreach (string don_id in don_ids)
                foreach (string cand_id in cand_ids)
                    num_mismatches.Add((don_id, cand_id), counts_per_donor[don_id]);

            HashSet<(string, string, string, string)> results1 = new HashSet<(string, string, string, string)>();
            HashSet<(string, string, string, string)> results2 = new HashSet<(string, string, string, string)>();

            // do the join
            DataTable don_table1 = new DataTable();
            foreach (string column_name in don_columns)
            {
                DataColumn column = new DataColumn();
                column.DataType = typeof(string);
                column.ColumnName = column_name;
                don_table1.Columns.Add(column);
            }
            foreach (KeyValuePair<(string, string), string> entry in rows1)
            {
                // this assumes that the don table columns are in the order of: don_id, don_locus, don_hla (though the names don't have to be exactly that)
                DataRow row = don_table1.NewRow();
                row[don_columns[0]] = entry.Key.Item1;
                row[don_columns[1]] = entry.Key.Item2;
                row[don_columns[2]] = entry.Value;
                don_table1.Rows.Add(row);
            }
            results1 = new HashSet<(string, string, string, string)>(from c_table in cand_table.AsEnumerable()
                                                                     join e_table in equiv_table.AsEnumerable()
                                                                     on new
                                                                     {
                                                                         A = c_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                                         B = c_table[common_between_cand_and_equiv[1]].ToString().Trim()
                                                                     }
                                                                     equals new
                                                                     {
                                                                         A = e_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                                         B = e_table[common_between_cand_and_equiv[1]].ToString().Trim()
                                                                     }
                                                                     join d_table in don_table1.AsEnumerable()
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
                                                                     select (c_table[candid].ToString().Trim()
                                                                     , d_table[donid].ToString().Trim()
                                                                     , e_table[equiv_columns[0]].ToString().Trim()
                                                                     , e_table[equiv_columns[2]].ToString().Trim()));

            if (rows2.Count > 0)
            {
                DataTable don_table2 = new DataTable();
                foreach (string column_name in don_columns)
                {
                    DataColumn column = new DataColumn();
                    column.DataType = typeof(string);
                    column.ColumnName = column_name;
                    don_table2.Columns.Add(column);
                }
                foreach (KeyValuePair<(string, string), string> entry in rows2)
                {
                    // this assumes that the don table columns are in the order of: don_id, don_locus, don_hla (though the names don't have to be exactly that)
                    DataRow row = don_table2.NewRow();
                    row[don_columns[0]] = entry.Key.Item1;
                    row[don_columns[1]] = entry.Key.Item2;
                    row[don_columns[2]] = entry.Value;
                    don_table2.Rows.Add(row);
                }
                results2 = new HashSet<(string, string, string, string)>(from c_table in cand_table.AsEnumerable()
                                                                         join e_table in equiv_table.AsEnumerable()
                                                                         on new
                                                                         {
                                                                             A = c_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                                             B = c_table[common_between_cand_and_equiv[1]].ToString().Trim()
                                                                         }
                                                                         equals new
                                                                         {
                                                                             A = e_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                                             B = e_table[common_between_cand_and_equiv[1]].ToString().Trim()
                                                                         }
                                                                         join d_table in don_table2.AsEnumerable()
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
                                                                         select (c_table[candid].ToString().Trim()
                                                                         , d_table[donid].ToString().Trim()
                                                                         , e_table[equiv_columns[0]].ToString().Trim()
                                                                         , e_table[equiv_columns[2]].ToString().Trim()));
            }

            List<(string, string, string, string)> results = new List<(string, string, string, string)>();
            results.AddRange(results1);
            results.AddRange(results2);

            // group by cand_id
            Dictionary<string, List<string>> grouped_results = results.GroupBy(x => x.Item1, x => x.Item2).ToDictionary(x => x.Key, x => x.ToList());

            // find num matches for each donor/candidate pair
            foreach (KeyValuePair<string, List<string>> entry in grouped_results)
            {
                foreach (string don_id in entry.Value)
                {
                    if (!num_matches.ContainsKey((don_id, entry.Key)))
                        num_matches.Add((don_id, entry.Key), 1);
                    else num_matches[(don_id, entry.Key)] += 1;
                }
            }

            // number of mismatches = number of unique donor hla values - number of matches
            foreach (KeyValuePair<(string don_id, string cand_id), int> entry in num_matches)
                num_mismatches[entry.Key] -= num_matches[entry.Key];

            // fill in a default value so that if a candidate has no hla data,
            // they have a full mismatch (or, their number of mismatches equals the number
            // of unique donor HLA values)
            foreach (string don_id in don_ids)
            {
                num_mismatches[(don_id, "default")] = counts_per_donor[don_id];
                num_matches[(don_id, "default")] = 0;
            }

            switch (Type)
            {
                case HLAType.mismatch:
                    NumEquivalencies = num_mismatches;
                    break;
                case HLAType.screening:
                    NumEquivalencies = num_matches;
                    break;
                default:
                    throw new ArgumentException("!hlacheck fields require a Type parameter of mismatch or screening");
            }
        }
    }
}
