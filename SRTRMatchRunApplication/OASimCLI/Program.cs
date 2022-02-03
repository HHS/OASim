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
using static MatchRunEngine.TableHelper;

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

            [Option("model_type", Required = true, HelpText = "This is the type of model being used (fixed_offer, poisson, or logistic_regression).")]
            public Model_Type model_type { get; set; }

            [Option("model", Required = true, HelpText = "This is the placement model file in yaml format.")]
            public string model_file { get; set; }

            [Option("candidate_folders", Required = true, Separator = ',', HelpText = "This is the list of candidate folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data.")]
            public IEnumerable<string> candidate_folders { get; set; }

            [Option("donor_folders", Required = true, Separator = ',', HelpText = "This is the list of donor folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data.")]
            public IEnumerable<string> donor_folders { get; set; }

            [Option("output", Required = true, HelpText = "This is the output file in a text format.")]
            public string output_file { get; set; }

            [Option("output_type", Required = false, HelpText = "This is the output type. Standard is the default, 'reqfields' will print all required fields, " +
                "'derivedfields' will print all the fields in the derived file, 'allfields' will print everything including all cand/don fields.")]
            public OutputType output_type { get; set; } = OutputType.standard;

            [Option("loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2.")]
            public string loglevel { get; set; }

            public enum ReportType { matchrun, reqfields, validation };
            [Option("report_type", Required = false, HelpText = "Select type of report to create: matchrun, reqfields or validation. matchrun is the default.")]
            public ReportType reqfieldreport { get; set; }

            [Option("random_seed", Required = false, HelpText = "This is an optional seed for the random number generator.")]
            public int? random_seed { get; set; }

            [Option("cutoff", Required = false, HelpText = "This is an optional datetime at which to stop the simulation early.")]
            public string cutoff { get; set; }
        }

        public static SimulationSystem system { get; set; }

        static void Main(string[] args)
        {
            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o =>
            {
                if (o.reqfieldreport == Options.ReportType.reqfields)
                    GenerateReqFieldReport(o);
                else if (o.reqfieldreport == Options.ReportType.validation)
                    ValidatePolicyReport(o);
                else
                    RunMatchRun(o);
            });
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
                // check that candidate and donor folder lists have the same length
                var cand_folders_count = options.candidate_folders.Count();
                var don_folders_count = options.donor_folders.Count();
                if ((cand_folders_count != don_folders_count) && (cand_folders_count != 1) && (don_folders_count != 1))
                    throw new Exception("Candidate and donor folder lists must have the same length, or one must be length 1");
                var n_iter = Math.Max(cand_folders_count, don_folders_count);
                // create set of iterationinputs
                var iteration_inputs = new List<IterationInputs>();
                for (int i = 0; i < n_iter; i++)
                {
                    var cand_ind = cand_folders_count > 1 ? i : 0;
                    var don_ind = don_folders_count > 1 ? i : 0;
                    var iteration = new IterationInputs
                    {
                        Candidate_Folder = options.candidate_folders.ElementAt(cand_ind),
                        Donor_Folder = options.donor_folders.ElementAt(don_ind)
                    };
                    iteration_inputs.Add(iteration);
                }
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
                // create simulationinputs
                var inputs = new SimulationInputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    Model_Type = options.model_type,
                    Model_File = options.model_file,
                    Random_Seed = options.random_seed,
                    Cutoff_Date = cutoff_date,
                    Iterations = iteration_inputs
                };
                // create simulationsystem
                Console.WriteLine("Creating Simulation System...");
                system = new SimulationSystem(inputs, options.output_type);
                // validate the policy
                if (!ValidatePolicy(system, true))
                    return;
                // set the required fields
                Console.WriteLine("Setting the required fields...");
                system.SetRequiredFields();
                WriteTableCreateInfo();
                // validate each iteration
                Console.WriteLine("Validating that each iteration contains the required fields...");
                var validation_results = system.ValidateIterations();
                if (validation_results.Any(x => !x.valid))
                {
                    var missing_message = "Error: The following iterations are missing required fields: ";
                    foreach (var (iteration, valid, missingfields) in validation_results.Where(x => !x.valid))
                    {
                       missing_message += Environment.NewLine + $"Iteration {iteration + 1} : ";
                        foreach (var field in missingfields)
                        {
                            missing_message += Environment.NewLine + field;
                        }
                        missing_message += Environment.NewLine;
                    }
                    throw new Exception(missing_message);
                }
                // set up the iterations
                Console.WriteLine("Setting up iterations...");
                system.SetUpSystem();
                Console.WriteLine();
                Console.WriteLine();
                var tasks = new List<Task>();
                using var pbar = new ProgressBar(n_iter, $"Running simulation iteration 1/{n_iter}", pboptions);
                for (int i = 0; i < n_iter; i++)
                {
                    var index = i;
                    pbar.Message = $"Running {n_iter} simulation iterations";
                    tasks.Add(Task.Run(async () =>
                    {
                        Console.WriteLine($"Creating candidates and events for iteration {0}", index + 1);
                        var iteration = system.Iterations[index];
                        // create data for the iteration
                        iteration.CreateData(system.RequiredFields, system.CutoffDate);
                        // check if there are donor events
                        if (!iteration.Events.Any(x => x is Don_Event))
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
                        Log.Information("Iteration {@iteration} using random seed {@random_seed}", index + 1, iteration.Random_Seed);
                        Console.WriteLine($"Running simulation for iteration {0}", index + 1);

                        using var child = pbar.Spawn(iteration.Events.Count, $"Iteration {index + 1}", childOptions);
                        void ReportProgress(int value)
                        {
                            child.Message = $"Iteration {index + 1}, seed {iteration.Random_Seed} (event {value++}/{iteration.Events.Count})";
                            child.Tick();
                        }   
                        var progressIndicator = new Progress<int>(ReportProgress);
                        var results = await iteration.RunSimulationAsync(options.output_file, progressIndicator);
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
            system.WriteSimulationResults(options.output_file);
            var message = "The simulation has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }

        public static bool ValidatePolicy(SimulationSystem system, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            var results = system.ValidatePolicy();
            if (!results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(system.Inputs.Policy_File).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, results.Messages);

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

        public static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(options.output_file), "requiredfields.csv");
            try
            {
                // check that candidate and donor folder lists have the same length
                var cand_folders_count = options.candidate_folders.Count();
                var don_folders_count = options.donor_folders.Count();
                if ((cand_folders_count != don_folders_count) && (cand_folders_count != 1) && (don_folders_count != 1))
                    throw new Exception("Candidate and donor folder lists must have the same length, or one must be length 1");
                var n_iter = Math.Max(cand_folders_count, don_folders_count);
                // create set of iterationinputs
                var iteration_inputs = new List<IterationInputs>();
                for (int i = 0; i < n_iter; i++)
                {
                    var cand_ind = cand_folders_count > 1 ? i : 0;
                    var don_ind = don_folders_count > 1 ? i : 0;
                    var iteration = new IterationInputs
                    {
                        Candidate_Folder = options.candidate_folders.ElementAt(cand_ind),
                        Donor_Folder = options.donor_folders.ElementAt(don_ind)
                    };
                    iteration_inputs.Add(iteration);
                }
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
                // create simulationinputs
                var inputs = new SimulationInputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    Model_Type = options.model_type,
                    Model_File = options.model_file,
                    Random_Seed = options.random_seed,
                    Cutoff_Date = cutoff_date,
                    Iterations = iteration_inputs
                };
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new SimulationSystem(inputs, options.output_type);
                // set the required fields
                Console.WriteLine("Setting the required fields...");
                system.SetRequiredFields();
                WriteTableCreateInfo();
                // generate the report
                Console.WriteLine("Preparing report...");
                system.WriteReqFieldReport(filepath);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            var message = "The required field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + filepath;
            Console.WriteLine(message);
        }

        private static void ValidatePolicyReport(Options options)
        {
            Console.WriteLine("Policy validation started on " + DateTime.Now.ToString());
            try
            {
                // create the Policy object from the policy_file
                Console.WriteLine("Reading allocation file...");

                var system = new SimulationSystem
                {
                    PolicySystem = new PolicySystem(options.policy_file, options.screened_file),
                    Inputs = new SimulationInputs()
                };
                system.Inputs.Screened_File = options.screened_file;
                system.Inputs.Policy_File = options.policy_file;
                ValidatePolicy(system, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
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
