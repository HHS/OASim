using System;
using System.Collections.Generic;
using MatchRunEngine;
using System.Linq;
using static MatchRunEngine.MRFunction;
using System.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Microsoft.Extensions.Configuration;
using static MatchRunReader.FileReader;
using static MatchRunEngine.ValidationFunctions;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // check for the correct number of arguments
            if ((args.Length < 6) || (args.Length > 7))
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file derivedfields_file screenedfields_file candidate_file donor_file output_file loglevel(optional)");
                Environment.Exit(0);
            }
            // loglevel provided 
            else if (args.Length == 7)
            {
                SetUpLogger(args[6]);
            }
            // runs the matchrun
            CreateMatchRun(args[0], args[1], args[2], args[3], args[4], args[5]);

            // clean up
            Log.CloseAndFlush();
        }

        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        public static void SetUpLogger(string level)
        {
            if (level == "0") return;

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

        /// <summary>
        /// Runs the matchrun for the given input file strings
        /// </summary>
        public static void CreateMatchRun(string policy_file
                                          ,string derivedfields_file
                                          ,string screenedfields_file
                                          ,string candidate_file
                                          ,string donor_file
                                          ,string output_file)
        {
            try
            {
                // create the Policy object from the policy_file
                PolicyClass Policy = ReadPolicyFile(policy_file);
                foreach (MRBooleanExpression exp in Policy.RuleList[0].GetFilters())
                {
                    string saved_expression = "";
                    HashSet<MRBooleanExpression> expressions = new HashSet<MRBooleanExpression>();
                    MRBooleanExpression.CallOrSplitter(exp, ref saved_expression, ref expressions);
                }

                // read the derived fields file
                Dictionary<string, string> derived_list = ParseCreatedFields(derivedfields_file);
                Dictionary<string, string> screened_list = ParseCreatedFields(screenedfields_file);
                // create the required fields list from the Policy object
                List<(string, HashSet<string>)> RequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list);

                List<(string, HashSet<string>)> PolicyRequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list, false, false);
                // read the candidate and donor file headers to check if they have all the required fields
                List<string> cand_headers = ReturnHeaders(candidate_file);
                List<string> don_headers = ReturnHeaders(donor_file);

                List<MRBooleanExpression> filter_extract_test = Policy.RuleList[0].GetFilters();
                List<MRBooleanExpression> extract_sub_expressions = new List<MRBooleanExpression>();

                foreach (MRBooleanExpression filter in filter_extract_test) {
             
                    extract_sub_expressions.AddRange(filter.GetExpressionsSplitByOrs());
             
                }
             
                Dictionary<string, Dictionary<MRBooleanExpression, Dictionary<string, bool>>> numerics_valid = Validate_Numeric(extract_sub_expressions);
            
                foreach (string num_var in numerics_valid.Keys) {
            
                    foreach (MRBooleanExpression expression in numerics_valid[num_var].Keys) {

                        extract_sub_expressions.RemoveAll(item => item.CategoricalPairs.Count.Equals(expression.CategoricalPairs.Count) &&
                                                                  item.CategoricalPairs.Keys.All(key => expression.CategoricalPairs.ContainsKey(key) &&
                                                                                                        item.CategoricalPairs[key].SetEquals(expression.CategoricalPairs[key])));   
                                                                  
            
                    }
                }


                List<Dictionary<string, HashSet<string>>> categoricals_valid = GetUncoveredCombos(extract_sub_expressions
                                                                                                  , PolicyRequiredFieldsList);
             
             
                var validate_result = ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list);
                if (!validate_result.Item1)
                {
                    Console.WriteLine("Error: The following required fields are missing: ");
                    foreach (var field in validate_result.Item2)
                    {
                        Console.WriteLine(field);
                    }
                    Environment.Exit(0);
                }
                // create the set of Fields from the RequiredFieldsList
                HashSet<Field> FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list);
                // create the candidate and donor lists
                List<DataClasses.CandidateClass> candidates = ParseCandidateFile(candidate_file, RequiredFieldsList);
                List<DataClasses.DonorClass> donors = ParseDonorFile(donor_file, RequiredFieldsList);
                // run the matchrun to get the sorted list of candidates
                var mr_result = RunMRFunction(Policy, candidates, donors[0], FieldList, screened_list);
                // if any candidates couldn't be matched because of null vales, output them to file
                if (mr_result.Item2.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), "null_candidates.csv");
                    WriteNullCandidateIDsToFile(mr_result.Item2.ToList(), null_cands_output_file);
                }
                // output the sorted candidates to file
                WriteCandidatesToFile(mr_result.Item1, output_file);
                Console.WriteLine("Matchrun file written to " + output_file);
                Log.Information("Matchrun finished running on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"));
            }

            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Environment.Exit(0);
            }
        }
    }
}
