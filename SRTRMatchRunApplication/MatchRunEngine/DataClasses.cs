using GenericParsing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.IO;

namespace MatchRunEngine
{
    public interface Field
    {
        string Name { get; }
    }

    public class InputField : Field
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

    public class ExpressionField : Field
    {
        public string Name { get; set; }
        public MRGenericExpression Expression { get; set; }
        public ExpressionField(string name, MRGenericExpression expression)
        {
            Name = name;
            Expression = expression;
        }
    }

    public class LookupField : Field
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

    public class HLACheckField : Field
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

    public class Table
    {
        public string Name { get; set; }
        public DataTable Values { get; set; }

        public Table(string name, string path, string column = null)
        {
            Name = name;
            Values = CreateTable(path, column);
        }

        public static DataTable CreateTable(string table_location, string lookup)
        {
            List<string> tempFileColumns = new List<string>();

            DataTable table = new DataTable();
            DataColumn column;
            DataRow row;

            using (GenericParser parser = new GenericParser())
            {
                if (!File.Exists(table_location))
                {
                    throw new Exception("file does not exist: " + table_location);
                }

                parser.SetDataSource(table_location);
                parser.ColumnDelimiter = ',';
                parser.FirstRowHasHeader = true;

                // create rows
                bool FirstRow = true;
                while (parser.Read())
                {
                    if (FirstRow)
                    {
                        for (int i = 0; i < parser.ColumnCount; i++)
                        {
                            tempFileColumns.Add(parser.GetColumnName(i));
                            column = new DataColumn();
                            column.DataType = typeof(string);
                            column.ColumnName = parser.GetColumnName(i);
                            column.ReadOnly = true;
                            table.Columns.Add(column);
                        }

                        FirstRow = false;
                    }

                    row = table.NewRow();
                    foreach (string name in tempFileColumns)
                    {
                        row[name] = parser[name];
                    }
                    table.Rows.Add(row);
                }

                // use primary keys to find the data in the table later
                var keys = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != lookup).ToArray<DataColumn>();
                table.PrimaryKey = keys;
            }
            return table;
        }
    }

    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
                              , Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organType = organType;
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }
          
        }

        public class CandidateClass
        {
            public string id { get; set; }
            public List<string> organsNeeded = new List<string>();
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
           
            public CandidateClass(string id
                                  ,string[] organsNeeded
                                  ,Dictionary<string, double?> NumericValues
                                  ,Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }

        }

    }
}
