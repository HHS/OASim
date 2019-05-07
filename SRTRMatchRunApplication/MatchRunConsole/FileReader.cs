using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using System.Data;
using GenericParsing;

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
            sr.Close();
            return MainPolicy;
        }

        /// <summary>
        /// Checks that the given candidate and donor files have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        public static bool ValidateFields(string candidate_path
                                          ,string donor_path
                                          ,List<(string, HashSet<string>)> requiredfieldslist
                                          ,Dictionary<string, string> derivedfieldlist
                                          ,out List<string> missingfields)
        {
            List<string> remainder = new List<string>();
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();
            missingfields = new List<string>();
            List<string> FieldNames;
            MRExpression.ParameterExtractionVisitor extract = new MRExpression.ParameterExtractionVisitor();
            // create a list of headers from both cand and donor
            List<string> availablefields = ReturnHeaders(candidate_path).Concat(ReturnHeaders(donor_path)).ToList();
            // get the set difference between the requiredfieldlist and headerfields 
            remainder = requiredfieldslist.Select(x => x.Item1).Except(availablefields).ToList();
            // find remaining fields in derivedfieldlist 
            while (remainder.Any())
            {
                foreach (string field in remainder)
                {
                    // if not in derived fields, then it is a missing field
                    if (!derivedfieldlist.ContainsKey(field))
                    {
                        missingfields.Add(field);
                        cleared_fields.Add(field);
                        continue;
                    }
                    availablefields.Add(field);
                    string source = derivedfieldlist.GetValueOrDefault(field);
                    if (File.Exists(source))
                    {
                        FieldNames = ReturnHeaders(source);
                    }
                    else
                    {
                        FieldNames = extract.ReturnFields(source);
                    }
                    // add any fields used in the source to the required fields list
                    foreach (string source_field in FieldNames)
                    {
                        AddRequiredFields(requiredfieldslist, source_field, null);
                    }
                    innerleftover = FieldNames.Select(x => x).Except(availablefields).ToList();
                    remainder = remainder.Concat(innerleftover).ToList();
                    cleared_fields.Add(field);
                }
                remainder = remainder.Except(cleared_fields).ToList();
                cleared_fields.Clear();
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
        public static List<string> ReturnHeaders(string file_path)
        {
            StreamReader sr = new StreamReader(file_path);
            string line;
            List<string> headers = null;
            // get first non-comment line in the file
            while ((line = sr.ReadLine()) != null)
            {
                if (line.StartsWith("#")) continue;
                headers = line.Replace("\"", "").Split(",").ToList();
                break;
            }
            sr.Close();

            return headers;
        }

        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        ///<param name="Policy"></param>
        public static List<(string, HashSet<string>)> GetRequiredFields(PolicyClass Policy
                                                                        , Dictionary<string, string> derived_list
                                                                        , Dictionary<string, string> screened_list
                                                                        , List<string> FileColumns)
        {
            List<(string, HashSet<string>)> requiredfields = new List<(string, HashSet<string>)>();
            // parse each Rule in the Policy
            foreach (var Rule in Policy.RuleList)
            {
                // parse the fields in donorfilter
                foreach (var fieldname in Rule.DonorFilter.FieldNames)
                {
                    AddRequiredFields(requiredfields, fieldname, Rule.DonorFilter.CategoricalPairs);
                }
                // parse the Tier list
                foreach (var Tier in Rule.TierList)
                {
                    // parse the fields in the candidatefilter
                    foreach (var fieldname in Tier.CandidateFilter.FieldNames)
                    {
                        AddRequiredFields(requiredfields, fieldname, Tier.CandidateFilter.CategoricalPairs);
                    }
                    // parse the SortNumber field
                    foreach (var Sort in Tier.SortFields)
                    {
                        // parse the SortNumber numeric fields and add them to the required field list
                        foreach (var numericfield in Sort.SortNumber.FieldNames)
                        {
                            AddRequiredFields(requiredfields, numericfield, Tier.CandidateFilter.CategoricalPairs);
                        }
                    }
                }
            }
            // add all the fields and levels used in screened fields to required fields
            foreach (var field in screened_list)
            {
                MRBooleanExpression screened_expression = new MRBooleanExpression(field.Value);
                foreach (var inner_field in screened_expression.FieldNames)
                {
                    AddRequiredFields(requiredfields, inner_field, screened_expression.CategoricalPairs);
                }
            }

            // parse required derived fields to get all the fields they require
            var required_derivedfields = derived_list.Where(x => requiredfields.Select(y => y.Item1)
                                                                                .Contains(x.Key))
                                                                                .ToDictionary(x => x.Key, x => x.Value);
            List<string> FieldNames;
            List<string> remainder = required_derivedfields.Select(x => x.Key).ToList();
            List<string> availablefields = required_derivedfields.Select(x => x.Key).ToList();
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    required_derivedfields.TryGetValue(fieldname, out string expression);
                    if (File.Exists(expression))
                    {
                        FieldNames = ReturnHeaders(expression);
                        // table fields dont have levels to add
                        foreach (var table_field in FieldNames)
                        {
                            AddRequiredFields(requiredfields, table_field, null);
                        }
                    }
                    else
                    {
                        MRBooleanExpression screened_expression = new MRBooleanExpression(expression);
                        FieldNames = screened_expression.FieldNames.ToList();
                        foreach (var inner_field in screened_expression.FieldNames)
                        {
                            AddRequiredFields(requiredfields, inner_field, screened_expression.CategoricalPairs);
                        }
                    }
                    innerleftover = FieldNames.Intersect(requiredfields.Select(x => x.Item1)).ToList();
                    remainder = remainder.Concat(innerleftover).ToList();
                    cleared_fields.Add(fieldname);
                }
                remainder = remainder.Except(cleared_fields).ToList();
                cleared_fields.Clear();
            }

            return requiredfields;
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) to the required field list
        /// </summary>
        public static void AddRequiredFields(List<(string, HashSet<string>)> requiredfields
                                              , string fieldname
                                              , Dictionary<string
                                              , HashSet<string>> categoricalfields)
        {
            // if it's a new field, add to required fields
            if (!requiredfields.Exists(x => (x.Item1.Equals(fieldname))))
            {
                requiredfields.Add((fieldname, new HashSet<string>()));
            }
            // if it's a categorical field, also add levels
            if (categoricalfields != null && categoricalfields.ContainsKey(fieldname))
            {
                HashSet<string> currentvalues = new HashSet<string>();
                int fieldindex = requiredfields.FindIndex(x => (x.Item1 == fieldname));
                if (categoricalfields.TryGetValue(fieldname, out currentvalues))
                {
                    requiredfields[fieldindex].Item2.UnionWith(currentvalues.Select(x => x.Trim('\'')));
                }
            }
        }

        /// <summary>
        /// Creates a dictionary of field names and sources from given created fields file
        /// </summary>
        public static Dictionary<string, string> ParseCreatedFields(string file_path)
        {
            Dictionary<string, string> created_fields = new Dictionary<string, string>();
            foreach (string line in File.ReadLines(file_path))
            {
                if ((line.StartsWith("#")) || (line == "name,source"))
                {
                    continue;
                }
                string[] values = line.Replace("\"", "").Split(",");
                for (int i = 0; i < values.Length; i++)
                {
                    values[i] = values[i].Replace(";", ",");
                }
                created_fields.Add(values[0], values[1]);
            }
            return created_fields;
        }


        /// <summary>
        /// Creates a dictionary of derived fields and their sources
        /// </summary>
        public static Dictionary<string, string> ParseDerivedFields(string file_path
                                                                    , out List<string> FileColumns
                                                                    , out Dictionary<string, DataTable> Tables)
        {
            Dictionary<string, string> derived_fields = new Dictionary<string, string>();
            Tables = new Dictionary<string, DataTable>();
            FileColumns = new List<string>();

            StreamReader sr = new StreamReader(file_path);
            string line;
            while ((line = sr.ReadLine()) != null)
            {
                List<string> tempFileColumns = new List<string>();
                if ((line.StartsWith("#")) || (line == "name,source"))
                {
                    continue;
                }
                string[] values = line.Replace("\"", "").Split(",");
                for (int i = 0; i < values.Length; i++)
                {
                    values[i] = values[i].Replace(";", ",");
                }
                derived_fields.Add(values[0], values[1]);

                // if the derived field refers to a file, the create a table from the data in the file
                if (File.Exists(values[1]))
                {
                    DataTable table = new DataTable();
                    DataColumn column;
                    DataRow row;

                    using (GenericParser parser = new GenericParser())
                    {
                        parser.SetDataSource(values[1]);
                        parser.ColumnDelimiter = ',';
                        parser.FirstRowHasHeader = true;
                        List<DataColumn> PrimaryKeys = new List<DataColumn>();

                        // create rows
                        bool FirstRow = true;
                        while (parser.Read())
                        {
                            if (FirstRow)
                            {
                                for (int i = 0; i < parser.ColumnCount; i++)
                                {
                                    tempFileColumns.Add(parser.GetColumnName(i));
                                    column = new DataColumn();
                                    column.DataType = typeof(string);
                                    column.ColumnName = parser.GetColumnName(i);
                                    column.ReadOnly = true;
                                    if (parser.GetColumnName(i) != values[0])
                                    {
                                        PrimaryKeys.Add(column);
                                    }
                                    table.Columns.Add(column);
                                }

                                FirstRow = false;
                            }

                            row = table.NewRow();
                            foreach (string name in tempFileColumns)
                            {
                                row[name] = parser[name];
                            }
                            table.Rows.Add(row);
                        }

                        // use primary keys to find the data in the table later
                        table.PrimaryKey = PrimaryKeys.ToArray();
                    }
                    Tables[values[0]] = table;
                    FileColumns.AddRange(tempFileColumns);
                }
            }
            sr.Close();
            return derived_fields;
        }

        public static object ParsePatientFile(string file_path
                                          , List<(string, HashSet<string>)> requiredfields
                                          , Field.FieldSourceEnum source)
        {
            List<DataClasses.CandidateClass> candidatelist = new List<DataClasses.CandidateClass>();
            List<DataClasses.DonorClass> donorlist = new List<DataClasses.DonorClass>();
            Dictionary<string, double> numericfields;
            Dictionary<string, string> categoricalfields;
            StreamReader sr = new StreamReader(file_path);

            string line;
            double numeric_value;
            // parse the input file
            while ((line = sr.ReadLine()) != null)
            {
                if (line.StartsWith("#")) continue;
                // get headers and find the ids of the required fields
                string[] headers = line.Replace("\"", "").Split(",");
                int id = Array.IndexOf(headers, "ID");
                // TODO: get a list of indeces of multiple organs needed
                // if the id is not found (TODO: add checking for organs too)
                if (id == -1)
                {
                    throw new ArgumentException("Error: ID column not found in patient file");
                }
                // get only required fields for the file by intersecting its headers with the full requiredfields list and saving its position
                List<(int, string, HashSet<string>)> reqfields_and_positions = new List<(int, string, HashSet<string>)>();
                foreach (string field in requiredfields.Select(x => x.Item1))
                {
                    if (headers.Contains(field))
                    {
                        reqfields_and_positions.Add((Array.IndexOf(headers, field), field, requiredfields.Find(x => x.Item1 == field).Item2));
                    }
                }
                // every line after this should be a patient
                while ((line = sr.ReadLine()) != null)
                {
                    string[] values = line.Replace("\"", "").Split(",");
                    numericfields = new Dictionary<string, double>();
                    categoricalfields = new Dictionary<string, string>();
                    foreach ((int, string, HashSet<string>) field in reqfields_and_positions)
                    {
                        string file_value = values[field.Item1];
                        if (file_value != "NULL")
                        {
                            // if the hashset is empty, it's a numerical
                            if (field.Item3.Count == 0)
                            {
                                // try parsing the value as a double and exit with an error message if it fails
                                if (!double.TryParse(file_value, out numeric_value) && !DateTime.TryParse(file_value, out dt))
                                {
                                    throw new ArgumentException("Error: Patient with ID " + values[id] + " has an uparsable value of " + file_value + " for " + field.Item2);
                                }
                                numericfields.Add(field.Item2, numeric_value);
                            }
                            // categorical field, also check if level is correct
                            else
                            {
                                if (!field.Item3.Contains(file_value) && !field.Item3.Contains("levels") && !field.Item2.Contains("cand_incompat_abo_eligible"))
                                {
                                    throw new ArgumentException("Error: Patient with ID " + values[id] + " has a value not found in the policy file " + file_value + " for " + field.Item2);
                                }
                                categoricalfields.Add(field.Item2, file_value);
                            }
                        }
                        else
                        {
                            numericfields.Add(field.Item2, double.NaN);
                        }
                    }
                    // add to the correct list
                    if (source == Field.FieldSourceEnum.candidate)
                    {
                        candidatelist.Add(new DataClasses.CandidateClass(values[id], new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields));
                    }
                    else if (source == Field.FieldSourceEnum.donor)
                    {
                        donorlist.Add(new DataClasses.DonorClass(values[id], "organ_1", numericfields, categoricalfields));
                    }
                }
            }
            sr.Close();

            if (source == Field.FieldSourceEnum.candidate)
            {
                return candidatelist;
            }
            else
            {
                return donorlist;
            }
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
