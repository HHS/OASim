using System;
using System.IO;
using System.Linq;
using CommandLine;
using MatchRunEngine;
using static MatchRunCLI.Logging;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableHelper;


namespace MatchRunCLI
{
    public class Program
    {        
        static void Main(string[] args)
        {
            var inputs = Parser.Default.ParseArguments<Options>(args);
            inputs.WithParsed(o =>
            {
                if (o.reqfieldreport == Options.ReportType.reqfields)
                    GenerateReqFieldReport(o);
                else if (o.reqfieldreport == Options.ReportType.validation)
                    ValidatePolicyReport(o);
                else
                    RunMatchRun(o);
            });
        }

        public static void RunMatchRun(Options options)
        {
            if (options.loglevel != null)
            {
                if (!SetUpLogger(options))
                    return;
            }
            Console.WriteLine("Matchrun started on " + DateTime.Now.ToString());
            try
            {
                // Create inputs for MatchRun System.
                var inputs = new MatchRunInputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    CandidateDescriptor = CreateDescriptorFromArgs("candidate", options.candidate.ToArray()),
                    DonorDescriptor = CreateDescriptorFromArgs("donor", options.donor.ToArray())
                };
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs, options.output_type);
                // validate policy system
                if (!options.ignore_validation && !ValidatePolicy(system, true)) return;
                // Set the required fields
                Console.WriteLine("Parsing tables and creating required fields and levels...");
                system.SetRequiredFieldsAndParseTables();
                WriteTableCreateInfo();
                // validate that all the fields exist in the data
                var (valid, missingfields) = system.ValidateFields();
                if (!valid)
                {
                    var missing_message = "Error: The following required fields are missing: ";
                    foreach (var field in missingfields)
                    {
                        missing_message = missing_message + Environment.NewLine + field;
                    }
                    throw new Exception(missing_message);
                }
                // Run the matchrun
                Console.WriteLine("Setting up and running matchrun function...");
                var sorted_cands = system.RunMatchRun();
                // if any candidates couldn't be matched because of null values, output them to file
                var null_cands = sorted_cands.Where(x => x.MatchRunResults[system.Donors[0].Id] is Null_Data).Select(x => x.Id).ToList();
                if (null_cands.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(options.output_file), "null_candidates.csv");
                    Console.WriteLine("Candidates could not be matched due to null values");
                    WriteNullCandidateIDsToFile(null_cands.ToList(), null_cands_output_file);
                    Console.WriteLine("Null candidate ids written to " + null_cands_output_file);
                }
                // output the sorted candidates to file
                system.WriteCandsToFile(options.output_file);

                if ((options.loglevel != null) && (options.loglevel != "0"))
                {
                    Console.WriteLine("Log file written with level " + options.loglevel);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + options.output_file;
            Console.WriteLine(message);
        }


        public static bool ValidatePolicy(MatchRunSystem system, bool matchrun)
        {
            Console.WriteLine("Validating that the policy is complete and disjoint...");
            var results = system.ValidatePolicy();
            if (!results.All_Rules_Valid)
            { 
                var directory = Path.Combine(new FileInfo(system.Inputs.Policy_File).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, results.Messages);

                Console.WriteLine(string.Format("Policy is invalid. The full report has been written to {0}", policydoc));

                if (matchrun)
                {
                    bool waitforresponse = true;
                    Console.WriteLine("Continue matchun? Y/N");
                    while (waitforresponse)
                    {
                        var answer = Console.ReadLine().ToUpper();
                        if (answer == "N")
                            return false;
                        else if (answer == "Y")
                        {
                            waitforresponse = false;
                        }
                        else
                        {
                            Console.WriteLine("Continue matchun? Y/N");
                        }
                    }
                }
            }
            return true;
        }

        public static void GenerateReqFieldReport(Options options)
        {
            Console.WriteLine("Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(options.output_file), "requiredfields.csv");
            try
            {
                // Create inputs for MatchRun System.
                var inputs = new MatchRunInputs
                {
                    Policy_File = options.policy_file,
                    Derived_File = options.derived_file,
                    Screened_File = options.screened_file,
                    Tables_File = options.tables_file,
                    CandidateDescriptor = CreateDescriptorFromArgs("candidate", options.candidate.ToArray()),
                    DonorDescriptor = CreateDescriptorFromArgs("donor", options.donor.ToArray())
                };
                // Create new MatchRun System.
                Console.WriteLine("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs, options.output_type);
                // Set the required fields
                Console.WriteLine("Parsing tables and creating list of required fields and levels...");
                system.SetRequiredFieldsAndParseTables();
                WriteTableCreateInfo();
                // generate the report
                Console.WriteLine("Preparing report...");
                system.WriteReqFieldReport(filepath);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            var message = "The required field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + filepath;
            Console.WriteLine(message);
        }

        private static void ValidatePolicyReport(Options options)
        {
            Console.WriteLine("Policy validation started on " + DateTime.Now.ToString());
            try
            {
                // create the Policy object from the policy_file
                Console.WriteLine("Reading allocation file...");

                var system = new MatchRunSystem
                {
                    PolicySystem = new PolicySystem(options.policy_file, options.screened_file),
                    Inputs = new MatchRunInputs()
                };
                system.Inputs.Screened_File = options.screened_file;
                system.Inputs.Policy_File = options.policy_file;
                ValidatePolicy(system, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }

        private static void WriteTableCreateInfo()
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                var message = string.Format("   {0} {1} executed in {2} seconds, {3} rows read in", tabletype, msg.name, runtime, msg.rowcount);
                Console.WriteLine(message);
            }
            query_info.Clear();
        }

        public static ITableDescriptor CreateDescriptorFromArgs(string type, string[] args)
        {
            if (args.Length == 1)
            {
                return ReturnTableDescriptor(type, args[0]);
            }
            else if (args.Length == 2)
            {
                var query = Array.Find(args, x => x.Contains(".sql"));
                var dsn = Array.Find(args, x => x.Contains(".dsn"));
                return ReturnTableDescriptor(type, query, dsn);
            }
            else
            {
                throw new Exception("Please provide either one flat file or a query file and dsn file for " + type);
            }
        } 
    }
}
