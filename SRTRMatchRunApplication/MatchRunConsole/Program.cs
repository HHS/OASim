using System;

namespace MatchRunConsole
{
    class Program
    {
        static void Main(string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 5)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file candidate_file donor_file output_path");
                Environment.Exit(0);
            }
        }
    }
}
