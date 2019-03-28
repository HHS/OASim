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
                            List<SortClass> Fields = new List<SortClass>();
                            foreach (string field in tierfields)
                            {
                                Fields.Add(new SortClass(field));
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
        public static bool ValidateHeaders(string candidate_path, string donor_path, List<FieldClasses.Field> requiredfieldslist, out List<(string, string)> missingfields)
        {
            missingfields = new List<(string, string)>();
            // get the list of required fields not present in candidate headers and add to missingfields list with candidate type
            foreach (string field in requiredfieldslist.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.candidate.ToString())
                                                        .Select(x => x.FieldName).ToList()
                                                        .Except(ReturnHeaders(candidate_path)).ToList())
            {
                missingfields.Add((field, FieldClasses.DataSource_EnumValues.candidate.ToString()));
            }
            // get the list of required fields not present in donor headers and add to missingfields list with donor type
            foreach (string field in requiredfieldslist.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.donor.ToString())
                                                        .Select(x => x.FieldName).ToList()
                                                        .Except(ReturnHeaders(donor_path)).ToList())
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
        /// Returns a stringlist of the headers (first non-comment line) from given file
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

        /// <summary>
        /// Returns a list of Candidate objects given a candidate file and required fields
        /// </summary>
        public static List<DataClasses.CandidateClass> ParseCandidateFile(string file_path, List<FieldClasses.Field> requiredfields)
        {
            // check that the file exists
            if (!File.Exists(file_path))
            {
                Console.WriteLine("Error reading in the file for candidate parsing: file not found " + file_path);
                Environment.Exit(0);
            }

            StreamReader sr = new StreamReader(file_path);
            string line;
            string[] headers;
            string[] values;
            List<DataClasses.CandidateClass> candidatelist = new List<DataClasses.CandidateClass>();
            Dictionary<FieldClasses.NumericField, double> numericfields = new Dictionary<FieldClasses.NumericField, double>();
            Dictionary<FieldClasses.CategoricalField, string> categoricalfields = new Dictionary<FieldClasses.CategoricalField, string>();
            try
            {
                // get first non-comment line in the file
                while ((line = sr.ReadLine())[0] != '#')
                {
                    // get headers and find the ids of the required fields
                    headers = line.Replace("\"", "").Split(",");
                    List<(FieldClasses.Field, int)> req_field_positions = new List<(FieldClasses.Field, int)>();
                    int id = Array.IndexOf(headers, "ID");
                    // TODO: get a list of indeces of multiple organs needed
                    // if the id is not found (TODO: add checking for organs too)
                    if (id == -1)
                    {
                        Console.WriteLine("Error: ID column not found in candidate file");
                        Environment.Exit(0);
                    }
                    // get all candidate required fields and create two lists of required numeric and categorical fields
                    requiredfields = requiredfields.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.candidate.ToString());
                    List<FieldClasses.Field> requiredfields_numeric = requiredfields.FindAll(x => x.GetType() == typeof(FieldClasses.NumericField));
                    List<FieldClasses.Field> requiredfields_categorical = requiredfields.FindAll(x => x.GetType() == typeof(FieldClasses.CategoricalField));
                    // create a list of required fields and their position in the candidate file
                    foreach (FieldClasses.Field field in requiredfields)
                    {
                        req_field_positions.Add((field, Array.IndexOf(headers, field.FieldName)));
                    }
                    // every line after this should be a candidate
                    while ((line = sr.ReadLine()) != null)
                    {
                        values = line.Replace("\"", "").Split(",");
                        numericfields.Clear();
                        categoricalfields.Clear();
                        foreach (FieldClasses.NumericField num_field in requiredfields_numeric)
                        {
                            numericfields.Add(num_field, Double.Parse(values[req_field_positions.Find(x => x.Item1 == num_field).Item2]));
                        }
                        foreach (FieldClasses.CategoricalField cat_field in requiredfields_categorical)
                        {
                            categoricalfields.Add(cat_field, values[req_field_positions.Find(x => x.Item1 == cat_field).Item2]);
                        }
                        // create candidate object with its id, needed organ and lists of required fields and values
                        // TODO: verify the levels for categoricals
                        candidatelist.Add(new DataClasses.CandidateClass(values[id], new string[2]{"kidney", "liver"}, numericfields, categoricalfields));
                    }
                    // finished reading the file
                    break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error parsing the file " + e.ToString());
                Environment.Exit(0);
            }
            sr.Close();

            return candidatelist;
        }

        /// <summary>
        /// Returns a list of Donor objects given a donor file and required fields
        /// </summary>
        public static List<DataClasses.DonorClass> ParseDonorFile(string file_path, List<FieldClasses.Field> requiredfields)
        {
            // check that the file exists
            if (!File.Exists(file_path))
            {
                Console.WriteLine("Error reading in the file for donor parsing: file not found " + file_path);
                Environment.Exit(0);
            }

            StreamReader sr = new StreamReader(file_path);
            string line;
            string[] headers;
            string[] values;
            List<DataClasses.DonorClass> donorlist = new List<DataClasses.DonorClass>();
            Dictionary<FieldClasses.NumericField, double> numericfields = new Dictionary<FieldClasses.NumericField, double>();
            Dictionary<FieldClasses.CategoricalField, string> categoricalfields = new Dictionary<FieldClasses.CategoricalField, string>();
            try
            {
                // get first non-comment line in the file
                while ((line = sr.ReadLine())[0] != '#')
                {
                    // get headers and find the ids of the required fields
                    headers = line.Replace("\"", "").Split(",");
                    List<(FieldClasses.Field, int)> req_field_positions = new List<(FieldClasses.Field, int)>();
                    int id = Array.IndexOf(headers, "ID");
                    // TODO: get the index of the organ
                    // if the id is not found (TODO: add checking for organs)
                    if (id == -1)
                    {
                        Console.WriteLine("Error: ID column not found in candidate file");
                        Environment.Exit(0);
                    }
                    // get all donor required fields and create two lists of required numeric and categorical fields
                    requiredfields = requiredfields.FindAll(x => x.DataSource == FieldClasses.DataSource_EnumValues.donor.ToString());
                    List<FieldClasses.Field> requiredfields_numeric = requiredfields.FindAll(x => x.GetType() == typeof(FieldClasses.NumericField));
                    List<FieldClasses.Field> requiredfields_categorical = requiredfields.FindAll(x => x.GetType() == typeof(FieldClasses.CategoricalField));
                    // create a list of required fields and their position in the candidate file
                    foreach (FieldClasses.Field field in requiredfields)
                    {
                        req_field_positions.Add((field, Array.IndexOf(headers, field.FieldName)));
                    }
                    // every line after this should be a candidate
                    while ((line = sr.ReadLine()) != null)
                    {
                        values = line.Replace("\"", "").Split(",");
                        numericfields.Clear();
                        categoricalfields.Clear();
                        foreach (FieldClasses.NumericField num_field in requiredfields_numeric)
                        {
                            numericfields.Add(num_field, Double.Parse(values[req_field_positions.Find(x => x.Item1 == num_field).Item2]));
                        }
                        foreach (FieldClasses.CategoricalField cat_field in requiredfields_categorical)
                        {
                            categoricalfields.Add(cat_field, values[req_field_positions.Find(x => x.Item1 == cat_field).Item2]);
                        }
                        // create candidate object with its id, needed organ and lists of required fields and values
                        // TODO: verify the levels for categoricals
                        donorlist.Add(new DataClasses.DonorClass(values[id], "kidney", numericfields, categoricalfields));
                    }
                    // finished reading the file
                    break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error parsing the file " + e.ToString());
                Environment.Exit(0);
            }
            sr.Close();

            return donorlist;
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
