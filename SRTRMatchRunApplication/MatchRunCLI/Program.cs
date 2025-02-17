using System;
using System.IO;
using System.Linq;
using CommandLine;
using MatchRunEngine;
using static MatchRunCLI.Logging;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.TableDescriptor;

namespace MatchRunCLI
{
    public class Program
    {   
        /// <summary>
        /// Inputs to the MatchRun System created from the given Options
        /// </summary>
        public static MatchRunInputs systeminputs { get; set; }

        static void Main(string[] args)
        {
            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            Console.WriteLine($"MRCalc {GUIassemblyVersion} (MatchRunEngine {MREassemblyVersion}, {FrameworkVersion})");

            var inputs = Parser.Default.ParseArguments<Options>(args);

            inputs.WithParsed(o =>
            {
                // Create inputs for MatchRun System.
                systeminputs = new MatchRunInputs
                {
                    Policy_File = o.policy_file,
                    Derived_File = o.derived_file,
                    Screened_File = o.screened_file,
                    Tables_File = o.tables_file,
                    CandidateDescriptor = CreateDescriptorFromArgs("candidate", o.candidate.ToArray()),
                    DonorDescriptor = CreateDescriptorFromArgs("donor", o.donor.ToArray())
                };
                // run the specified report
                if (o.report == Options.ReportType.reqfields)
                    GenerateReqFieldReport(o);
                else if (o.report == Options.ReportType.fields)
                    GenerateFieldReport(o);
                else if (o.report == Options.ReportType.validation)
                    ValidatePolicyReport(o);
                else
                    RunMatchRun(o);
            });
        }

        /// <summary>
        /// Runs the matchrun and writes out the results
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void RunMatchRun(Options options)
        {
            if (options.loglevel != null)
            {
                if (!SetUpLogger(options))
                    return;
            }
            Console.WriteLine("Matchrun started on " + DateTime.Now.ToString());
            try
            {
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(systeminputs);
                // validate policy system
                if (!options.ignore_validation && !ValidatePolicy(system, true)) return;
                // Set the required fields
                Console.WriteLine("Parsing tables and creating required fields and levels...");
                system.SetRequiredFieldsAndParseTables();
                WriteTableCreateInfo();
                // validate that all the fields exist in the data
                var (valid, missingfields) = system.ValidateFields();
                if (!valid)
                {
                    var missing_message = "Error: The following required fields are missing: ";
                    foreach (var field in missingfields)
                    {
                        missing_message = missing_message + Environment.NewLine + field;
                    }
                    throw new Exception(missing_message);
                }
                // Run the matchrun
                Console.WriteLine("Setting up and running matchrun function...");
                var sorted_cands = system.RunMatchRun();
                // if any candidates couldn't be matched because of null values, output them to file
                var null_cands = sorted_cands.Where(x => x.MatchRunResult is Null_Data).Select(x => x.Id).ToList();
                if (null_cands.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                    Console.WriteLine("Candidates could not be matched due to null values");
                    WriteNullCandidateIDsToFile(null_cands.ToList(), system.Donors[0].Id, null_cands_output_file);
                    Console.WriteLine("Null candidate ids written to " + null_cands_output_file);
                }
                // output the sorted candidates to file
                system.WriteCandsToFile(options.output_file);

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
            var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + Path.GetFullPath(options.output_file);
            Console.WriteLine(message);
        }

        /// <summary>
        /// Creates the Required Fields Report and writes it to file
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            try
            {
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(systeminputs);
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
        /// Creates the Field Report and writes it to file
        /// </summary>
        /// <param name="options">input to the CLI</param>
        public static void GenerateFieldReport(Options options)
        {
            Console.WriteLine("Field report started on " + DateTime.Now.ToString());
            try
            {
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(systeminputs);
                // generate the report
                Console.WriteLine("Preparing report...");
                system.WriteFieldReport(options.output_file);
                WriteTableCreateInfo();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            var message = "The field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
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
                // create the Policy object from the policy_file
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(systeminputs);
                ValidatePolicy(system, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        private static bool ValidatePolicy(MatchRunSystem system, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            var results = system.ValidatePolicy();
            if (!results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(system.Inputs.Policy_File).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, results.Messages);

                Console.WriteLine($"Policy is invalid. The full report has been written to {policydoc}");

                if (matchrun)
                {
                    bool waitforresponse = true;
                    Console.WriteLine("Continue matchun? Y/N");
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
    }
}
