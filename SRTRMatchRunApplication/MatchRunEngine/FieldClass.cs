using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using static MatchRunEngine.AggrFieldDescriptor;

namespace MatchRunEngine
{
    public interface IField
    {
        string Name { get; }
    }

    public class RequiredField: IField
    {
        public enum FieldType { numeric, categorical };
        public FieldType Type { get; set; }
        public bool checkLevels { get; set; }
        public string Name { get; set; }
        public HashSet<string> Levels { get; set; }
        public RequiredField(string name, FieldType type, HashSet<string> levels)
        {
            Name = name;
            Type = type;
            Levels = levels;
        }

        public void AddLevels(HashSet<string> levels)
        {
            if (levels != null)
            {
                Levels.UnionWith(levels.Select(x => x.Trim('\'')));
            }
        }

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

    public class AggrField: IField
    {
        public string Name { get; set; }
        public AgrrType Type { get; set; }
        public MRNumericExpression Expression { get; set; }
        public string ExpressionText { get; set; }
        public AggrField(string name, AgrrType type, string expression)
        {
            Name = name;
            Type = type;
            Expression = new MRNumericExpression(expression);
            ExpressionText = expression;
        }
    }

    public class HLACheckField : IField
    {
        public string Name { get; set; }
        public List<(string cand_id, string don_id, string, string, string, string)> ResultOfJoin { get; set; }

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

            // do the join
            IEnumerable<(string, string, string, string, string, string)> results = from c_table in cand_table.AsEnumerable()
                                               join e_table in equiv_table.AsEnumerable()
                                               on new {
                                                   A = c_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                   B = c_table[common_between_cand_and_equiv[1]].ToString().Trim() }
                                               equals new {
                                                   A = e_table[common_between_cand_and_equiv[0]].ToString().Trim(),
                                                   B = e_table[common_between_cand_and_equiv[1]].ToString().Trim() }
                                               join d_table in don_table.AsEnumerable()
                                               on new {
                                                   A = e_table[common_between_equiv_and_don[0]].ToString().Trim(),
                                                   B = e_table[common_between_equiv_and_don[1]].ToString().Trim() }
                                               equals new {
                                                   A = d_table[common_between_equiv_and_don[0]].ToString().Trim(),
                                                   B = d_table[common_between_equiv_and_don[1]].ToString().Trim() }
                                               select (c_table["cand_id"].ToString().Trim()
                                               , d_table["don_id"].ToString().Trim()
                                               , c_table[common_between_cand_and_equiv[0]].ToString().Trim()
                                               , c_table[common_between_cand_and_equiv[1]].ToString().Trim()
                                               , e_table[common_between_equiv_and_don[0]].ToString().Trim()
                                               , e_table[common_between_equiv_and_don[1]].ToString().Trim());

            // assign the results to the field object
            if (results == null || results.ToList().Count == 0)
                ResultOfJoin = new List<(string, string, string, string, string, string)>();
            else
                ResultOfJoin = results.ToList();
        }
    }    
}
