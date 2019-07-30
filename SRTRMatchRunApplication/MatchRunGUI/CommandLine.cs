using System;
using System.Collections.Generic;
using System.Text;
using CommandLine;

namespace MatchRunGUI
{
    class CommandLine    {
        public class Options
        {
            [Option('p', "policy", Required = true, HelpText = "This is the policy file in yaml format.")]
            public string policy_file { get; set; }
            [Option('f', "derived", Required = true, HelpText = "This is the derived fields file in yaml format.")]
            public string derived_file { get; set; }
            [Option('s', "screened", Required = true, HelpText = "This is the screened fields file in yaml format.")]
            public string screened_file { get; set; }
            [Option('c', "candidate", Required = true, HelpText = "This is the candidate file in csv or txt format.")]
            public string candidate_file { get; set; }
            [Option('d', "donor", Required = true, HelpText = "This is the donor file in csv or txt format.")]
            public string donor_file { get; set; }
            [Option('o', "output", Required = true, HelpText = "This is the output file in a text format.")]
            public string output_file { get; set; }
            [Option('l', "loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2")]
            public int loglevel { get; set; }
        }

        public static void RunCommandLine(string[] args)
        {
            Parser.Default.ParseArguments<Options>(args)
               .WithParsed(options => RunMatchRun(options));
        }

        private static void RunMatchRun(Options options)
        {
            Console.WriteLine("the screened file is" + options.screened_file);
        }

    }
}
