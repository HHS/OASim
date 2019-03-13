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

            // call policy reader function
            //ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");
            //ReadPolicyFile(args[0]);

            var input = new StreamReader("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
            var deserializer = new Deserializer();
            var Policy = deserializer.Deserialize<PolicyClass>(input);

        }

            //FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");
            //FileReader.ReadPolicyFile(args[0]);
        }
    }
}
