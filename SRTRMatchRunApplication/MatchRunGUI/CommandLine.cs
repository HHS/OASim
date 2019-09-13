using System;
using System.Collections.Generic;
using System.Text;
using CommandLine;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;
using static MatchRunEngine.DescriptorClass;
using static MatchRunGUI.MainWindow;
using static MatchRunEngine.ValidationFunctions;
using MatchRunGUI;
using System.IO;
using System.Linq;

namespace MatchRunGUI
{
    public class CommandLine
    {
        public class Options
        {
            [Option('p', "policy", Required = true, HelpText = "This is the policy file in yaml format.")]
            public string policy_file { get; set; }
            [Option('f', "derived", Required = true, HelpText = "This is the derived fields file in yaml format.")]
            public string derived_file { get; set; }
            [Option('s', "screened", Required = true, HelpText = "This is the screened fields file in yaml format.")]
            public string screened_file { get; set; }
            [Option('t', "tables", Required = true, HelpText = "This is the tables file in yaml format.")]
            public string tables_file { get; set; }
            [Option('c', "candidate", Required = true, HelpText = "This is the candidate file in csv or txt format.")]
            public string candidate_file { get; set; }
            [Option('d', "donor", Required = true, HelpText = "This is the donor file in csv or txt format.")]
            public string donor_file { get; set; }
            [Option('o', "output", Required = true, HelpText = "This is the output file in a text format.")]
            public string output_file { get; set; }
            [Option('l', "loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2")]
            public string loglevel { get; set; }
        }

        public static void RunCommandLine(string[] args)
        {
            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o => RunMatchRun(o));
        }

        private static void RunMatchRun(Options options)
        {
            if (options.loglevel != null) SetUpLogger(options.loglevel);
            Console.WriteLine("Matchrun started on " + DateTime.Now.ToString());
            try
            {
                // create the Policy object from the policy_file
                Console.WriteLine("Reading policy file...");
                var Policy = ReadPolicyFile(options.policy_file);
                // read the derived fields file
                Console.WriteLine("Reading derived fields file...");
                var derivedfile_list = DeseralizeDerivedInput(options.derived_file);
                Console.WriteLine("Reading screened fields file...");
                var screenedfile_list = DeseralizeScreenedInput(options.screened_file);
                Console.WriteLine("Reading tables file...");
                var tablesfile_list = DeseralizeTableInput(options.tables_file);
                // create the required fields list from the Policy object
                Console.WriteLine("Creating list of required fields and levels...");
                var RequiredFieldsList = GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list);

                multid_interval multi_tester = MutiDimTester(1);

                var policy_required = new List<(string field, HashSet<string> levels)>();

                AddPolicyRequiredFields(Policy
                                        , policy_required);

                Dictionary<string, Validation_Results> validation_results = Validate_Policy_File(Policy
                                                                                                , policy_required);


                // read the candidate and donor file headers to check if they have all the required fields
                var cand_headers = ReturnHeaders(options.candidate_file);
                var don_headers = ReturnHeaders(options.donor_file);
                Console.WriteLine("Validating that all required fields are present in input data...");
                var validate_result = ValidateFields(cand_headers, don_headers, RequiredFieldsList, derivedfile_list);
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
                var FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derivedfile_list, tablesfile_list);
                var ScreeenList = CreateScreenedFields(screenedfile_list);
                // create the candidate and donor lists
                Console.WriteLine("Parsing candidate file...");
                var candidates = ParseCandidateFile(options.candidate_file, RequiredFieldsList);
                Console.WriteLine("Parsing donor file...");
                var donors = ParseDonorFile(options.donor_file, RequiredFieldsList);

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
                WriteCandidatesToFile(mr_result.parsed_candidates, options.output_file);

                if (options.loglevel != "0")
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

    }
}
