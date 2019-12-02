using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using System.Data;
using System.Linq;
using MatchRunEngine;
using static MatchRunEngine.HLACheckFieldDescriptor;

namespace MatchRunTests
{
    public class HLACheckFieldTests
    {
        private readonly ITestOutputHelper output;

        public HLACheckFieldTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void ZeroDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "DR", "11")
                , ("1a", "DR", "17")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("DR", "11", "DR", "11")
                , ("DR", "11", "DR", "12")
                , ("DR", "17", "DR", "17")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "DR", "12")
                , ("10b", "DR", "12")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 0);
        }

        [Fact]
        public void OneDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "DR", "11")
                , ("1a", "DR", "17")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("DR", "11", "DR", "11")
                , ("DR", "11", "DR", "12")
                , ("DR", "17", "DR", "17")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "DR", "8")
                , ("10b", "DR", "17")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 1);
        }

        [Fact]
        public void TwoDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "DR", "11")
                , ("1a", "DR", "17")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("DR", "11", "DR", "11")
                , ("DR", "11", "DR", "12")
                , ("DR", "17", "DR", "17")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "DR", "14")
                , ("10b", "DR", "18")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 2);
        }

        [Fact]
        public void DifferentOrderDatatablesMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "DR", "11")
                , ("1a", "DR", "17")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("DR", "11", "DR", "11")
                , ("DR", "11", "DR", "12")
                , ("DR", "17", "DR", "17")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "DR", "14")
                , ("10b", "DR", "18")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field1 = new HLACheckField("num_mismatches1", HLAType.mismatch, datatable1, datatable2, datatable3);
            HLACheckField field2 = new HLACheckField("num_mismatches2", HLAType.mismatch, datatable2, datatable3, datatable1);
            HLACheckField field3 = new HLACheckField("num_mismatches3", HLAType.mismatch, datatable3, datatable2, datatable1);

            Assert.True(field1.NumEquivalencies[("10b", "1a")] == field2.NumEquivalencies[("10b", "1a")] && field2.NumEquivalencies[("10b", "1a")] == field3.NumEquivalencies[("10b", "1a")]);
        }

        [Fact]
        public void TwoABDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "3")
                , ("10b", "B", "12")
                , ("10b", "B", "13")
                , ("10b", "DR", "4")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 2);
        }

        [Fact]
        public void ZeroABDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "3")
                , ("10b", "B", "4")
                , ("10b", "B", "11")
                , ("10b", "DR", "4")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 0);
        }

        [Fact]
        public void SixABDRMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "4")
                , ("10b", "A", "66")
                , ("10b", "B", "7")
                , ("10b", "B", "81")
                , ("10b", "DR", "1")
                , ("10b", "DR", "11")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 6);
        }

        [Fact]
        public void NonUniqueDonHLAMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "1")
                , ("10b", "B", "12")
                , ("10b", "B", "12")
                , ("10b", "DR", "103")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 1 && field.NumEquivalencies[("10b", "default")] == 3);
        }

        [Fact]
        public void MissingDonDataMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "5")
                , ("10b", "B", "11")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 1 && field.NumEquivalencies[("10b", "default")] == 4);
        }

        [Fact]
        public void MultipleCandsMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "4")
                , ("1a", "B", "4")
                , ("1a", "DR", "103")
                , ("1a", "DR", "6")
                , ("2a", "A", "2")
                , ("2a", "B", "4")
                , ("2a", "B", "5")
                , ("2a", "DR", "5")
                , ("3a", "A", "1")
                , ("3a", "A", "1")
                , ("3a", "DR", "5")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "1")
                , ("10b", "B", "4")
                , ("10b", "B", "11")
                , ("10b", "DR", "6")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            int NumUniqueDonHLA = field.NumEquivalencies[("10b", "default")];
            int MismatchWith1a = field.NumEquivalencies[("10b", "1a")];
            int MismatchWith2a = field.NumEquivalencies[("10b", "2a")];
            int MismatchWith3a = field.NumEquivalencies[("10b", "3a")];

            Assert.True(NumUniqueDonHLA == 5 && MismatchWith1a == 0 && MismatchWith2a == 2 && MismatchWith3a == 3);
        }

        [Fact]
        public void MultipleDonorsMismatchTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "2")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "5")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "5")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "5")
                , ("10b", "B", "11")
                , ("10b", "DR", "103")
                , ("11b", "A", "2")
                , ("11b", "B", "3")
                , ("11b", "B", "3")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            int Default10b = field.NumEquivalencies[("10b", "default")];
            int Default11b = field.NumEquivalencies[("11b", "default")];
            int Mismatch10b = field.NumEquivalencies[("10b", "1a")];
            int Mismatch11b = field.NumEquivalencies[("11b", "1a")];

            Assert.True(Default10b == 4 && Default11b == 2 && Mismatch10b == 3 && Mismatch11b == 0);
        }

        [Fact]
        public void SixScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "3")
                , ("10b", "B", "4")
                , ("10b", "B", "11")
                , ("10b", "DR", "4")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 6);
        }

        [Fact]
        public void ZeroScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "4")
                , ("10b", "A", "66")
                , ("10b", "B", "7")
                , ("10b", "B", "81")
                , ("10b", "DR", "1")
                , ("10b", "DR", "11")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(!field.NumEquivalencies.ContainsKey(("10b", "1a")) && field.NumEquivalencies[("10b", "default")] == 0);
        }

        [Fact]
        public void DifferentOrderDatatablesScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "DR", "11")
                , ("1a", "DR", "17")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("DR", "11", "DR", "11")
                , ("DR", "11", "DR", "12")
                , ("DR", "17", "DR", "17")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "DR", "12")
                , ("10b", "DR", "18")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field1 = new HLACheckField("num_screened1", HLAType.screening, datatable1, datatable2, datatable3);
            HLACheckField field2 = new HLACheckField("num_screened2", HLAType.screening, datatable2, datatable3, datatable1);
            HLACheckField field3 = new HLACheckField("num_screened3", HLAType.screening, datatable3, datatable2, datatable1);

            Assert.True(field1.NumEquivalencies[("10b", "1a")] == field2.NumEquivalencies[("10b", "1a")] && field2.NumEquivalencies[("10b", "1a")] == field3.NumEquivalencies[("10b", "1a")]);
        }

        [Fact]
        public void NonUniqueDonHLAScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "1")
                , ("10b", "B", "12")
                , ("10b", "B", "12")
                , ("10b", "DR", "103")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 2 && field.NumEquivalencies[("10b", "default")] == 0);
        }

        [Fact]
        public void MissingDonDataScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "4")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "5")
                , ("10b", "B", "11")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.NumEquivalencies[("10b", "1a")] == 3 && field.NumEquivalencies[("10b", "default")] == 0);
        }

        [Fact]
        public void MultipleDonorsScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "2")
                , ("1a", "A", "2")
                , ("1a", "B", "3")
                , ("1a", "B", "5")
                , ("1a", "DR", "5")
                , ("1a", "DR", "6")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "5")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "5")
                , ("10b", "B", "11")
                , ("10b", "DR", "103")
                , ("11b", "A", "2")
                , ("11b", "B", "3")
                , ("11b", "B", "3")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            int Default10b = field.NumEquivalencies[("10b", "default")];
            int Default11b = field.NumEquivalencies[("11b", "default")];
            int Screened10b = field.NumEquivalencies[("10b", "1a")];
            int Screened11b = field.NumEquivalencies[("11b", "1a")];

            Assert.True(Default10b == 0 && Default11b == 0 && Screened10b == 1 && Screened11b == 2);
        }

        [Fact]
        public void MultipleCandsScreenedTest()
        {
            DataTable datatable1 = new DataTable();
            datatable1.Columns.Add("cand_id", typeof(string));
            datatable1.Columns.Add("cand_locus", typeof(string));
            datatable1.Columns.Add("antigen", typeof(string));

            List<(string cand_id, string cand_locus, string antigen)> cand_data = new List<(string cand_id, string cand_locus, string antigen)>
            {
                ("1a", "A", "1")
                , ("1a", "A", "2")
                , ("1a", "B", "4")
                , ("1a", "B", "4")
                , ("1a", "DR", "103")
                , ("1a", "DR", "6")
                , ("2a", "A", "2")
                , ("2a", "B", "4")
                , ("2a", "B", "5")
                , ("2a", "DR", "5")
                , ("3a", "A", "1")
                , ("3a", "A", "1")
                , ("3a", "DR", "5")
            };

            List<string> cand_column_names = datatable1.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_id, string cand_locus, string antigen) in cand_data)
            {
                DataRow row = datatable1.NewRow();
                row[cand_column_names[0]] = cand_id;
                row[cand_column_names[1]] = cand_locus;
                row[cand_column_names[2]] = antigen;
                datatable1.Rows.Add(row);
            }

            DataTable datatable2 = new DataTable();
            datatable2.Columns.Add("cand_locus", typeof(string));
            datatable2.Columns.Add("antigen", typeof(string));
            datatable2.Columns.Add("don_locus", typeof(string));
            datatable2.Columns.Add("don_hla", typeof(string));

            List<(string cand_locus, string antigen, string don_locus, string don_hla)> equiv_data = new List<(string cand_locus, string antigen, string don_locus, string don_hla)>
            {
                ("A", "1", "A", "1")
                , ("A", "2", "A", "2")
                , ("A", "2", "A", "3")
                , ("B", "3", "B", "3")
                , ("B", "4", "B", "4")
                , ("B", "4", "B", "11")
                , ("B", "5", "B", "6")
                , ("DR", "5", "DR", "4")
                , ("DR", "5", "DR", "5")
                , ("DR", "5", "DR", "103")
                , ("DR", "6", "DR", "6")
                , ("DR", "103", "DR", "103")
            };

            List<string> equiv_column_names = datatable2.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string cand_locus, string antigen, string don_locus, string don_hla) in equiv_data)
            {
                DataRow row = datatable2.NewRow();
                row[equiv_column_names[0]] = cand_locus;
                row[equiv_column_names[1]] = antigen;
                row[equiv_column_names[2]] = don_locus;
                row[equiv_column_names[3]] = don_hla;
                datatable2.Rows.Add(row);
            }

            DataTable datatable3 = new DataTable();
            datatable3.Columns.Add("don_id", typeof(string));
            datatable3.Columns.Add("don_locus", typeof(string));
            datatable3.Columns.Add("don_hla", typeof(string));

            List<(string don_id, string don_locus, string don_hla)> don_data = new List<(string don_id, string don_locus, string don_hla)>
            {
                ("10b", "A", "1")
                , ("10b", "A", "1")
                , ("10b", "B", "4")
                , ("10b", "B", "11")
                , ("10b", "DR", "6")
                , ("10b", "DR", "103")
            };

            List<string> don_column_names = datatable3.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();

            foreach ((string don_id, string don_locus, string don_hla) in don_data)
            {
                DataRow row = datatable3.NewRow();
                row[don_column_names[0]] = don_id;
                row[don_column_names[1]] = don_locus;
                row[don_column_names[2]] = don_hla;
                datatable3.Rows.Add(row);
            }

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            int Default = field.NumEquivalencies[("10b", "default")];
            int Screened1a = field.NumEquivalencies[("10b", "1a")];
            int Screened2a = field.NumEquivalencies[("10b", "2a")];
            int Screened3a = field.NumEquivalencies[("10b", "3a")];

            Assert.True(Default == 0 && Screened1a == 5 && Screened2a == 3 && Screened3a == 2);
        }
    }
}
