using CommandLine;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System;
using System.Collections.Generic;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.DataClasses;
using static SimulationEngine.EventHelper;
using static SimulationEngine.CandidateInfoHelper;
using MatchRunEngine;
using System.IO;
using System.Linq;
using SimulationEngine;
using ShellProgressBar;
using System.Threading;

namespace OASimCLI
{
    public class Program
    {
        public class Options
        {
            [Option("allocation", Required = true, HelpText = "This is the allocation file in yaml format.")]
            public string policy_file { get; set; }

            [Option("derived", Required = false, HelpText = "This is the derived fields file in yaml format.")]
            public string derived_file { get; set; }

            [Option("screened", Required = false, HelpText = "This is the screened fields file in yaml format.")]
            public string screened_file { get; set; }

            [Option("tables", Required = false, HelpText = "This is the tables file in yaml format.")]
            public string tables_file { get; set; }

            [Option("model_type", Required = true, HelpText = "This is the type of model being used (fixed_offer, poisson, or logistic_regression")]
            public IPlacementModel.model_type model_type { get; set; }

            [Option("model", Required = true, HelpText = "This is the placement model file in yaml format.")]
            public string model_file { get; set; }

            [Option("candidate_folders", Required = true, Separator = ',', HelpText = "This is the list of candidate folders separated by :. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data")]
            public IEnumerable<string> candidate_folders { get; set; }

            [Option("donor_folders", Required = true, Separator = ',', HelpText = "This is the list of donor folders separated by :. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data")]
            public IEnumerable<string> donor_folders { get; set; }

            [Option("output", Required = true, HelpText = "This is the output file in a text format.")]
            public string output_file { get; set; }

            [Option("output_type", Required = false, HelpText = "This is the output type. Standard is the default, 'reqfields' will print all required fields" +
                "'derivedfields' will print all the fields in the derived file, 'allfields' will print everything including all cand/don fields")]
            public OutputType output_type { get; set; } = OutputType.standard;

            [Option("loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2")]
            public string loglevel { get; set; }

            public enum ReportType { matchrun, reqfields, validation };
            [Option("reportType", Required = false, HelpText = "Select type of report to create: matchrun, reqfields or validation. Matchrun is the default")]
            public ReportType reqfieldreport { get; set; }

            [Option("random_seed", Required = false, HelpText = "This is an optional seed for the random number generator.")]
            public int? random_seed { get; set; }
        }

        static void Main(string[] args)
        {
            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o => RunMatchRun(o));
        }

