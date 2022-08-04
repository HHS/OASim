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
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.FileTableDescriptor;
using BenchmarkDotNet.Configs;
using System.Data;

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
                // wrong file for now
                Metapolicy_File = Path.Combine(liver_path, "LiverAllocationPolicy_Reduced.yml"),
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

    [MemoryDiagnoser]
    [ShortRunJob]
    public class HLABenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes");
        //static readonly string input_root = Path.Combine("C:", "Users", "E28432", "Documents", "repositories", "OASim",
             //"Scratch_And_Prototypes");
        /* reproduce unacceptable_antigens from KidneyDerivedFields.yml in the multiorgan test set*/
        // cand_antigen_tbl_ki
        //static readonly string cand_tbl_path = Path.Combine(input_root, "multiorgan", "hla", "KidneyCandAntigenTblSynthetic.csv");
        // don_hla_tbl_ki
        //static readonly string don_tbl_path = Path.Combine(input_root, "multiorgan", "hla", "KidneyDonHlaTblSynthetic.csv");
        // screen_equiv_tbl_ki
        //static readonly string equiv_tbl_path = Path.Combine(input_root, "multiorgan", "2019-01-17_ScreenEquivTbl.csv");
        //[Params("KI_ID_1756")]
        //public string cand_id;
        //[Params("KI_don_1")]
        //public string don_id;
        static readonly int seed = 9230;

        /* reproduce unacceptable_antigens from KidneyDerivedFields.yml in the KI2022_01 test set */
        /* 13741 donors, 142977 candidates */
        // cand_antigen_tbl_ki
        static readonly string cand_tbl_path = Path.Combine(input_root, "KI2022_01_Testing","Antigen_Data","Candidate","cleaned_candidate_antigen_data.csv");
        // don_hla_tbl_ki
        static readonly string don_tbl_path = Path.Combine(input_root, "KI2022_01_Testing","Antigen_Data","Donor","cleaned_donor_antigen_data.csv");
        // screen_equiv_tbl_ki
        static readonly string equiv_tbl_path = Path.Combine(input_root, "KI2022_01_Testing", "ScreenEquivTbl.csv");
        [Params("1786")]
        public string cand_id;
        [Params("AIC1015")]
        public string don_id;

        //[Params(100)]
        //[Params(100,1000)]
        [Params(100,1000,10000)]
        //[Params(-1)]
        public int N_Cand;

        //[Params(10)]
        //[Params(10,100)]
        [Params(10,100,1000)]
        //[Params(-1)]
        public int N_Don;



        private HLACheckField field;
        private DataTable cand_tbl, don_tbl, equiv_tbl;
        // donor and candidate IDs in the (optionally sampled down) candidate and donor tables, randomly shuffled
        private List<string> don_ids, cand_ids;

        [GlobalSetup(Target = nameof(HLACheckConstruct))]
        public void GlobalSetupConstructor()
        {
            LoadData(N_Cand, N_Don);
        }

        private void LoadData(int n_cand, int n_don)
        {
            // load tables
            cand_tbl = CreateTable(cand_tbl_path);
            don_tbl = CreateTable(don_tbl_path);
            equiv_tbl = CreateTable(equiv_tbl_path);

            // create a random number generator to shuffle the IDs
            Random rand = new Random(seed);

            // get IDs and shuffle them to help with sampling
            don_ids = don_tbl.AsEnumerable().Select(r => (string)r["don_id"]).ToList().Distinct().OrderBy(_ => rand.Next()).ToList();
            cand_ids = cand_tbl.AsEnumerable().Select(r => (string)r["cand_id"]).ToList().Distinct().OrderBy(_ => rand.Next()).ToList();

            // document counts
            Console.WriteLine($"Loaded {don_ids.Count()} donors and {cand_ids.Count()} candidates.");

            // sample the donor and candidate sets
            if (n_cand > 0)
            {
                cand_ids = cand_ids.Take((int)n_cand).Append(cand_id).ToList();
                cand_tbl = cand_tbl.AsEnumerable().Where(row => cand_ids.Contains(row["cand_id"])).CopyToDataTable();
            }
            else
            {
                n_cand = cand_ids.Count();
            }

            if (n_don > 0)
            {
                don_ids = don_ids.Take((int)n_don).Append(don_id).ToList();
                don_tbl = don_tbl.AsEnumerable().Where(row => don_ids.Contains(row["don_id"])).CopyToDataTable();
            }
            else
            {
                n_cand = cand_ids.Count();
            }
        }

        [GlobalSetup(Target = nameof(HLACheckEvaluate))]
        public void GlobalSetupEvaluate()
        {
            LoadData(N_Cand, N_Don);
            // create field
            field = new HLACheckField("unacceptable_antigens", HLAType.screening, cand_tbl, don_tbl, equiv_tbl);
        }

        [Benchmark]
        public HLACheckField HLACheckConstruct()
        {
            return new HLACheckField("unacceptable_antigens", HLAType.screening, cand_tbl, don_tbl, equiv_tbl);
        }

        [Benchmark]
        public int HLACheckEvaluate()
        {
            return field.GetEquivalencies(don_id, cand_id);
        }
    }

    [MemoryDiagnoser]
    public class InSetBenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes");
        static readonly string synth_path = Path.Combine(input_root, "KI2022_01_Testing", "synthetic_hla_precalc_five_percent.csv");

        private readonly FileTableDescriptor ftd = new FileTableDescriptor("synth_data", synth_path);

        [Params("AJAC161", "not_present")]
        public string don_id;
        [Params("1264337", "not_present")]
        public string cand_id;

        private InSetField field;

        [GlobalSetup(Target = nameof(InSetEval))]
        public void GlobalSetupEvaluate()
        {
            field = new InSetField("test", "don_id", "cand_id", ftd);
        }

        [Benchmark]
        public InSetField InSetConstruct()
        {
            return new InSetField("test", "don_id", "cand_id", ftd);
        }

        [Benchmark]
        public bool InSetEval()
        {
            return field.Lookup(don_id, cand_id);
        }
    }

    [MemoryDiagnoser]
    [ShortRunJob]
    public class BoolArrayBenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes", "KI2022_01_Testing");
        static readonly string file_root = "synthetic_hla_precalc_five_percent";

        private readonly FileTableDescriptor ftd_main =
            new FileTableDescriptor("data", Path.Combine(input_root, "Precalculated_HLA_Synthetic", file_root + ".csv"));
        private readonly FileTableDescriptor ftd_don =
            new FileTableDescriptor("don_ids", Path.Combine(input_root, "Precalculated_HLA_Synthetic", file_root + "_don_id.csv"));
        private readonly FileTableDescriptor ftd_cand =
            new FileTableDescriptor("cand_ids", Path.Combine(input_root, "Precalculated_HLA_Synthetic", file_root + "_cand_id.csv"));

        [Params("AJAC161", "not_present")]
        public string don_id;
        [Params("1264337", "not_present")]
        public string cand_id;

        private BoolArrayField field;

        [GlobalSetup(Target = nameof(BoolArrayEval))]
        public void GlobalSetupEvaluate()
        {
            field = new BoolArrayField("test", ftd_don, ftd_cand, ftd_main);
        }

        [Benchmark]
        public BoolArrayField BoolArrayConstruct()
        {
            return new BoolArrayField("test", ftd_don, ftd_cand, ftd_main);
        }

        [Benchmark]
        public bool BoolArrayEval()
        {
            return field.Lookup(don_id, cand_id);
        }
    }

    public class InSetImplementationComparisonBenchmarks
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes");
        static readonly string synth_path = Path.Combine(input_root, "KI2022_01_Testing", "synthetic_hla_precalc_five_percent.csv");

        private readonly FileTableDescriptor ftd = new FileTableDescriptor("synth_data", synth_path);

        [Params("AJAC161")]
        public string don_id;
        [Params("1264337", "not_present")]
        public string cand_id;

        private InSetField field;

        [GlobalSetup(Targets = new[] { nameof(InSetEvalOrig), nameof(InSetEvalDirect), nameof(InSetEvalIndirect) })]
        public void GlobalSetupEvaluate()
        {
            field = new InSetField("test", "don_id", "cand_id", ftd);
        }

        /// <summary>
        /// Original implementation; direct lookup on the class members but can't handle a don_id that isn't present
        /// </summary>
        /// <returns></returns>
        [Benchmark(Baseline = true)]
        public bool InSetEvalOrig()
        {
            return field.Set[don_id].Contains(cand_id);
        }
        /// <summary>
        /// Direct lookup with added don_id check
        /// </summary>
        /// <returns></returns>
        [Benchmark]
        public bool InSetEvalDirect()
        {
            return field.Set.ContainsKey(don_id) && field.Set[don_id].Contains(cand_id);
        }
        /// <summary>
        /// Using a class method
        /// </summary>
        /// <returns></returns>
        [Benchmark]
        public bool InSetEvalIndirect()
        {
            return field.Lookup(don_id, cand_id);
        }
    }

    class Program
    {
        // To run from the command-line, use
        // dotnet run --project .\MatchRunBenchmarks\MatchRunBenchmarks.csproj -c Release --filter *YourBenchmarkClass*
        static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

        // switch to the below invocation in order to debug a benchmark
        // this may break relative path references
        //static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, new DebugInProcessConfig());
    }
}
