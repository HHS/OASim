using FluentAssertions;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.Table;
using static MatchRunEngine.PolicyClass;

namespace MatchRunTests
{
    public class MRFunctionTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public MRFunctionTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        //string policy_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\LungAllocationPolicy.yml";
        //string derived_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.yml";
        //string screened_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.yml";
        //string cand_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv";
        //string don_data = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv";
        //string tables_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\tables.yml";

        //[Fact]
        //public void MRCandidateTest()
        //{
        //    using (StringWriter sw = new StringWriter())
        //    {
        //        Console.SetOut(sw);
        //        var teststring = "1,1,a,b,c,\"d\",\"5.1\"";
        //        var candstring = new MRFunction.MRResult(0, "a", "b", "c", "d", new List<double>() { 5.1 }).ConvertToString(0);
        //        candstring.Should().BeEquivalentTo(teststring);
        //    }

        //}


        // Note: test currently failing due to interval stackoverflow errors. Uncomment when fixed
        //[Fact]
        //public void MatchRunTest()
        //{
        //    using (StringWriter sw = new StringWriter())
        //    {
        //        Console.SetOut(sw);
        //        var Policy = DeseralizePolicy(policy_file);
        //        var derived_list = DeseralizeDerivedInput(derived_file);
        //        var screened_list = DeseralizeScreenedInput(screened_file);
        //        var tables_list = DeseralizeTableInput(tables_file);
        //        var RequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list, tables_list);
        //        var cand_table = BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data));
        //        var don_table = BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data));
        //        var cand_headers = ReturnTableColumns(cand_table);
        //        var don_headers = ReturnTableColumns(don_table);
        //        var FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list, tables_list);
        //        var ScreeenList = CreateScreenedFields(screened_list);
        //        var candidates = ParseCandidateTable(cand_table, RequiredFieldsList);
        //        var donors = ParseDonorTable(don_table, RequiredFieldsList);
        //        var sorted_candidates = RunMRFunction(Policy, candidates, donors[0], FieldList, ScreeenList);

        //        sorted_candidates.parsed_candidates.FindAll(x => x.tier == 0).Count.Should().Be(112);
        //        sorted_candidates.parsed_candidates.FindAll(x => x.tier == 1).Count.Should().Be(86);
        //        sorted_candidates.parsed_candidates.FindAll(x => x.tier == -2).Count.Should().Be(785);
        //        sorted_candidates.parsed_candidates[0].cand_id.Should().Be("1179289");
        //        sorted_candidates.parsed_candidates[50].rulename.Should().Be("Older Donors");
        //        sorted_candidates.parsed_candidates[312].sortfieldstring.Should().Be("[cand_LAS],[cand_active_waiting_time],[cand_LAS_update_time],[cand_LAS_exception_time]");
        //        sorted_candidates.null_cand_ids.Should().BeEmpty();
        //    }

        //}
    }
}
