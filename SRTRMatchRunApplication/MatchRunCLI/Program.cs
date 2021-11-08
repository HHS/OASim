using System;
using System.Collections.Generic;
using CommandLine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableHelper;
using System.IO;
using System.Linq;
using MatchRunEngine;
using Serilog;
using Serilog.Events;
using Microsoft.Extensions.Configuration;

namespace MatchRunCLI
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

            [Option("candidate", Required = true, HelpText = "This is the candidate table. If one file is provided, it is treated as a flat file. " +
                                                             "If two files are provided, they are treated as a SQL Query and DSN connection")]
            public IEnumerable<string> candidate { get; set; }

            [Option("donor", Required = true, HelpText = "This is the donor table. If one file is provided, it is treated as a flat file. " +
                                                             "If two files are provided, they are treated as a SQL Query and DSN connection")]
            public IEnumerable<string> donor { get; set; }

            [Option("output", Required = true, HelpText = "This is the output file in a text format.")]
            public string output_file { get; set; }

            [Option("output_type", Required = false, HelpText = "This is the output type. Standard is the default, 'reqfields' will print all required fields" +
                "'derivedfields' will print all the fields in the derived file, 'allfields' will print everything including all cand/don fields")]
            public OutputType output_type { get; set; } = OutputType.standard;

            [Option("loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2")]
            public string loglevel { get; set; }

            public enum ReportType { matchrun, reqfields, validation};
            [Option("reportType", Required = false, HelpText = "Select type of report to create: matchrun, reqfields or validation. Matchrun is the default")]
            public ReportType reqfieldreport { get; set; }
        }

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
            Console.WriteLine("Matchrun started on " + DateTime.Now.ToString());
            try
            {
                // Create inputs for MatchRun System.
                var inputs = new Inputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    CandidateDescriptor = CreateDescriptorFromArgs("candidate", options.candidate.ToArray()),
                    DonorDescriptor = CreateDescriptorFromArgs("donor", options.donor.ToArray())
                };
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs);
                // Create the Policy System and validate it
                Console.WriteLine("Creating and validating Policy System...");
                system.CreatePolicySystem();
                if (!ValidatePolicy(system, true)) return;
                // Set the required fields
                Console.WriteLine("Creating list of required fields and levels...");
                system.SetRequiredFields(options.output_type);
                WriteTableCreateInfo();
                // Set up Candidate and Donor tables and validate their fields
                Console.WriteLine("Parsing candidate and donor data and validating it...");
                system.ParseCandAndDonTables();
                WriteTableCreateInfo();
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
                // Create Candidates and Donors
                Console.WriteLine("Creating candidates and donors...");
                system.CreateCandsAndDons(options.output_type == OutputType.allfields);
                // Set Fields to use in the matchrun
                Console.WriteLine("Creating Fields...");
                system.SetFields();
                // Run the matchrun
                Console.WriteLine("Running MatchRun function...");
                var sorted_cands = system.RunMatchRun();
                // if any candidates couldn't be matched because of null values, output them to file
                var null_cands = sorted_cands.Where(x => x.MatchRunResults[system.Donors[0].Id] is Null_Data).Select(x => x.Id).ToList();
                if (null_cands.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                    Console.WriteLine("Candidates could not be matched due to null values");
                    WriteNullCandidateIDsToFile(null_cands.ToList(), null_cands_output_file);
                    Console.WriteLine("Null candidate ids written to " + null_cands_output_file);
                }
                // output the sorted candidates to file
                system.WriteCandsToFile(options.output_type, options.output_file);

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
            var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }


        public static bool ValidatePolicy(MatchRunSystem system, bool matchrun)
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
        public static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(options.output_file), "requiredfields.csv");
            try
            {
                // Create inputs for MatchRun System.
                var inputs = new Inputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    CandidateDescriptor = CreateDescriptorFromArgs("candidate", options.candidate.ToArray()),
                    DonorDescriptor = CreateDescriptorFromArgs("donor", options.donor.ToArray())
                };
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs);
                // Create the Policy System and validate it
                Console.WriteLine("Creating and validating Policy System...");
                system.CreatePolicySystem();
                // Set the required fields
                Console.WriteLine("Creating list of required fields and levels...");
                system.SetRequiredFields(options.output_type);
                WriteTableCreateInfo();
                // Set up Candidate and Donor tables and validate their fields
                Console.WriteLine("Parsing candidate and donor data...");
                system.ParseCandAndDonTables();
                WriteTableCreateInfo();
                // Set Fields to use in the matchrun
                Console.WriteLine("Creating Fields...");
                system.SetFields();
                // Run the matchrun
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

                var system = new MatchRunSystem
                {
                    PolicySystem = new PolicySystem(options.policy_file, options.screened_file)
                };
                ValidatePolicy(system, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        private static void WriteTableCreateInfo()
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                var message = string.Format("   {0} {1} executed in {2} seconds, {3} rows read in", tabletype, msg.name, runtime, msg.rowcount);
                Console.WriteLine(message);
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
