using System;
using System.Collections.Generic;
using System.IO;
using MatchRunEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using static MatchRunEngine.MRFunction;
using System.Data;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 5)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file derivedfields_file candidate_file donor_file output_file");
                //Environment.Exit(0);
            }

            args[0] = "C:\\Users\\GKnefelkamp\\Documents\\LungAllocationPolicy.yml";
            args[1] = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.csv";
            args[2] = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv";
            args[3] = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table.csv";

            // runs the matchrun
            CreateMatchRun(args[0], args[1], args[2], args[3], "C:\\Users\\GKnefelkamp\\Documents\\output.txt");// args[4]);
        }

        /// <summary>
        /// Runs the matchrun for the given input file strings
        /// </summary>
        public static void CreateMatchRun(string policy_file
                                          ,string derivedfields_file
                                          ,string candidate_file
                                          ,string donor_file
                                          ,string output_file)
        {
            //try
            //{
                // create the Policy object from the policy_file
                PolicyClass Policy = FileReader.ReadPolicyFile(policy_file);
                // read the derived fields file
                Dictionary<string, string> derived_fields = FileReader.ParseDerivedFields(derivedfields_file, out List<string> FileColumns, out Dictionary<string, DataTable> Tables);
                // create the required fields list from the Policy object
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy, FileColumns);
                // read the candidate and donor file headers to check if they have all the required fields
                bool field_check = FileReader.ValidateFields(candidate_file, donor_file, RequiredFieldsList, derived_fields, out List<string> missingfields);
                if (!field_check)
                {
                    Console.WriteLine("Error: The following required fields are missing: ");
                    foreach (var field in missingfields)
                    {
                        Console.WriteLine(field);
                    }
                    //Environment.Exit(0);
                }
                // create the candidate and donor lists
                List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)FileReader.ParsePatientFile(candidate_file
                                                                                                                            , RequiredFieldsList
                                                                                                                            , FieldClasses.DataSource_EnumValues.candidate);
                List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)FileReader.ParsePatientFile(donor_file
                                                                                               , RequiredFieldsList
                                                                                               , FieldClasses.DataSource_EnumValues.donor);
                // run the matchrun to get the sorted list of candidates and output it
                List<MRCandidate> sorted_candidates = RunMRFunction(Policy, candidates, donors[1], derived_fields, Tables);
                WriteCandidatesToFile(sorted_candidates, output_file);
                Console.WriteLine("Matchrun file written to " + output_file);                
            //}

            //catch (Exception e)
            //{
                //Console.WriteLine(e.Message);
                //Environment.Exit(0);
            //}
        }
    }
}
