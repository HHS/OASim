using CommandLine;
using Serilog;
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
using static OASimCLI.Logging;


namespace OASimCLI
{
    public class Program
    {
        static void Main(string[] args)
        {
            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            string SMEassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(AllocationSystem)).GetName().Version.ToString();
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            Console.WriteLine($"OASim {GUIassemblyVersion} (SimulationEngine {SMEassemblyVersion}, MatchRunEngine {MREassemblyVersion}, {FrameworkVersion})");

            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o =>
            {
                if (o.report == Options.ReportType.reqfields)
                    GenerateReqFieldReport(o);
                else if (o.report == Options.ReportType.validation)
                    ValidatePolicyReport(o);
                else
                    RunSimulation(o);
            });
        }

        /// <summary>
        /// Runs the simulation and writes out the result
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void RunSimulation(Options options)
        {
            if (options.loglevel != null)
            {
                if (!SetUpLogger(options))
                    return;
            }
            var allocation_results = new ConcurrentBag<(DateTime, string, string, string)>();
            SimulationSystem system = null;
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
                // create simulationsystem
                Console.WriteLine("Creating Simulation System...");
                system = new SimulationSystem(CreateSimulationInputs(options));
                // validate the policy if requested
                if (!options.skip_validation)
                    if (!ValidatePolicy(system, true)) return;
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
                var iterations = system.Inputs.Iterations.Count;

                var setup_tasks = new List<Task>();
                for (int i = 0; i < iterations; i++)
                {
                    var index = i;
                    setup_tasks.Add(Task.Run(() =>
                    {
                        var iteration = system.Iterations[index];
                        // create data for the iteration
                        iteration.CreateData(system.RequiredFields, system.CutoffDate);
                        // write a warning if there are ineligible candidates
                        var ineligible_cands = iteration.Candidates.Count(x => x.Value.Eligibility_date == null);
                        if (ineligible_cands > 0)
                            Console.WriteLine($"Warning: {ineligible_cands} candidates in iteration {index + 1} are ineligible");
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
                    }));
                }

                Console.WriteLine($"Created data for {iterations} iterations");
                Task setup = Task.WhenAll(setup_tasks.ToArray());
                setup.Wait();
                WriteTableCreateInfo();
                Console.WriteLine();

                var sim_tasks = new List<Task>();
                using (var pbar = new ProgressBar(iterations, $"Running simulation iteration 1/{iterations}", pboptions))
                {
                    for (int i = 0; i < iterations; i++)
                    {
                        var index = i;
                        pbar.Message = $"Running {iterations} simulation iterations";
                        sim_tasks.Add(Task.Run(async () =>
                        {
                            var iteration = system.Iterations[index];
                            var don_events = iteration.Events.Count(x => x is Don_Event);
                            using var child = pbar.Spawn(don_events, $"Iteration {index + 1}", childOptions);
                            void ReportProgress(int value)
                            {
                                child.Message = $"Iteration {index + 1}, seed {iteration.Random_Seed} (donor event {value}/{don_events})";
                                if (value != 0) child.Tick();
                            }
                            var progressIndicator = new Progress<int>(ReportProgress);
                            await iteration.RunSimulationAsync(options.output_file, options.output_offers, progressIndicator);
                            pbar.Tick();
                        }));
                    }
                    Task sim = Task.WhenAll(sim_tasks.ToArray());
                    sim.Wait();
                }

                if ((options.loglevel != null) && (options.loglevel != "0"))
                {
                    Console.WriteLine("Log file written with level " + options.loglevel);
                }

                // write out output from all the iterations
                var (output, offer_output, preplacement_output) = system.WriteSimulationResults(options.output_file, options.output_offers);

                var message = "The simulation has been completed" + Environment.NewLine;

                if (output != Path.GetFullPath(options.output_file))
                    message += $"Error writing to {options.output_file}.{Environment.NewLine}The file has been written to the {output}";
                else
                    message += $"Output written to: {output}";

                message += options.output_offers ? $"{Environment.NewLine}Output offers written to {offer_output}{Environment.NewLine}Preplacements written to {preplacement_output}" : "";


                Console.WriteLine(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        /// <summary>
        /// Generates the Required Fields Report
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            try
            {             
                // Create new Simulation System.
                Console.WriteLine("Creating Simulation System...");
                var system = new SimulationSystem(CreateSimulationInputs(options));
                // generate the report
                Console.WriteLine("Preparing report...");
                system.WriteReqFieldReport(options.output_file);
                WriteTableCreateInfo();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            var message = "The required field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }

        /// <summary>
        /// Validates the Policy and writes out the report if it's invalid
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void ValidatePolicyReport(Options options)
        {
            Console.WriteLine("Policy validation started on " + DateTime.Now.ToString());
            try
            {
                // Create new Simulation System.
                Console.WriteLine("Creating Simulation System...");
                var system = new SimulationSystem(CreateSimulationInputs(options));
                ValidatePolicy(system, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        private static bool ValidatePolicy(SimulationSystem system, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            var results = system.ValidatePolicy();
            foreach (var (name, result) in results)
            {
                if (!result.All_Rules_Valid)
                {
                    var directory = Path.Combine(new FileInfo(system.Inputs.Metapolicy_File).Directory.ToString(), "policy_validation");
                    Directory.CreateDirectory(directory);
                    var policydoc = Path.Combine(directory, name + "_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                    File.WriteAllLines(policydoc, result.Messages);

                    Console.WriteLine($"{name} policy is invalid. The full report has been written to {policydoc}");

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
            }

            // clear validation messages if run continues 
            foreach (var policy in system.Metapolicy.PolicySystems.Values)
            {
                policy.Validation_results.Messages.Clear();
            }

            return true;
        }

        private static void WriteTableCreateInfo()
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                Console.WriteLine($"   {tabletype} {msg.name} executed in {runtime} seconds, {msg.rowcount} rows read in");
            }
            query_info.Clear();
        }

        private static SimulationInputs CreateSimulationInputs(Options o)
        {
            // check that candidate and donor folder lists have the same length
            var cand_folders_count = o.candidate_folders.Count();
            var don_folders_count = o.donor_folders.Count();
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
                    Candidate_Folder = o.candidate_folders.ElementAt(cand_ind),
                    Donor_Folder = o.donor_folders.ElementAt(don_ind)
                };
                iteration_inputs.Add(iteration);
            }
            // if cutoff date is used, check if its valid and then set it
            DateTime? cutoff_date = null;
            if (o.cutoff != null)
            {
                if (!DateTime.TryParse(o.cutoff, out var checkdate))
                {
                    throw new Exception($"Cutoff of {o.cutoff} is an invalid DateTime");
                }
                else
                {
                    cutoff_date = checkdate;
                    Console.WriteLine($"Using cutoff date of {cutoff_date}");
                }
            }
            // create simulationinputs
            return new SimulationInputs
            {
                Metapolicy_File = o.metapolicy_file,
                Random_Seed = o.random_seed,
                Cutoff_Date = cutoff_date,
                Iterations = iteration_inputs
            };
        }
    }
}
