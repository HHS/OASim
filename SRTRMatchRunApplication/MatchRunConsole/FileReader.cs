using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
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
        public static PolicyClass ReadTagsFile(string policy_path)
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
                                Fields.Add(new FieldClasses.NumericField(field, "candidate"));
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
            return MainPolicy;
        }

        /// <summary>
        /// Creates a PolicyClass object from a file. Parsing of the policy
        /// file is handled by the appropriate parsing function based on
        /// the file extension.
        /// </summary>
        /// <param name="policy_path"> Path to a policy file in yaml or tags format </param>
        /// <returns> Returns PolicyClass object </returns>
        public static PolicyClass ReadPolicyFile(string policy_path)
        {
            PolicyClass Policy;
            if (Path.GetExtension(policy_path) == ".yml")
            {
                Policy = ReadYamlFile(policy_path);
            }
            else
            {
                Policy = ReadTagsFile(policy_path);
            }

            return Policy;
        }
    }
}
