using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MatchRunEngine
{
    public interface IField
    {
        string Name { get; }
    }

    public class InputField : IField
    {
        public enum InputType { cand_numeric, cand_categorical, don_numeric, don_categorical };
        public InputType Type { get; set; }
        public string Name { get; set; }
        public InputField(string name, InputType type)
        {
            Name = name;
            Type = type;
        }
    }

    public class ExpressionField : IField
    {
        public string Name { get; set; }
        public MRGenericExpression Expression { get; set; }
        public string ExpressionText { get; set; }
        public ExpressionField(string name, string expression)
        {
            Name = name;
            Expression = new MRGenericExpression(expression);
            ExpressionText = expression;
        }
    }

    public class LookupField : IField
    {
        public string Name { get; set; }
        public string Column { get; set; }
        public Table Table { get; set; }
        public LookupField(string name, string column, Table table)
        {
            Name = name;
            Column = column;
            Table = table;
        }
    }

    public class HLACheckField : IField
    {
        public string Name { get; set; }
        public Dictionary<(string don_id, string cand_id), int> NumMismatches { get; set; }
        
        public HLACheckField(string name
                             , DataTable datatable1
                             , DataTable datatable2
                             , DataTable datatable3)
        {
            Name = name;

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
                if (table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList().Contains("cand_id"))
                {
                    cand_table = table;
                    datatables.Remove(table);
                    break;
                }
            }

            // find and assign the donor table
            foreach (DataTable table in datatables)
            {
                if (table.Columns.Cast<DataColumn>().Select(x => x.ColumnName.Trim()).ToList().Contains("don_id"))
                {
                    don_table = table;
                    datatables.Remove(table);
                    break;
                }
            }

            if (cand_table == null || don_table == null)
                throw new Exception("candidate id must be specified in the HLA tables as 'cand_id' and donor id must be specified in the HLA tables as 'don_id'");

            // the equivalency table is whatever table is left over
            equiv_table = datatables[0];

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

            Dictionary<string, List<DataRow>> query = don_table.AsEnumerable().GroupBy(x => x[1].ToString()).ToDictionary(x => x.Key, x => x.ToList());

            List<DataRow> rows1 = new List<DataRow>();
            List<DataRow> rows2 = new List<DataRow>();

            foreach (KeyValuePair<string, List<DataRow>> element in query)
            {
                rows1.Add(element.Value[0]);
                if (element.Value.Count > 1 && !Equals(element.Value[0], element.Value[1])) rows2.Add(element.Value[1]);
            }

            int counts = rows1.Count + rows2.Count;

            Dictionary<(string don_id, string cand_id), int> num_mismatches = new Dictionary<(string don_id, string cand_id), int>();
            HashSet<string> don_ids = new HashSet<string>(don_table.AsEnumerable().Select(x => x.Field<string>("don_id")));
            HashSet<string> cand_ids = new HashSet<string>(cand_table.AsEnumerable().Select(x => x.Field<string>("cand_id")));

            foreach (string don_id in don_ids)
            {
                foreach (string cand_id in cand_ids)
                {
                    num_mismatches.Add((don_id, cand_id), counts);
                }
            }

            HashSet<(string, string, string, string)> results1 = new HashSet<(string, string, string, string)>();
            HashSet<(string, string, string, string)> results2 = new HashSet<(string, string, string, string)>();

            // do the join
            DataTable don_table1 = rows1.CopyToDataTable();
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
                                                                     select (c_table["cand_id"].ToString().Trim()
                                                                     , d_table["don_id"].ToString().Trim()
                                                                     , e_table["cand_locus"].ToString().Trim()
                                                                     , e_table["don_locus"].ToString().Trim()));

            if (rows2.Count > 0)
            {
                DataTable don_table2 = rows2.CopyToDataTable();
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
                                                                         select (c_table["cand_id"].ToString().Trim()
                                                                         , d_table["don_id"].ToString().Trim()
                                                                         , e_table["cand_locus"].ToString().Trim()
                                                                         , e_table["don_locus"].ToString().Trim()));
            }

            List<(string, string, string, string)> results = new List<(string, string, string, string)>();
            results.AddRange(results1);
            results.AddRange(results2);

            Dictionary<(string don_id, string cand_id), int> num_matches = new Dictionary<(string don_id, string cand_id), int>();

            Dictionary<string, List<string>> grouped_results = results.GroupBy(x => x.Item1, x => x.Item2).ToDictionary(x => x.Key, x => x.ToList());

            foreach (KeyValuePair<string, List<string>> entry in grouped_results)
            {
                foreach (string don_id in entry.Value)
                {
                    if (!num_matches.ContainsKey((don_id, entry.Key)))
                        num_matches.Add((don_id, entry.Key), 1);
                    else num_matches[(don_id, entry.Key)] += 1;
                }
            }

            foreach (KeyValuePair<(string don_id, string cand_id), int> entry in num_matches)
                num_mismatches[entry.Key] -= num_matches[entry.Key];

            NumMismatches = num_mismatches;
        }

        public static bool Equals(DataRow row1, DataRow row2)
        {
            List<string> column_names1 = row1.Table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            List<string> column_names2 = row2.Table.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            if (column_names1.Count != column_names2.Count)
                return false;

            foreach (string name in column_names1)
                if (!column_names2.Contains(name)) return false;

            foreach (string name in column_names1)
                if (!row1[name].Equals(row2[name])) return false;

            return true;
        }
    }    
}
