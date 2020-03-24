using System;
using System.Collections.Generic;
using CommandLine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using System.IO;
using System.Linq;
using MatchRunEngine;
using Serilog;
using Serilog.Core;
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

        private static void RunMatchRun(Options options)
        {
            if (options.loglevel != null) SetUpLogger(options.loglevel);
            Console.WriteLine("Matchrun started on " + DateTime.Now.ToString());
            try
            {
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.screened_file))
                {
                    Console.WriteLine("Reading screened fields file...");
                    screenedfile_list = DeseralizeScreenedInput(options.screened_file);
                }
                // create the Policy object from the policy_file
                Console.WriteLine("Reading allocation file...");
                var Policy = DeseralizePolicy(options.policy_file);
				if (!ValidatePolicy(Policy, options.policy_file, screenedfile_list, true))
                    return;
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
                // create the required fields list from the Policy object
                Console.WriteLine("Creating list of required fields and levels...");
                var RequiredFields = GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list, options.output_type);
                WriteTableCreateInfo();

                // read the candidate and donor file headers to check if they have all the required fields
                Console.WriteLine("Creating candidate table...");
                var cand_table = BuildTableFromDescriptor(CreateDescriptorFromArgs("candidate", options.candidate.ToArray()));
                WriteTableCreateInfo();
                Console.WriteLine("Creating donor table...");
                var don_table = BuildTableFromDescriptor(CreateDescriptorFromArgs("donor", options.donor.ToArray()));
                WriteTableCreateInfo();
                var cand_headers = ReturnTableColumns(cand_table);
                var don_headers = ReturnTableColumns(don_table);
                Console.WriteLine("Validating that all required fields are present in input data...");
                var validate_result = ValidateFields(cand_headers, don_headers, RequiredFields, derivedfile_list);
                if (!validate_result.valid)
                {
                    var missing_message = "Error: The following required fields are missing: ";
                    foreach (var field in validate_result.missingfields)
                    {
                        missing_message = missing_message + Environment.NewLine + field;
                    }
                    throw new Exception(missing_message);
                }

                // create the set of Fields and Tables from the RequiredFieldsList
                var FieldList = CreateFields(RequiredFields, cand_headers, don_headers, derivedfile_list, tablesfile_list);
                var ScreeenList = CreateScreenedFields(screenedfile_list);
                // create the candidate and donor lists
                Console.WriteLine("Parsing candidate file...");
                var candidates = ParseCandidateTable(cand_table, RequiredFields, options.output_type == OutputType.allfields);
                Console.WriteLine("Parsing donor file...");
                var donors = ParseDonorTable(don_table, RequiredFields, options.output_type == OutputType.allfields);
                // clear tables
                cand_table.Clear();
                don_table.Clear();

                // run the matchrun to get the sorted list of candidates
                Console.WriteLine("Running matchrun function...");
                var mr_result = RunMRFunction(Policy, candidates, donors[0], FieldList, ScreeenList);
                // if any candidates couldn't be matched because of null values, output them to file
                if (mr_result.null_cand_ids.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                    Console.WriteLine("Candidates could not be matched due to null values");
                    WriteNullCandidateIDsToFile(mr_result.null_cand_ids.ToList(), null_cands_output_file);
                    Console.WriteLine("Null candidate ids written to " + null_cands_output_file);
                }
                // output the sorted candidates to file
                WriteCandidatesToFile(mr_result.parsed_candidates, donors[0], FieldList, options.output_type, options.output_file);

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


        public static bool ValidatePolicy(PolicyClass Policy, string policyfile, List<ExpressionFieldDescriptor> screened_tiers, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            var policy_required = new Dictionary<string, RequiredField>();
            AddPolicyRequiredFields(Policy, policy_required);
            AddScreenedRequiredFields(screened_tiers.Where(item => item.SpecificTier).ToList(), policy_required);
            var validation_results = Validate_Policy_File(Policy, policy_required, screened_tiers);
            Console.WriteLine("Validation completed");
            if (!validation_results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(policyfile).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, validation_results.Messages);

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
        private static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(options.output_file), "requiredfields.csv");
            try
            {
                // create the Policy object from the policy_file
                Console.WriteLine("Reading allocation file...");
                var Policy = DeseralizePolicy(options.policy_file);

                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.derived_file))
                {
                    Console.WriteLine("Reading derived fields file...");
                    derivedfile_list = DeseralizeDerivedInput(options.derived_file);
                }
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.screened_file))
                {
                    Console.WriteLine("Reading screened fields file...");
                    screenedfile_list = DeseralizeScreenedInput(options.screened_file);
                }
                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.tables_file))
                {
                    Console.WriteLine("Reading tables file...");
                    tablesfile_list = DeseralizeTableInput(options.tables_file);
                }

                // create the required fields list from the Policy object
                Console.WriteLine("Creating list of required fields and levels...");
                var RequiredFields = GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list, OutputType.reqfields);
                WriteTableCreateInfo();

                // read the candidate and donor file headers to check if they have all the required fields
                Console.WriteLine("Creating candidate table...");
                var cand_table = BuildTableFromDescriptor(CreateDescriptorFromArgs("candidate", options.candidate.ToArray()));
                WriteTableCreateInfo();
                Console.WriteLine("Creating donor table...");
                var don_table = BuildTableFromDescriptor(CreateDescriptorFromArgs("donor", options.donor.ToArray()));
                WriteTableCreateInfo();
                var cand_headers = ReturnTableColumns(cand_table);
                var don_headers = ReturnTableColumns(don_table);
                // Get field sources for the report
                var FieldList = GetFieldSources(RequiredFields, cand_headers, don_headers, derivedfile_list);
                WriteRequiredFields(RequiredFields, FieldList, filepath);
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
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(options.screened_file))
                {
                    Console.WriteLine("Reading screened fields file...");
                    screenedfile_list = DeseralizeScreenedInput(options.screened_file);
                }
                // create the Policy object from the policy_file
                Console.WriteLine("Reading allocation file...");
                var Policy = DeseralizePolicy(options.policy_file);
                ValidatePolicy(Policy, options.policy_file, screenedfile_list, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        public static void WriteTableCreateInfo()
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
        public static void SetUpLogger(string level)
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
