using CommandLine;
using MatchRunEngine;
using System.Collections.Generic;

namespace MatchRunCLI
{
    /// <summary>
    /// Options provided to the CLI for setting up the MatchRun System
    /// </summary>
    public class Options
    {
        [Option("allocation", Required = true, HelpText = "This is the allocation file in yaml format.")]
        public string policy_file { get; set; }

        [Option("derived", Required = false, HelpText = "This is the derived fields file in yaml format.")]
        public string derived_file { get; set; }

        [Option("screened", Required = false, HelpText = "This is the screened fields file in yaml format.")]
        public string screened_file { get; set; }

        [Option("tables", Required = false, HelpText = "This is the tables file in yaml format.")]
        public string tables_file { get; set; }

        [Option("candidate", Required = true, HelpText = "This is the candidate table. If one file is provided, it is treated as a flat file. " +
                                                         "If two files are provided, they are treated as a SQL Query and DSN connection.")]
        public IEnumerable<string> candidate { get; set; }

        [Option("donor", Required = true, HelpText = "This is the donor table. If one file is provided, it is treated as a flat file. " +
                                                         "If two files are provided, they are treated as a SQL Query and DSN connection.")]
        public IEnumerable<string> donor { get; set; }

        [Option("output", Required = true, HelpText = "This is the output file in a text format.")]
        public string output_file { get; set; }

        [Option("output_type", Required = false, HelpText = "This is the output type. Standard is the default, 'reqfields' will print all required fields" +
            "'derivedfields' will print all the fields in the derived file, 'allfields' will print everything including all cand/don fields.")]
        public OutputType output_type { get; set; } = OutputType.standard;

        [Option("loglevel", Required = false, HelpText = "This is the optional log level: 0, 1 or 2.")]
        public string loglevel { get; set; }

        public enum ReportType { matchrun, reqfields, validation };
        [Option("report_type", Required = false, HelpText = "Select type of report to create: matchrun, reqfields or validation. Matchrun is the default.")]
        public ReportType reqfieldreport { get; set; }

        [Option("ignore_validation", Required = false, HelpText = "Boolean true/false. true: automatically continue match run even if the policy is flagged as invalid.")]
        public bool ignore_validation { get; set; }
    }
}
