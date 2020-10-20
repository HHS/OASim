using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Running;
using MatchRunEngine;
using System.Linq;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.DataClasses;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.Table;
using SimulationEngine;
using static SimulationEngine.EventHelper;
using static SimulationEngine.CandidateInfoHelper;
using BenchmarkDotNet.Configs;

namespace MatchRunBenchmarks
{
    [MemoryDiagnoser]
    public class MatchRunBenchmarks
    {
        static readonly string policy_implementation_path = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Policy_Implementation");

        [Benchmark]
        [Arguments("Heart", "1115116", "")]
        [Arguments("Intestine", "1111590", "")]
        [Arguments("Liver", "1111923", "_Reduced")]
        [Arguments("Lung", "1152752", "")]
        [Arguments("HL", "1111617", "")]
        public List<DataClasses.Candidate> MRFunctionBenchmark(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<DataClasses.Candidate> SortedCands;

            var Policy = PolicyClass.DeseralizePolicy(policy_file);

            var DerivedFields = DescriptorClass.DeseralizeDerivedInput(derived_file);
            var ScreenedFields = DescriptorClass.DeseralizeScreenedInput(screened_file);
            var Tables = DescriptorClass.DeseralizeTableInput(tables_file);
            var RequiredFields = GetRequiredFields(Policy, DerivedFields, CreateScreenedFields(ScreenedFields), Tables, OutputType.reqfields);
            var CandData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("candidate", cand_data));
            var DonData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("donor", don_data));
            var CandHeaders = Table.ReturnTableColumns(CandData);
            var DonHeaders = Table.ReturnTableColumns(DonData);
            var FieldList = CreateFields(RequiredFields, CandHeaders, DonHeaders, DerivedFields, Tables);
            var ScreenList = CreateScreenedFields(ScreenedFields);
            var Cands = ParseCandidateTable(CandData, RequiredFields);
            var Dons = ParseDonorTable(DonData, RequiredFields);
            (SortedCands, _) = new MRFunction().RunMRFunction(Policy, Cands, Dons[0], FieldList, ScreenList);
            RequiredFields.Clear();

