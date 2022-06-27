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

        private DataTable InitializeTable(string[] col_names, List<string[]> data)
        {
            DataTable datatable = new DataTable();
            foreach (string col_name in col_names)
            {
                datatable.Columns.Add(col_name, typeof(string));
            }
            foreach (string[] dat in data)
            {
                DataRow row = datatable.NewRow();
                for (int i = 0; i < dat.Length; i++)
                {
                    row[col_names[i]] = dat[i];
                }
                datatable.Rows.Add(row);
            }
            return datatable;
        }

        public HLACheckFieldTests(ITestOutputHelper output)
        {
            this.output = output;
        }


        /// <summary>
        ///  Example 1 from https://gitlab.cdrg.org/cdrg/SRTR/simulation-analysis/OASim/-/wikis/policy%20update%2020191002%20HLA%20matching%20clarifications
        /// </summary>
        [Fact]
        public void MismatchEx1Test()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "2" }
                , new string[] {"1a", "DR", "23" }
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            // test will only pass if DR 2 is listed as equivalent to itself in the equivalency table
            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "2", "DR", "2" }
                , new string[] {"DR", "2", "DR", "203"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "2"}
                , new string[] {"10b", "DR", "203"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 0);
        }

        /// <summary>
        ///  Example 2 from https://gitlab.cdrg.org/cdrg/SRTR/simulation-analysis/OASim/-/wikis/policy%20update%2020191002%20HLA%20matching%20clarifications
        /// </summary>
        [Fact]
        public void MismatchEx2Test()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "2" }
                , new string[] {"1a", "DR", "203" }
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "2", "DR", "2"}
                , new string[] {"DR", "2", "DR", "203"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "2"}
                , new string[] {"10b", "DR", "23"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1);
        }

        /// <summary>
        ///  Example 3 from https://gitlab.cdrg.org/cdrg/SRTR/simulation-analysis/OASim/-/wikis/policy%20update%2020191002%20HLA%20matching%20clarifications
        /// </summary>
        [Fact]
        public void MismatchEx3Test()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11" }
                , new string[] {"1a", "DR", "17" }
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR","11","DR","11" }
                , new string[] {"DR","17","DR","17"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "12"}
                , new string[] {"10b", "DR", "12"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1);
        }

        [Fact]
        public void ZeroDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11" }
                , new string[] {"1a", "DR", "17" }
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "11", "DR", "11"}
                , new string[] {"DR", "11", "DR", "12"}
                , new string[] {"DR", "17", "DR", "17"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "12"}
                , new string[] {"10b", "DR", "12"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 0);
        }

        [Fact]
        public void OneDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11"}
                , new string[] {"1a", "DR", "17"}
            };

            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "11", "DR", "11"}
                , new string[] {"DR", "11", "DR", "12"}
                , new string[] {"DR", "17", "DR", "17"}
            };

            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "8"}
                , new string[] {"10b", "DR", "17"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1);
        }

        [Fact]
        public void TwoDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11"}
                , new string[] {"1a", "DR", "17"}
            };

            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "11", "DR", "11"}
                , new string[] {"DR", "11", "DR", "12"}
                , new string[] {"DR", "17", "DR", "17"}
            };

            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "14"}
                , new string[] {"10b", "DR", "18"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 2);
        }

        [Fact]
        public void DifferentOrderDatatablesMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11"}
                , new string[] {"1a", "DR", "17"}
            };

            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "11", "DR", "11"}
                , new string[] {"DR", "11", "DR", "12"}
                , new string[] {"DR", "17", "DR", "17"}
            };

            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "14"}
                , new string[] {"10b", "DR", "18"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field1 = new HLACheckField("num_mismatches1", HLAType.mismatch, datatable1, datatable2, datatable3);
            HLACheckField field2 = new HLACheckField("num_mismatches2", HLAType.mismatch, datatable2, datatable3, datatable1);
            HLACheckField field3 = new HLACheckField("num_mismatches3", HLAType.mismatch, datatable3, datatable2, datatable1);

            Assert.True(field1.GetEquivalencies("10b", "1a") == field2.GetEquivalencies("10b", "1a") && field2.GetEquivalencies("10b", "1a") == field3.GetEquivalencies("10b", "1a"));
        }

        [Fact]
        public void TwoABDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "3"}
                , new string[] {"10b", "B", "12"}
                , new string[] {"10b", "B", "13"}
                , new string[] {"10b", "DR", "4"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 2);
        }

        [Fact]
        public void ZeroABDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "3"}
                , new string[] {"10b", "B", "4"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "4"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 0);
        }

        [Fact]
        public void SixABDRMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "4"}
                , new string[] {"10b", "A", "66"}
                , new string[] {"10b", "B", "7"}
                , new string[] {"10b", "B", "81"}
                , new string[] {"10b", "DR", "1"}
                , new string[] {"10b", "DR", "11"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 6);
        }

        [Fact]
        public void NonUniqueDonHLAMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" },equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "1"}
                , new string[] {"10b", "B", "12"}
                , new string[] {"10b", "B", "12"}
                , new string[] {"10b", "DR", "103"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1 && field.GetEquivalencies("10b", "1b") == 3);
        }

        [Fact]
        public void MissingDonDataMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "5"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1 && field.GetEquivalencies("10b", "1b") == 4);
        }

        [Fact]
        public void MultipleCandsMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "103"}
                , new string[] {"1a", "DR", "6"}
                , new string[] {"2a", "A", "2"}
                , new string[] {"2a", "B", "4"}
                , new string[] {"2a", "B", "5"}
                , new string[] {"2a", "DR", "5"}
                , new string[] {"3a", "A", "1"}
                , new string[] {"3a", "A", "1"}
                , new string[] {"3a", "DR", "5"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "1"}
                , new string[] {"10b", "B", "4"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "6"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            int NumUniqueDonHLA = field.GetEquivalencies("10b", "1b"); // 1b doesn't appear in the candidate table
            int MismatchWith1a = field.GetEquivalencies("10b", "1a");
            int MismatchWith2a = field.GetEquivalencies("10b", "2a");
            int MismatchWith3a = field.GetEquivalencies("10b", "3a");

            Assert.True(NumUniqueDonHLA == 5 && MismatchWith1a == 0 && MismatchWith2a == 2 && MismatchWith3a == 3);
        }

        [Fact]
        public void MultipleDonorsMismatchTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "2"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "5"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "5"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "5"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "103"}
                , new string[] {"11b", "A", "2"}
                , new string[] {"11b", "B", "3"}
                , new string[] {"11b", "B", "3"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            int Default10b = field.GetEquivalencies("10b", "1b"); // 1b doesn't appear in the candidate table
            int Default11b = field.GetEquivalencies("11b", "1b");
            int Mismatch10b = field.GetEquivalencies("10b", "1a");
            int Mismatch11b = field.GetEquivalencies("11b", "1a");

            Assert.True(Default10b == 4 && Default11b == 2 && Mismatch10b == 3 && Mismatch11b == 0);
        }

        [Fact]
        public void SixScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "3"}
                , new string[] {"10b", "B", "4"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "4"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 6);
        }

        [Fact]
        public void ZeroScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "4"}
                , new string[] {"10b", "A", "66"}
                , new string[] {"10b", "B", "7"}
                , new string[] {"10b", "B", "81"}
                , new string[] {"10b", "DR", "1"}
                , new string[] {"10b", "DR", "11"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 0); // donor 10b and candidate 1a don't have any equivalent types in common
        }

        [Fact]
        public void DifferentOrderDatatablesScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR", "11"}
                , new string[] {"1a", "DR", "17"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "11", "DR", "11"}
                , new string[] {"DR", "11", "DR", "12"}
                , new string[] {"DR", "17", "DR", "17"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "12"}
                , new string[] {"10b", "DR", "18"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field1 = new HLACheckField("num_screened1", HLAType.screening, datatable1, datatable2, datatable3);
            HLACheckField field2 = new HLACheckField("num_screened2", HLAType.screening, datatable2, datatable3, datatable1);
            HLACheckField field3 = new HLACheckField("num_screened3", HLAType.screening, datatable3, datatable2, datatable1);

            Assert.True(field1.GetEquivalencies("10b", "1a") == field2.GetEquivalencies("10b", "1a") && field2.GetEquivalencies("10b", "1a") == field3.GetEquivalencies("10b", "1a"));
        }

        [Fact]
        public void NonUniqueDonHLAScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "1"}
                , new string[] {"10b", "B", "12"}
                , new string[] {"10b", "B", "12"}
                , new string[] {"10b", "DR", "103"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 2 && field.GetEquivalencies("10b", "1b") == 0); // 1b does not appear in the candidate table
        }

        [Fact]
        public void MissingDonDataScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "5"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 3 && field.GetEquivalencies("10b", "1b") == 0);
        }

        [Fact]
        public void MultipleDonorsScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "2"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "3"}
                , new string[] {"1a", "B", "5"}
                , new string[] {"1a", "DR", "5"}
                , new string[] {"1a", "DR", "6"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "5"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus" , "don_hla"}, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "5"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "103"}
                , new string[] {"11b", "A", "2"}
                , new string[] {"11b", "B", "3"}
                , new string[] {"11b", "B", "3"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            int Default10b = field.GetEquivalencies("10b", "1b"); // 1b doesn't appear in the candidate table
            int Default11b = field.GetEquivalencies("11b", "1b");
            int Screened10b = field.GetEquivalencies("10b", "1a");
            int Screened11b = field.GetEquivalencies("11b", "1a");

            Assert.True(Default10b == 0 && Default11b == 0 && Screened10b == 1 && Screened11b == 2);
        }

        [Fact]
        public void MultipleCandsScreenedTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "A", "1"}
                , new string[] {"1a", "A", "2"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "B", "4"}
                , new string[] {"1a", "DR", "103"}
                , new string[] {"1a", "DR", "6"}
                , new string[] {"2a", "A", "2"}
                , new string[] {"2a", "B", "4"}
                , new string[] {"2a", "B", "5"}
                , new string[] {"2a", "DR", "5"}
                , new string[] {"3a", "A", "1"}
                , new string[] {"3a", "A", "1"}
                , new string[] {"3a", "DR", "5"}
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"A", "1", "A", "1"}
                , new string[] {"A", "2", "A", "2"}
                , new string[] {"A", "2", "A", "3"}
                , new string[] {"B", "3", "B", "3"}
                , new string[] {"B", "4", "B", "4"}
                , new string[] {"B", "4", "B", "11"}
                , new string[] {"B", "5", "B", "6"}
                , new string[] {"DR", "5", "DR", "4"}
                , new string[] {"DR", "5", "DR", "5"}
                , new string[] {"DR", "5", "DR", "103"}
                , new string[] {"DR", "6", "DR", "6"}
                , new string[] {"DR", "103", "DR", "103"}
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "A", "1"}
                , new string[] {"10b", "A", "1"}
                , new string[] {"10b", "B", "4"}
                , new string[] {"10b", "B", "11"}
                , new string[] {"10b", "DR", "6"}
                , new string[] {"10b", "DR", "103"}
            };
            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_screened", HLAType.screening, datatable1, datatable2, datatable3);

            int Default = field.GetEquivalencies("10b", "1b"); // 1b doesn't appear in the candidate table
            int Screened1a = field.GetEquivalencies("10b", "1a");
            int Screened2a = field.GetEquivalencies("10b", "2a");
            int Screened3a = field.GetEquivalencies("10b", "3a");

            Assert.True(Default == 0 && Screened1a == 5 && Screened2a == 3 && Screened3a == 2);
        }

        [Fact]
        public void UntrimmedDataTest()
        {
            List<string[]> cand_data = new List<string[]>
            {
                new string[] {"1a", "DR ", "2" }
            };
            DataTable datatable1 = InitializeTable(new[] { "cand_id", "cand_locus", "antigen" }, cand_data);

            List<string[]> equiv_data = new List<string[]>
            {
                new string[] {"DR", "2", "DR", "2" }
            };
            DataTable datatable2 = InitializeTable(new[] { "cand_locus", "antigen", "don_locus", "don_hla" }, equiv_data);

            List<string[]> don_data = new List<string[]>
            {
                new string[] {"10b", "DR", "2"}
                , new string[] {"10b", "DR", "203"}
            };

            DataTable datatable3 = InitializeTable(new[] { "don_id", "don_locus", "don_hla" }, don_data);

            HLACheckField field = new HLACheckField("num_mismatches", HLAType.mismatch, datatable1, datatable2, datatable3);

            Assert.True(field.GetEquivalencies("10b", "1a") == 1);
        }
    }
}
