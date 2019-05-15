using System;
using System.Collections.Generic;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunConsole.FileReader;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 6)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file derivedfields_file screenedfields_file candidate_file donor_file output_file");
                Environment.Exit(0);
            }

            // runs the matchrun
            CreateMatchRun(args[0], args[1], args[2], args[3], args[4], args[5]);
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
                // read the derived fields file
                Dictionary<string, string> derived_list = ParseCreatedFields(derivedfields_file);
                Dictionary<string, string> screened_list = ParseCreatedFields(screenedfields_file);
                // create the required fields list from the Policy object
                List<(string, HashSet<string>)> RequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list);
                // read the candidate and donor file headers to check if they have all the required fields
                List<string> cand_headers = ReturnHeaders(candidate_file);
                List<string> don_headers = ReturnHeaders(donor_file);
                bool field_check = ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list, out List<string> missingfields);
                if (!field_check)
                {
                    Console.WriteLine("Error: The following required fields are missing: ");
                    foreach (var field in missingfields)
                    {
                        Console.WriteLine(field);
                    }
                    Environment.Exit(0);
                }
                // create the set of Fields from the RequiredFieldsList
                HashSet<Field> FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list);
                // create the candidate and donor lists
                List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)ParsePatientFile(candidate_file
                                                                                                                 , RequiredFieldsList
                                                                                                                 , "candidate");
                List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)ParsePatientFile(donor_file
                                                                                               , RequiredFieldsList
                                                                                               , "donor");


                List<DataClasses.CandidateClass> candidates2 = ParseCandidateFile(candidate_file, RequiredFieldsList);
                List<DataClasses.DonorClass> donors2 = ParseDonorFile(donor_file, RequiredFieldsList);
                // run the matchrun to get the sorted list of candidates and output it
                List<MRCandidate> sorted_candidates = RunMRFunction(Policy, candidates2, donors2[1], FieldList, screened_list);
                WriteCandidatesToFile(sorted_candidates, output_file);
                Console.WriteLine("Matchrun file written to " + output_file);
            }

            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Environment.Exit(0);
            }
        }
    }
}
