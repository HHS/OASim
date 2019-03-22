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
            if (args.Length != 5)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file candidate_file donor_file output_path");
                //FIXME once setting debug CLI arguments is working:
                //Environment.Exit(0);
            }

            PolicyClass Policy = null;

            // call policy reader function
            // FIXME once arguments are working (get rid of the true)
            // if (Path.GetExtension(args[0]) == ".yml")
            if (true)
            {
                Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                //FileReader.ReadYamlFile(args[0]);
            }
            else
            {
                Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");
                //FileReader.ReadPolicyFile(args[0]);
            }

            List<FieldClasses.Field> RequiredFieldsList = PolicyClass.GetRequiredFields(Policy);

            // read the candidate_file headers to check if it has all the required fields
            string candidate_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\candidate_data_good.csv";
            string donor_file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\donor_data_good.csv";
            bool header_check = FileReader.ValidateHeaders(candidate_file, donor_file, RequiredFieldsList, out List<(string, string)> missingfields);

            if (!header_check)
            {
                Console.WriteLine("Error: The following required fields are missing: ");
                foreach (var field in missingfields)
                {
                    Console.WriteLine(field.Item1 + "from " + field.Item2);
                }
                Environment.Exit(0);
            }

            List<DataClasses.CandidateClass> candidates = FileReader.ParseCandidateFile(candidate_file, RequiredFieldsList);
            List<DataClasses.DonorClass> donors = FileReader.ParseDonorFile(donor_file, RequiredFieldsList);

        }
    }
}
