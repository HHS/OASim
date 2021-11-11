using CommandLine;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimulationEngine;
using ShellProgressBar;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.Table;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.DataHelper;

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
            public Model_Type model_type { get; set; }

            [Option("model", Required = true, HelpText = "This is the placement model file in yaml format.")]
            public string model_file { get; set; }

            [Option("candidate_folders", Required = true, Separator = ',', HelpText = "This is the list of candidate folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data")]
            public IEnumerable<string> candidate_folders { get; set; }

            [Option("donor_folders", Required = true, Separator = ',', HelpText = "This is the list of donor folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data")]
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

            [Option("cutoff", Required = false, HelpText = "This is an optional datetime to stop the simulation early.")]
            public string cutoff { get; set; }
        }

        static void Main(string[] args)
        {
            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o => RunMatchRun(o));
        }

        public static void RunMatchRun(Options options)
        {
            if (options.loglevel != null)
            {
                if (!SetUpLogger(options))
                    return;
            }
            var allocation_results = new ConcurrentBag<(DateTime, string, string, string)>();
            // configure progress bar look and feel
            var pboptions = new ProgressBarOptions
            {
                ForegroundColor = ConsoleColor.Yellow,
                BackgroundColor = ConsoleColor.DarkYellow,
                ForegroundColorDone = ConsoleColor.DarkGreen,
                ProgressCharacter = '─',
                ProgressBarOnBottom = true
            };
            var childOptions = new ProgressBarOptions
            {
                ForegroundColor = ConsoleColor.Cyan,
                BackgroundColor = ConsoleColor.DarkGray,
                ForegroundColorDone = ConsoleColor.DarkGreen,
                ProgressCharacter = '─',
                ProgressBarOnBottom = true
            };
            Console.WriteLine("Simulation started on " + DateTime.Now.ToString());
            try
            {
                // Deserealize the inputs
                var derivedfile_list = new List<IFieldDescriptor>();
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
                // Create the allocation system and validate it
                if (!string.IsNullOrEmpty(options.screened_file))
                    Console.WriteLine("Creating policy system from policy file and screened fields file...");
                else
                    Console.WriteLine("Creating policy system from policy file...");
                Console.WriteLine("Creating allocation system...");
                var mainallocationSystem = new AllocationSystem(new PolicySystem(options.policy_file, options.screened_file), options.model_file, options.model_type);
                if (!ValidatePolicy(mainallocationSystem.MatchRunSystem.PolicySystem, options, true))
                    return;
                Console.WriteLine("Creating list of required fields and levels...");
                mainallocationSystem.SetRequiredFields(derivedfile_list, tablesfile_list, options.output_type);
                WriteTableCreateInfo();
                // check that candidate and donor folder lists have the same length
                if ((options.candidate_folders.Count() != options.donor_folders.Count()) &&
                    (options.candidate_folders.Count() != 1) &&
                    (options.donor_folders.Count() != 1))
                    throw new Exception("Candidate and donor folder lists must have the same length, or one must be length 1");
                var n_iter = Math.Max(options.candidate_folders.Count(), options.donor_folders.Count());
                // if random_seed was not set in options, then use a random one
                var starting_seed = (options.random_seed is null) ? Environment.TickCount : (int)options.random_seed;
                // if cutoff date is used, check if its valid and then set it
                DateTime? cutoff_date = null;
                if (options.cutoff != null)
                {
                    if (!DateTime.TryParse(options.cutoff, out var checkdate))
                    {
                        throw new Exception($"Cutoff of {options.cutoff} is an invalid DateTime");
                    }
                    else
                    {
                        cutoff_date = checkdate;
                        Console.WriteLine($"Using cutoff date of {cutoff_date}");
                    }
                }
                // set up the iterations
                Console.WriteLine();
                Console.WriteLine();
                var tasks = new List<Task>();
                using var pbar = new ProgressBar(n_iter, $"Running simulation iteration 1/{n_iter}", pboptions);
                for (int i = 0; i < n_iter; i++)
                {
                    var index = i;
                    pbar.Message = $"Running {n_iter} simulation iterations";
                    tasks.Add(Task.Run(() =>
                    {
                        // set up alloc system for each iteration
                        var allocationSystem = new AllocationSystem(new PolicySystem(options.policy_file, options.screened_file), options.model_file, options.model_type);
                        allocationSystem.SetRequiredFields(derivedfile_list, tablesfile_list, options.output_type);
                        // read the candidate and donor file headers to check if they have all the required fields
                        var cand_ind = options.candidate_folders.Count() > 1 ? index : 0;
                        var cand_tables = BuildTablesFromDirectory(options.candidate_folders.ElementAt(cand_ind));
                        var don_ind = options.donor_folders.Count() > 1 ? index : 0;
                        var don_tables = BuildTablesFromDirectory(options.donor_folders.ElementAt(don_ind));
                        var cand_headers = ReturnTableColumns(cand_tables);
                        var don_headers = ReturnTableColumns(don_tables);
                        var field_descriptors = CreateFieldDescriptors(options.derived_file, cand_headers, don_headers);
                        var validate_result = ValidateFields(allocationSystem.RequiredFields, field_descriptors);
                        if (!validate_result.valid)
                        {
                            var missing_message = "Error: The following required fields are missing: ";
                            foreach (var field in validate_result.missingfields)
                            {
                                missing_message = missing_message + Environment.NewLine + field;
                            }
                            throw new Exception(missing_message);
                        }
                        var all_events = ParseEvents(cand_tables.Concat(don_tables).ToList(), allocationSystem.RequiredFields);
                        // select events before cutoff if one is used
                        if (cutoff_date != null)
                        {
                            all_events = all_events.Where(x => x.Event_datetime < cutoff_date).ToList();
                        }
                        var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, allocationSystem.RequiredFields);
                        // check if there are donor events
                        if (!all_events.Any(x => x is Don_Event))
                        {
                            bool waitforresponse = true;
                            Console.WriteLine("No donor events found");
                            Console.WriteLine("Continue simulation? Y/N");
                            while (waitforresponse)
                            {
                                var answer = Console.ReadLine().ToUpper();
                                if (answer == "N")
                                    return;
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
                        // clear tables
                        cand_tables.Clear();
                        don_tables.Clear();
                        // create fields
                        var Fields = CreateFields(allocationSystem.RequiredFields, field_descriptors, tablesfile_list);
                        // to get reproducibility with parallel execution, give each iteration its own Random instance
                        var random_seed = starting_seed + index * 100;
                        Log.Information("Iteration {@iteration} using random seed {@random_seed}", index + 1, random_seed);
                        Random random = new Random(random_seed);
                        // run through events
                        var n_events = all_events.Count;
                        var cur_event = 1;
                        using var child = pbar.Spawn(n_events, $"Iteration {index + 1}", childOptions);
                        foreach (var update in all_events)
                        {
                            child.Message = $"Iteration {index + 1}, seed {random_seed} (event {cur_event++}/{n_events})";
                            if (update is Don_Event)
                            {
                                var donor = (update as Don_Event).CreateDonor();
                                var (cand_id, null_cand_ids) = allocationSystem.Allocate(ReturnEligibleCandidates(candinfo, update.Event_datetime), donor, Fields, random);
                                // add to output
                                allocation_results.Add((update.Event_datetime, (index + 1).ToString(), donor.Id, cand_id));
                                // if any candidates couldn't be matched because of null values, output them to file
                                if (null_cand_ids.Count > 0)
                                {
                                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                                    WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                                }
                                // if organ was placed, set the candidate as transplanted
                                if (cand_id != null)
                                {
                                    candinfo[cand_id].Transplanted = true;
                                }
                            }
                            else if (update is Cand_Event && !(candinfo[update.Id].Transplanted))
                            {
                                (update as Cand_Event).UpdateCand(candinfo[update.Id]);
                            }
                            child.Tick();
                        }
                        pbar.Tick();
                    }));
                }
                // run the iterations
                Task t = Task.WhenAll(tasks.ToArray());
                t.Wait();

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
            // write out output from all the iterations
            new FileInfo(options.output_file).Directory.Create();
            var sorted_results = allocation_results.OrderBy(x => int.Parse(x.Item2)).ThenBy(x => x.Item1);
            var alloc_strings = sorted_results.Select(y => string.Join(",", y.Item2, y.Item3, y.Item4)).Prepend("iteration,don_id,cand_id");
            File.WriteAllLines(options.output_file, alloc_strings);
            var message = "The simulation has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }

        public static bool ValidatePolicy(PolicySystem policySystem, Options options, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            policySystem.ValidatePolicy(options.screened_file);
            if (!policySystem.Validation_results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(options.policy_file).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, policySystem.Validation_results.Messages);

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
        private static bool SetUpLogger(Options options)
        {
            if (options.loglevel == "0")
            {
                Log.Logger = new LoggerConfiguration().CreateLogger();
                return true;
            }

            try
            {
                var config = new ConfigurationBuilder()
                                .AddJsonFile("appsettings.json")
                                .Build();

                var infologpath = Path.Combine(Path.GetDirectoryName(options.output_file), "log", "infolog.txt");
                var fulllogpath = Path.Combine(Path.GetDirectoryName(options.output_file), "log", "fulllog.txt");

                var loggerconfig = new LoggerConfiguration()
                .ReadFrom.Configuration(config)
                .MinimumLevel.Information()
                .WriteTo.File(infologpath, restrictedToMinimumLevel: LogEventLevel.Information, rollingInterval: RollingInterval.Minute);

                if (options.loglevel == "2")
                {
                    loggerconfig = loggerconfig.MinimumLevel.Debug();
                    loggerconfig = loggerconfig.WriteTo.File(fulllogpath, restrictedToMinimumLevel: LogEventLevel.Debug, rollingInterval: RollingInterval.Minute);
                }

                Log.Logger = loggerconfig.CreateLogger();

                Log.Information("Logging turned on with level {level} on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"), options.loglevel);

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("Error reading log settings file" + Environment.NewLine + e.Message);
                bool waitforresponse = true;
                Console.WriteLine("Continue? Y/N");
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
                        Console.WriteLine("Continue? Y/N");
                    }
                }
                return true;
            }
        }
    }
}
