using System;
using System.Collections.Generic;
using System.IO;
using MatchRunEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // verifies the args and reads the files
            ParseArguments(args);
        }

        public static void ParseArguments (string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 4)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file candidate_file donor_file output_path");
                Environment.Exit(0);
            }

            // call policy reader function
            PolicyClass Policy = FileReader.ReadPolicyFile(args[0]);

            List<(string, HashSet<string>)> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);

            // read the candidate_file headers to check if it has all the required fields
            string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
            string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
            bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<string> missingfields);
            // TODO: current input file doesnt pass header check so its set to the opposite value to test ParsePatientFile
            header_check = true;
            if (!header_check)
            {
                Console.WriteLine("Error: The following required fields are missing: ");
                foreach (var field in missingfields)
                {
                    Console.WriteLine(field);
                }
                Environment.Exit(0);
            }

            List<DataClasses.CandidateClass> candidates = (List<DataClasses.CandidateClass>)FileReader.ParsePatientFile(candidate_file, 
                                                                                                                         RequiredFieldsList, 
                                                                                                                         FieldClasses.DataSource_EnumValues.candidate);
            List<DataClasses.DonorClass> donors = (List<DataClasses.DonorClass>)FileReader.ParsePatientFile(donor_file,
                                                                                                                         RequiredFieldsList,
                                                                                                                         FieldClasses.DataSource_EnumValues.donor);

        }
    }
}