            return SortedCands;
        }
    }

    public class MRFunctionProfiling
    {
        static readonly string policy_implementation_path = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Policy_Implementation");
        static readonly string policy_file = Path.Combine(policy_implementation_path, "Liver Policy", "LiverAllocationPolicy_Reduced.yml");
        static readonly string derived_file = Path.Combine(policy_implementation_path, "Liver Policy", "LiverDerivedFields.yml");
        static readonly string screened_file = Path.Combine(policy_implementation_path, "Liver Policy", "LiverScreenedFields.yml");
        static readonly string tables_file = Path.Combine(policy_implementation_path, "Liver Policy", "LiverTables.yml");
        static readonly string cand_data = Path.Combine(policy_implementation_path, "Liver Policy", "LiverCandData.csv");
        static readonly string don_data = Path.Combine(policy_implementation_path, "Liver Policy", "LiverDonData.csv");

        PolicyClass Policy;
        List<IDerivedFieldDescriptor> DerivedFields;
        List<ExpressionFieldDescriptor> ScreenedFields;
        List<ITableDescriptor> Tables;
        Dictionary<string,RequiredField> RequiredFields;
        Table CandData;
        Table DonData;
        List<string> CandHeaders;
        List<string> DonHeaders;
        Dictionary<string, IField> FieldList;
        List<ExpressionField> ScreenList;
        List<Candidate> Cands;
        List<Donor> Dons;

        [GlobalSetup]
        public void GlobalSetup()
        {
            Policy = PolicyClass.DeseralizePolicy(policy_file);
            DerivedFields = DescriptorClass.DeseralizeDerivedInput(derived_file);
            ScreenedFields = DescriptorClass.DeseralizeScreenedInput(screened_file);
            Tables = DescriptorClass.DeseralizeTableInput(tables_file);
            RequiredFields = GetRequiredFields(Policy, DerivedFields, CreateScreenedFields(ScreenedFields), Tables, OutputType.reqfields);
            CandData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("candidate", cand_data));
            DonData = Table.BuildTableFromDescriptor(DescriptorClass.ReturnTableDescriptor("donor", don_data));
            CandHeaders = Table.ReturnTableColumns(CandData);
            DonHeaders = Table.ReturnTableColumns(DonData);
            FieldList = CreateFields(RequiredFields, CandHeaders, DonHeaders, DerivedFields, Tables);
            ScreenList = CreateScreenedFields(ScreenedFields);
            Cands = ParseCandidateTable(CandData, RequiredFields);
            Dons = ParseDonorTable(DonData, RequiredFields);
        }

        [Benchmark]
        public List<DataClasses.Candidate> MRFunctionProfile()
        {
            List<DataClasses.Candidate> SortedCands;

            (SortedCands, _) = new MRFunction().RunMRFunction(Policy, Cands, Dons[0], FieldList, ScreenList);

            return SortedCands;
        }

    }

    public class SimulationBenchmarks {
        AllocationSystem allocation_system;
        List<IEvent> all_events;
        Dictionary<string, CandidateInfo> cand_info;
        Dictionary<string, IField> fields;
        Random random;

        static readonly string repo_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..");
        //static readonly string repo_root = Path.Combine("H:", "repositories", "SAMs", "Gamgee");
        static readonly string mvp_path = Path.Combine(repo_root, "Scratch_And_Prototypes", "Minimum_Viable_Prototype");
        static readonly string liver_path = Path.Combine("\\\\srtr-fs-p01.srtr.org", "SAM",
            "Gamgee", "OASIM_MVP_Testing_Data", "Liver_Test");

        [GlobalSetup]
        public void GlobalSetup()
        {
            // deserialize config files
            var Policy = DeseralizePolicy(Path.Combine(liver_path,"LiverAllocationPolicy_Reduced.yml"));
            var screenedfile_list = DeseralizeScreenedInput(Path.Combine(liver_path,"LiverScreenedFields.yml"));
            var placement_model = new OfferOnlyModel(Path.Combine(mvp_path, "OfferOnlyPlacementModel.yml"));
            var derivedfile_list = DeseralizeDerivedInput(Path.Combine(liver_path, "LiverDerivedFields.yml"));
            var tablesfile_list = DeseralizeTableInput(Path.Combine(liver_path, "LiverTables.yml"));



            // set up allocation system
            allocation_system = new AllocationSystem(new PolicySystem(Path.Combine(liver_path,"LiverAllocationPolicy_Reduced.yml"),
                                                                      Path.Combine(liver_path, "LiverScreenedFields.yml")),
                                                     Path.Combine(mvp_path, "OfferOnlyPlacementModel.yml"),
                                                     IPlacementModel.model_type.offer_only);
            allocation_system.SetRequiredFields(derivedfile_list, tablesfile_list, OutputType.standard);

            // read input data
            var cand_tables = BuildTablesFromDirectory(Path.Combine(liver_path, "candidate_data_time_var_and_static"));
            var don_tables = BuildTablesFromDirectory(Path.Combine(liver_path, "donor_data"));
            all_events = ParseEvents(cand_tables.Concat(don_tables).ToList(), allocation_system.requiredFields);
            var cand_headers = ReturnTableColumns(cand_tables);
            var don_headers = ReturnTableColumns(don_tables);
            cand_tables.Clear();
            don_tables.Clear();
            fields = CreateFields(allocation_system.policySystem.requiredfields, cand_headers, don_headers, derivedfile_list, tablesfile_list);
        }

        [IterationSetup]
        public void IterationSetup()
        {
            var cand_tables = BuildTablesFromDirectory(Path.Combine(liver_path, "candidate_data_time_var_and_static"));
            cand_info = CreateCandidateInfo(cand_tables, all_events, allocation_system.requiredFields);
            cand_tables.Clear();
            random = new Random(9389029);
        }

        [Benchmark]
        public List<String> SimulationCoreLoop()
        {
            var removed_cands = new List<Candidate>();
            var allocation_results = new List<string> {"iteration, don_id, cand_id"};
            foreach (var update in all_events)
            {
                if (update is Don_Event)
                {
                    var donor = (update as Don_Event).GetDonor();
                    //Console.WriteLine("Donor event for id {0} at {1}", update.Id, update.Event_datetime);
                    var (cand_id, null_cand_ids) = allocation_system.Allocate(ReturnEligibleCandidates(cand_info, update.Event_datetime), donor, fields, random);
                    // add to output
                    allocation_results.Add(1 + "," + donor.id + "," + cand_id);
                    // if organ was placed, remove recipient from list
                    if (cand_id != null)
                    {
                        var placed_cand = cand_info[cand_id];
                        removed_cands.Add(placed_cand.Candidate);
                        cand_info.Remove(cand_id);
                    }
                }
                else if (update is Cand_Event && !removed_cands.Exists(x => x.id == update.Id))
                {
                    (update as Cand_Event).UpdateCand(cand_info[update.Id]);
                }
            }
            return allocation_results;
        }


    }
    class Program
    {
        static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        /*
        static void Main(string[] args)
        {
            var summary = BenchmarkRunner.Run<SimulationBenchmarks>();
        }
        */
    }
}
