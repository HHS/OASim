using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;

namespace MatchRunConsole
{
    public class FileReader
    {
        /// <summary>
        /// Reads in the policy file, in .yml format, 
        /// and creates a PolicyClass object directly
        /// from the file using YamlDotNet's Deserializer
        /// </summary>
        /// <param name="policy_path"></param>
        /// <returns> Returns PolicyClass object </returns>
        public static PolicyClass ReadYamlFile(string policy_path)
        {
            var input = new StreamReader(policy_path);
            var deserializer = new Deserializer();
            var Policy = deserializer.Deserialize<PolicyClass>(input);
            return Policy;
        }

        // read the policy file from the passed in path to a text file
        public static PolicyClass ReadPolicyFile(string policy_path)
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
            // Policy variables
            PolicyClass MainPolicy = null;
            string MainPolicyName = null;
            List<RuleClass> MainPolicyRules = new List<RuleClass>();
            // Rule variables
            string rulename = null;
            string donorfilter = null;
            // Tier variables
            List<TierClass> TierList = new List<TierClass>();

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
                        MainPolicy = new PolicyClass(MainPolicyName, MainPolicyRules);
                        continue;
                    }
                    else if (inpolicy)
                    {
                        if (line == "<RULE>")
                        {
                            inrule = true;
                            continue;
                        }
                        else if (line == "</RULE>")
                        {
                            inrule = false;
                            MainPolicyRules.Add(new RuleClass(rulename, donorfilter, TierList));
                            continue;
                        }
                        else if (line == "<FILTER>")
                        {
                            infilter = true;
                            continue;
                        }
                        else if (line == "</FILTER>")
                        {
                            infilter = false;
                            continue;
                        }
                        else if (line == "<TIERLIST>")
                        {
                            intierlist = true;
                            TierList.Clear();
                            continue;
                        }
                        else if (line == "</TIERLIST>")
                        {
                            intierlist = false;
                            continue;
                        }
                        // if in policy but not any other tags, the next line is the policy name
                        else if ((inrule == false) && (infilter == false) && (intierlist == false))
                        {
                            MainPolicyName = line;
                            continue;
                        }
                        // if in policy and rule but not others, it is a rule name
                        else if ((inrule == true) && (infilter == false) && (intierlist == false))
                        {
                            rulename = line;
                            continue;
                        }
                        // this line is the filter value
                        else if ((inrule == true) && (infilter == true) && (intierlist == false))
                        {
                            donorfilter = line;
                            continue;
                        }
                        // this line is a tier string (filter and sort)
                        else if ((inrule == true) && (infilter == false) && (intierlist == true))
                        {
                            FieldClasses.DataSource_EnumValues Source = FieldClasses.DataSource_EnumValues.candidate;
                            string[] fulltierline = line.Split(":");
                            string filter = fulltierline[0];
                            string[] tierfields = fulltierline[1].Split(",");
                            // get rid of extra spaces (necessary for the unit test YmlVsTxtPolicyObjectComparisonTest)
                            for (int index = 0; index < tierfields.Length; index++)
                            {
                                tierfields[index] = tierfields[index].Trim();
                            }
                            List<FieldClasses.NumericField> Fields = new List<FieldClasses.NumericField>();
                            foreach (string field in tierfields)
                            {
                                Fields.Add(new FieldClasses.NumericField(field, Source));
                            }
                            TierList.Add(new TierClass(filter, Fields));
                            continue;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error parsing the policy file " + e.ToString());
                Environment.Exit(0);
            }
            sr.Close();
            return MainPolicy;
        }

        /// <summary>
        /// Checks that the given candidate and donor files have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        /// <param name="policy_path"></param>
        /// <returns> Returns PolicyClass object </returns>
        public static bool ValidateHeaders(string candidate_path, string donor_path, List<FieldClasses.Field> requiredfieldslist, out List<(string, string)> missingfields)
        {
            missingfields = new List<(string, string)>();

            List<string> cand_miss_list = ReturnMissingFields(candidate_path, 
                                            requiredfieldslist.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.candidate.ToString()));

            foreach (string field in cand_miss_list)
            {
                missingfields.Add((field, FieldClasses.DataSource_EnumValues.candidate.ToString()));
            }

            List<string> donor_miss_list = ReturnMissingFields(donor_path,
                                            requiredfieldslist.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.donor.ToString()));

            foreach (string field in donor_miss_list)
            {
                missingfields.Add((field, FieldClasses.DataSource_EnumValues.donor.ToString()));
            }
            // if there is at least one missing field, return false
            if (missingfields.Count > 0)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// Returns a tuple list of missing fields and their type given a file path and list of required fields to compare to
        /// </summary>
        private static List<string> ReturnMissingFields(string file_path, List<FieldClasses.Field> requiredfieldslist)
        {
            // get the headers from the given file
            List<string> headers = ReturnHeaders(file_path);
            // compare headers to list of fields and return new list
            List<string> missingfields = (requiredfieldslist.Select(x => x.FieldName).ToList().Except(headers)).ToList();
            // create the missing field list which contains source
            return missingfields;
        }

        /// <summary>
        /// Returns a string[] of the headers (first non-comment line) from given file
        /// </summary>
        private static List<string> ReturnHeaders(string file_path)
        {
            // check that the file exists
            if (!File.Exists(file_path))
            {
                Console.WriteLine("Error reading in the file for header validation: file not found " + file_path);
                Environment.Exit(0);
            }

            StreamReader sr = new StreamReader(file_path);
            string line;
            List<string> headers = null;
            try
            {
                // get first non-comment line in the file
                while ((line = sr.ReadLine())[0] != '#')
                {
                    headers = line.Replace("\"", "").Split(",").ToList();
                    break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error parsing the file " + e.ToString());
                Environment.Exit(0);
            }
            sr.Close();

            return headers;
        }
    }
}
