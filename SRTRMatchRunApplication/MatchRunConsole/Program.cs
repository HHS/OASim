using System;
using System.Collections.Generic;
using System.IO;
using MatchRunEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using static MatchRunEngine.MRFunction;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // verifies the args and reads the files
            ParseArguments(args);
        }

        public static void ParseArguments(string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 4)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file candidate_file donor_file output_file");
                Environment.Exit(0);
            }
            try
            {
                // call policy reader function
                PolicyClass Policy = FileReader.ReadPolicyFile(args[0]);
                // create the required fields list
                List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);
                // read the candidate_file headers to check if it has all the required fields
                bool header_check = FileReader.ValidateHeaders(args[1], args[2], RequiredFieldsList, out List<string> missingfields);
                if (!header_check)
                {
                    Console.WriteLine("Error: The following required fields are missing: ");
                    foreach (var field in missingfields)
                    {
                        Console.WriteLine(field);
                    }
                    Environment.Exit(0);
                }
                // create the candidate and donor lists
                List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)FileReader.ParsePatientFile(args[1]
                                                                                                                            , RequiredFieldsList
                                                                                                                            , FieldClasses.DataSource_EnumValues.candidate);
                List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)FileReader.ParsePatientFile(args[2]
                                                                                               , RequiredFieldsList
                                                                                               , FieldClasses.DataSource_EnumValues.donor);

                // run the matchrun to get the sorted list of candidates
                MRFunction matchrun = new MRFunction();
                List<MRCandidate> sorted_candidates = matchrun.RunMRFunction(Policy, candidates, donors[0]);
                matchrun.WriteCandidatesToFile(sorted_candidates, args[3]);
                Console.WriteLine("Matchrun file written to " + args[3]);                
            }

            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Environment.Exit(0);
            }
        }

    }
}