        public static void RunMatchRun(Options options)
        {
            if (options.loglevel != null) SetUpLogger(options.loglevel);
            var allocation_results = new List<string>
                {
                    ("iteration, don_id, cand_id")
                };
            Console.WriteLine("Simulation started on " + DateTime.Now.ToString());
            try
            {
                // Deserealize the inputs
                Console.WriteLine("Reading allocation file...");
                var Policy = DeseralizePolicy(options.policy_file);
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.screened_file))
                {
                    Console.WriteLine("Reading screened fields file...");
                    screenedfile_list = DeseralizeScreenedInput(options.screened_file);
                }
                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.derived_file))
                {
                    Console.WriteLine("Reading derived fields file...");
                    derivedfile_list = DeseralizeDerivedInput(options.derived_file);
                }

                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.tables_file))
                {
                    Console.WriteLine("Reading tables file...");
                    tablesfile_list = DeseralizeTableInput(options.tables_file);
                }
                // TODO make the default case more informative to the user
                // Load the placement model
                IPlacementModel placement_model;
                switch (options.model_type)
                {
                    case IPlacementModel.model_type.fixed_offer:
                        placement_model = new FixedOfferModel(options.model_file);
                        break;
                    case IPlacementModel.model_type.offer_acceptance:
                        placement_model = new OfferAcceptanceModel(options.model_file);
                        break;
                    case IPlacementModel.model_type.offer_only:
                        placement_model = new OfferOnlyModel(options.model_file);
                        break;
                    default:
                        throw new NotImplementedException();
                }

                // Create the allocation system and validate it
                var allocationSystem = new AllocationSystem(new PolicySystem(Policy, screenedfile_list), placement_model);
                if (!ValidatePolicy(allocationSystem.policySystem, options.policy_file, true))
                    return;
                Console.WriteLine("Creating list of required fields and levels...");
                allocationSystem.SetRequiredFields(derivedfile_list, tablesfile_list, options.output_type);
                WriteTableCreateInfo();
                // check that candidate and donor folder lists have the same length
                if ((options.candidate_folders.Count() != options.donor_folders.Count()) &&
                    (options.candidate_folders.Count() != 1) &&
                    (options.donor_folders.Count() != 1))
                    throw new Exception("Candidate and donor folder lists must have the same length, or one must be length 1");
                var n_iter = options.candidate_folders.Count();
                // configure progress bar look and feel
                var pboptions = new ProgressBarOptions
                {
                    ForegroundColor = ConsoleColor.Yellow,
                    BackgroundColor = ConsoleColor.DarkYellow,
                    ForegroundColorDone = ConsoleColor.DarkGreen,
                    ProgressCharacter = '─',
                    ProgressBarOnBottom = true
                };
                // run the iterations
                using (var pbar = new ProgressBar(n_iter, $"Running simulation iteration 1/{n_iter}", pboptions))
                {
                    for (int i = 0; i < n_iter; i++)
                    {
                        pbar.Message = $"Setting up simulation iteration {i+1}/{n_iter}";
                        // read the candidate and donor file headers to check if they have all the required fields
                        //Console.WriteLine("Creating candidate table...");
                        var cand_ind = options.candidate_folders.Count() > 1 ? i : 0;
                        var cand_tables = BuildTablesFromDirectory(options.candidate_folders.ElementAt(cand_ind));
                        WriteTableCreateInfo(false);
                        //Console.WriteLine("Creating donor table...");
                        var don_ind = options.donor_folders.Count() > 1 ? i : 0;
                        var don_tables = BuildTablesFromDirectory(options.donor_folders.ElementAt(don_ind));
                        WriteTableCreateInfo(false);
                        var cand_headers = ReturnTableColumns(cand_tables);
                        var don_headers = ReturnTableColumns(don_tables);
                        //Console.WriteLine("Validating that all required fields are present in input data...");
                        var validate_result = ValidateFields(cand_headers, don_headers, allocationSystem.requiredFields, derivedfile_list);
                        if (!validate_result.valid)
                        {
                            var missing_message = "Error: The following required fields are missing: ";
                            foreach (var field in validate_result.missingfields)
                            {
                                missing_message = missing_message + Environment.NewLine + field;
                            }
                            throw new Exception(missing_message);
                        }
                        // create the candidate and donor lists
                        //Console.WriteLine("Parsing candidate file...");
                        var all_events = ParseEvents(cand_tables.Concat(don_tables).ToList(), allocationSystem.requiredFields);
                        var candinfo = CreateCandidateInfo(cand_tables, all_events.Where(x => x is Cand_Event).Select(y => y as Cand_Event).ToList(), allocationSystem.requiredFields);
                        //Console.WriteLine("Parsing donor file...");
                        //var donors = ParseDonorTables(don_tables,allocationSystem.requiredFields, options.output_type == OutputType.allfields);
                        // clear tables
                        cand_tables.Clear();
                        don_tables.Clear();

                        var Fields = CreateFields(allocationSystem.policySystem.requiredfields, cand_headers, don_headers, derivedfile_list, tablesfile_list);
                        // run through events
                        //Console.WriteLine("Running through the events...");
                        var removed_cands = new List<Candidate>();
                        // starting random seed
                        // if random_seed was not set in options, then use a random one
                        var starting_seed = (options.random_seed is null) ? Environment.TickCount : (int) options.random_seed;
                        pbar.Message = $"Running simulation iteration {i+1}/{n_iter}";
                        using (var child = pbar.Spawn(all_events.Count, $"Iteration {i + 1}"))
                        {
                            var n_events = all_events.Count;
                            var cur_event = 1;
                            // to get reproducibility with parallel execution, give each iteration its own Random instance
                            var random_seed = starting_seed + i * 100;
                            Log.Information("Iteration {@iteration} using random seed {@random_seed}", i+1, random_seed);
                            pbar.WriteLine($"Iteration {i + 1} using random seed {random_seed}");
                            Random random = new Random(random_seed);
                            foreach (var update in all_events)
                            {
                                child.Message = $"Iteration {i + 1} (event {cur_event++}/{n_events})";
                                if (update is Don_Event)
                                {
                                    var donor = (update as Don_Event).GetDonor();
                                    //Console.WriteLine("Donor event for id {0} at {1}", update.Id, update.Event_datetime);
                                    var (cand_id, null_cand_ids) = allocationSystem.Allocate(ReturnEligibleCandidates(candinfo, update.Event_datetime), donor, Fields, random);
                                    // add to output
                                    allocation_results.Add(i + 1 + "," + donor.id + "," + cand_id);
                                    // if any candidates couldn't be matched because of null values, output them to file
                                    if (null_cand_ids.Count > 0)
                                    {
                                        var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                                        //Console.WriteLine("Candidates could not be matched due to null values");
                                        WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                                        //Console.WriteLine("Null candidate ids written to " + null_cands_output_file);
                                    }
                                    // if organ was placed, remove recipient from list
                                    if (cand_id != null)
                                    {
                                        var placed_cand = candinfo[cand_id];
                                        removed_cands.Add(placed_cand.Candidate);
                                        candinfo.Remove(cand_id);
                                    }
                                }
                                else if (update is Cand_Event && !removed_cands.Exists(x => x.id == update.Id))
                                {
                                    //Console.WriteLine("Candidate event for id {0} at {1}", update.Id, update.Event_datetime);
                                    (update as Cand_Event).UpdateCand(candinfo[update.Id]);
                                }
                                child.Tick();
                            }
                        }
                        pbar.Tick();
                    }
                }

                if ((options.loglevel != null) && (options.loglevel != "0"))
                {
                    Console.WriteLine("Log file written with level " + options.loglevel);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            new FileInfo(options.output_file).Directory.Create();
            File.WriteAllLines(options.output_file, allocation_results);
            var message = "The simulation has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }

        public static bool ValidatePolicy(PolicySystem policySystem, string policyfile, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            if (!policySystem.validation_results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(policyfile).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, policySystem.validation_results.Messages);

                Console.WriteLine(string.Format("Policy is invalid. The full report has been written to {0}", policydoc));

                if (matchrun)
                {
                    bool waitforresponse = true;
                    Console.WriteLine("Continue simulation? Y/N");
                    while (waitforresponse)
                    {
                        var answer = Console.ReadLine().ToUpper();
                        if (answer == "N")
                            return false;
                        else if (answer == "Y")
                        {
                            waitforresponse = false;
                        }
                        else
                        {
                            Console.WriteLine("Continue matchun? Y/N");
                        }
                    }
                }
            }
            return true;
        }

        private static void WriteTableCreateInfo(bool toConsole = true)
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                var message = string.Format("   {0} {1} executed in {2} seconds, {3} rows read in", tabletype, msg.name, runtime, msg.rowcount);
                if (toConsole) Console.WriteLine(message);
                Log.Information(message);
            }
            query_info.Clear();
        }

        public static ITableDescriptor CreateDescriptorFromArgs(string type, string[] args)
        {
            if (args.Length == 1)
            {
                return ReturnTableDescriptor(type, args[0]);
            }
            else if (args.Length == 2)
            {
                var query = Array.Find(args, x => x.Contains(".sql"));
                var dsn = Array.Find(args, x => x.Contains(".dsn"));
                return ReturnTableDescriptor(type, query, dsn);
            }
            else
            {
                throw new Exception("Please provide either one flat file or a query file and dsn file for " + type);
            }
        }

        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        private static void SetUpLogger(string level)
        {
            if (level == "0")
            {
                Log.Logger = new LoggerConfiguration().CreateLogger();
                return;
            }

            var config = new ConfigurationBuilder()
                            .AddJsonFile("appsettings.json")
                            .Build();

            var levelSwitch = new LoggingLevelSwitch(LogEventLevel.Information);

            Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .MinimumLevel.ControlledBy(levelSwitch)
            .CreateLogger();

            if (level == "2") levelSwitch.MinimumLevel = LogEventLevel.Debug;

            Log.Information("Logging turned on with level {level} on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"), level);
        }
    }
}
