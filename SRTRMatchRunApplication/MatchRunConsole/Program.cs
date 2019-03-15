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

            PolicyClass Policy;

            // call policy reader function
            if (Path.GetExtension(args[0]) == ".yml")
            {
                Policy = FileReader.ReadYamlFile(args[0]);
            }
            else
            {
                Policy = FileReader.ReadPolicyFile(args[0]);
            }
        }
    }
}
