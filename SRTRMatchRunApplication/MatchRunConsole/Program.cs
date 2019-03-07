using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;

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
                //Environment.Exit(0);
            }
            // call policy reader function
            ReadPolicyFile(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + "\\policy_file.txt");
            //ReadPolicyFile(args[0]);
        }

        // read the policy file from the passed in path to a text file
        private static void ReadPolicyFile(string policy_path)
        {
            // check that the file exists
            if (!File.Exists(policy_path))
            {
                Console.WriteLine("Error reading in policy file: file not found");
                Environment.Exit(0);
            }

            StreamReader sr = new StreamReader(policy_path);
            string line;
            bool inpolicy = false;
            bool inrule = false;
            bool infilter = false;
            bool intierlist = false;
            // PolicyObject MainPolicy = new PolicyObject.Create();
            // RuleObject Rule = null;
            // TierObject TierList = null;
            // FilterObject Filter = null;
            try
            {
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "<POLICY>")
                    {
                        inpolicy = true;
                        continue;
                    }
                    else if (line == "</POLICY>")
                    {
                        inpolicy = false;
                        continue;
                    }
                    else if (inpolicy)
                    {
                        if (line == "<RULE>")
                        {
                            inrule = true;
                            //Rule = new RuleObject.Create();
                            continue;
                        }
                        else if (line == "</RULE>")
                        {
                            inrule = false;
                            // MainPolicy.AddRule(Rule);
                            continue;
                        }
                        else if (line == "<FILTER>")
                        {
                            infilter = true;
                            // Filter = new FilterObject.Create();
                            continue;
                        }
                        else if (line == "</FILTER>")
                        {
                            infilter = false;
                            // Rule.AddFilter(Filter);
                            continue;
                        }
                        else if (line == "<TIERLIST>")
                        {
                            intierlist = true;
                            // TierList = new TierObject.Create();
                            continue;
                        }
                        else if (line == "</TIERLIST>")
                        {
                            intierlist = false;
                            // Rule.AddTier(TierList);
                            continue;
                        }
                        // if in policy but not any other tags, the next line is the policy name
                        else if ((inrule == false) && (infilter == false) && (intierlist == false))
                        {
                            // MainPolicy.name = line;
                            continue;
                        }
                        // if in policy and rule but not others, it is a rule name
                        else if ((inrule == true) && (infilter == false) && (intierlist == false))
                        {
                            // Rule.name = line; or create object here with name
                            continue;
                        }
                        // this line is the filter value
                        else if ((inrule == true) && (infilter == true) && (intierlist == false))
                        {
                            // Filter.Add(line);
                            continue;
                        }
                        // this line is a tier string (filter and sort)
                        else if ((inrule == true) && (infilter == false) && (intierlist == true))
                        {
                            // TierList.Add(line);
                            continue;
                        }
                    }
                }
            }
            catch
            {
                Console.WriteLine("Error parsing the policy file");
                Environment.Exit(0);
            }
        }
    }
}
