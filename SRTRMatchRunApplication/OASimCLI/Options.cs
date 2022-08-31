using CommandLine;
using MatchRunEngine;
using System.Collections.Generic;

namespace OASimCLI
{
    /// <summary>
    /// Options provided to the CLI for setting up the Simulation System
    /// </summary>
    public class Options
    {
        [Option("metapolicy", Required = true, HelpText = "This is the metapolicy file in yaml format.")]
        public string metapolicy_file { get; set; }

        [Option("candidate_folders", Required = true, Separator = ',', HelpText = "This is the list of candidate folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data.")]
        public IEnumerable<string> candidate_folders { get; set; }

        [Option("donor_folders", Required = true, Separator = ',', HelpText = "This is the list of donor folders separated by ','. Each folder corresponds to a simulation iteration; all the files inside will be parsed to build data.")]
        public IEnumerable<string> donor_folders { get; set; }

        [Option("output", Required = true, HelpText = "This is the output file in a text format.")]
        public string output_file { get; set; }

        [Option("output_type", Required = false, HelpText = "This is the output type. Standard is the default, 'reqfields' will print all required fields, " +
            "'derivedfields' will print all the fields in the derived file, 'allfields' will print everything including all cand/don fields.")]
        public OutputType output_type { get; set; } = OutputType.standard;

        [Option("loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2.")]
        public string loglevel { get; set; }

        public enum ReportType { matchrun, reqfields, validation };
        [Option("report_type", Required = false, HelpText = "Select type of report to create: matchrun, reqfields or validation. matchrun is the default.")]
        public ReportType reqfieldreport { get; set; }

        [Option("random_seed", Required = false, HelpText = "This is an optional seed for the random number generator.")]
        public int? random_seed { get; set; }

        [Option("cutoff", Required = false, HelpText = "This is an optional datetime at which to stop the simulation early.")]
        public string cutoff { get; set; }

        [Option("skip_validation", Required = false, HelpText = "If present: skip policy validation.")]
        public bool skip_validation { get; set; }

    }
}
