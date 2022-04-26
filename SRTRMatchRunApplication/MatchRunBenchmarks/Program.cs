using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Running;
using MatchRunEngine;
using System.Linq;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.RequiredFieldHelper;
using static MatchRunEngine.Policy;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.LookupTable;
using SimulationEngine;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.TableDescriptor;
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
        public List<Candidate> MRFunctionBenchmark(string organ, string mr_id, string policy_suffix = "")
        {
            string policy_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}AllocationPolicy{policy_suffix}.yml");
            string derived_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DerivedFields.yml");
            string screened_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}ScreenedFields.yml");
            string tables_file = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}Tables.yml");
            string cand_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}CandData.csv");
            string don_data = Path.Combine(policy_implementation_path, $"{organ} Policy", $"{organ}DonData.csv");

            List<Candidate> SortedCands;

            var PolicySystem = new PolicySystem(policy_file, screened_file);
            var Tables = DeseralizeTableInput(tables_file);
            var CandData = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
            var DonData = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
            var CandHeaders = DataSourceTable.GetHeaders(CandData);
            var DonHeaders = DataSourceTable.GetHeaders(DonData);
            var FieldDescriptors = CreateFieldDescriptors(derived_file, CandHeaders, DonHeaders);
            var RequiredFields = new RequiredFieldHelper().GetRequiredFields(PolicySystem, FieldDescriptors, Tables, OutputType.reqfields);
            var FieldList = CreateFields(RequiredFields, FieldDescriptors, Tables);
            var Cands = ParseCandidateTable(CandData, RequiredFields);
            var Dons = ParseDonorTable(DonData, RequiredFields);
            SortedCands = new MRFunction().RunMRFunction(PolicySystem, Cands, Dons[0], FieldList);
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

        PolicySystem PolicySystem;
        List<IFieldDescriptor> FieldDescriptors;
        List<ITableDescriptor> Tables;
        Dictionary<string,RequiredField> RequiredFields;
        DataSourceTable CandData;
        DataSourceTable DonData;
        List<string> CandHeaders;
        List<string> DonHeaders;
        Dictionary<string, IField> FieldList;
        List<Candidate> Cands;
        List<Donor> Dons;

        [GlobalSetup]
        public void GlobalSetup()
        {
            PolicySystem = new PolicySystem(policy_file, screened_file);
            CandData = new DataSourceTable("cand", BuildTableFromDescriptor(ReturnTableDescriptor("candidate", cand_data)));
            DonData = new DataSourceTable("don", BuildTableFromDescriptor(ReturnTableDescriptor("donor", don_data)));
            CandHeaders = DataSourceTable.GetHeaders(CandData);
            DonHeaders = DataSourceTable.GetHeaders(DonData);
            FieldDescriptors = FieldHelper.CreateFieldDescriptors(derived_file, CandHeaders, DonHeaders);
            Tables = DeseralizeTableInput(tables_file);
            RequiredFields = new RequiredFieldHelper().GetRequiredFields(PolicySystem, FieldDescriptors, Tables, OutputType.reqfields);
            FieldList = CreateFields(RequiredFields, FieldDescriptors, Tables);
            Cands = ParseCandidateTable(CandData, RequiredFields);
            Dons = ParseDonorTable(DonData, RequiredFields);
        }

        [Benchmark]
        public List<Candidate> MRFunctionProfile()
        {
            List<Candidate> SortedCands;

            SortedCands = new MRFunction().RunMRFunction(PolicySystem, Cands, Dons[0], FieldList);

            return SortedCands;
        }

    }

    public class SimulationBenchmarks {
        /*
        AllocationSystem allocation_system;
        List<IEvent> all_events;
        Dictionary<string, Candidate> cand_info;
        Dictionary<string, IField> fields;
        Random random;
        */
        SimulationSystem system;

        static readonly string repo_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..");
        //static readonly string repo_root = Path.Combine("H:", "repositories", "SAMs", "Gamgee");
        static readonly string mvp_path = Path.Combine(repo_root, "Scratch_And_Prototypes", "Minimum_Viable_Prototype");
        static readonly string liver_path = Path.Combine("\\\\srtr-fs-p01.srtr.org", "SAM",
            "Gamgee", "OASIM_MVP_Testing_Data", "Liver_Test");

        [GlobalSetup]
        public async void GlobalSetup()
        {
            // deserialize config files
            var Policy = DeseralizePolicy(Path.Combine(liver_path,"LiverAllocationPolicy_Reduced.yml"));
            var screenedfile_list = DeseralizeScreenedInput(Path.Combine(liver_path,"LiverScreenedFields.yml"));
            var placement_model = new OfferOnlyModel(Path.Combine(mvp_path, "OfferOnlyPlacementModel.yml"));
            var tablesfile_list = DeseralizeTableInput(Path.Combine(liver_path, "LiverTables.yml"));

            var iteration_inputs = new List<IterationInputs>
            {
                new IterationInputs
                {
                    Candidate_Folder = Path.Combine(liver_path, "candidate_data_time_var_and_static"),
                    Donor_Folder = Path.Combine(liver_path, "donor_data")
                }
            };
            // create simulationinputs
            var inputs = new SimulationInputs
            {
                Policy_File = Path.Combine(liver_path, "LiverAllocationPolicy_Reduced.yml"),
                Derived_File = Path.Combine(liver_path, "LiverDerivedFields.yml"),
                Screened_File = Path.Combine(liver_path, "LiverScreenedFields.yml"),
                Tables_File = Path.Combine(liver_path, "LiverTables.yml"),
                Model_Type = Model_Type.offer_only,
                Model_File = Path.Combine(liver_path, "LiverTables.yml"),
                Random_Seed = 9389029,
                Iterations = iteration_inputs
            };
            system = new SimulationSystem(inputs, OutputType.standard);
            system.SetRequiredFields();
            system.SetUpSystem();
            system.Iterations[0].CreateData(system.RequiredFields, system.CutoffDate);
            await system.Iterations[0].RunSimulationAsync("test", null);
            system.WriteSimulationResults("test");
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
