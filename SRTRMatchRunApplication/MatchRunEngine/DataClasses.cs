using GenericParsing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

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
        public List<(string cand_id, string don_id)> ResultOfJoin { get; set; }

        public HLACheckField(string name
                             , DataTable datatable1
                             , DataTable datatable3
                             , DataTable datatable2)
        {
            Name = name;
            IEnumerable<(string, string)> results = from table1 in datatable1.AsEnumerable()
                                               join table2 in datatable2.AsEnumerable()
                                               on new { A = (string)table1["cand_locus"], B = (string)table1["antigen"] }
                                               equals new { A = (string)table2["cand_locus"], B = (string)table2["antigen"] }
                                               join table3 in datatable3.AsEnumerable()
                                               on new { A = (string)table2["don_locus"], B = (string)table2["don_hla"] }
                                               equals new { A = (string)table3["don_locus"], B = (string)table3["don_hla"] }
                                               select ((string)table1["cand_id"], (string)table3["don_id"]);

            if (results == null || results.ToList().Count == 0)
            {
                ResultOfJoin = new List<(string, string)>();
            }
            else
            {
                ResultOfJoin = results.ToList();
            }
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
