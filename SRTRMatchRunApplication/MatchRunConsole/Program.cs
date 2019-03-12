using System;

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
                //Environment.Exit(0);
            }
            // call policy reader function
            FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");
            //FileReader.ReadPolicyFile(args[0]);
        }
    }
}
