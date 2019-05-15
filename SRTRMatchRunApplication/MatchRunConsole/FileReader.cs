using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using System.Data;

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

            foreach (string line in File.ReadLines(policy_path))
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
            return MainPolicy;
        }

        /// <summary>
        /// Checks that the given candidate and donor headers have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        public static bool ValidateFields(List<string> candidate_headers
                                          ,List<string> donor_headers
                                          ,List<(string, HashSet<string>)> requiredfieldslist
                                          ,Dictionary<string, string> derivedfieldlist
                                          ,out List<string> missingfields)
        {
            // create a list of headers from both cand and donor
            List<string> headerfields = candidate_headers.Concat(donor_headers).ToList();
            List<string> requiredheaderfields = requiredfieldslist.Select(x => x.Item1).Except(derivedfieldlist.Keys).ToList();
            missingfields = requiredheaderfields.Except(headerfields).ToList();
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
            List<string> headers = null;
            // get first non-comment line in the file
            foreach (string line in File.ReadLines(file_path))
            {
                if (line.StartsWith("#")) continue;
                headers = line.Replace("\"", "").Split(",").ToList();
                break;
            }
            return headers;
        }

        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        ///<param name="Policy"></param>
        public static List<(string, HashSet<string>)> GetRequiredFields(PolicyClass Policy
                                                                        , Dictionary<string, string> derived_list
                                                                        , Dictionary<string, string> screened_list)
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
                MRGenericExpression screened_expression = new MRGenericExpression(field.Value);
                foreach (var inner_field in screened_expression.FieldNames)
                {
                    AddRequiredFields(requiredfields, inner_field, screened_expression.CategoricalPairs);
                }
            }
            // add all the fields and levels used in derived fields to required fields
            AddDerivedRequiredFields(derived_list, requiredfields);

            return requiredfields;
        }

        /// <summary>
        /// Adds all the fields in derived fields that are required to run the policy
        /// </summary>
        public static void AddDerivedRequiredFields(Dictionary<string, string> derived_list
                                                    ,List<(string, HashSet<string>)> requiredfields)
        {
            // parse required derived fields to get all the fields they require
            var required_derivedfields = derived_list.Where(x => requiredfields.Select(y => y.Item1)
                                                                                .Contains(x.Key))
                                                                                .ToDictionary(x => x.Key, x => x.Value);
            List<string> FieldNames;
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();
            List<string> remainder = required_derivedfields.Select(x => x.Key).ToList();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    derived_list.TryGetValue(fieldname, out string expression);
                    MRGenericExpression req_expression = new MRGenericExpression(expression);
                    if (req_expression.Table != null)
                    {
                        FieldNames = ReturnHeaders(expression);
                        foreach (var table_field in FieldNames)
                        {
                            // get levels used in the table for this field
                            var table_levels = new HashSet<string>();
                            foreach (DataRow row in req_expression.Table.Rows)
                            {
                                table_levels.Add(row[table_field].ToString());
                            }
                            table_dictionary.Add(table_field, table_levels);
                            AddRequiredFields(requiredfields, table_field, table_dictionary);
                        }
                    }
                    else
                    {
                        FieldNames = req_expression.FieldNames.ToList();
                        foreach (var inner_field in req_expression.FieldNames)
                        {
                            AddRequiredFields(requiredfields, inner_field, req_expression.CategoricalPairs);
                        }
                    }
                    innerleftover = FieldNames.Intersect(derived_list.Select(x => x.Key)).ToList();
                    remainder = remainder.Concat(innerleftover).ToList();
                    cleared_fields.Add(fieldname);
                }
                remainder = remainder.Except(cleared_fields).ToList();
                cleared_fields.Clear();
            }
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
        /// Creates a list of Fields for all the fields required to run the policy
        /// </summary>
        public static HashSet<Field> CreateFields(List<(string, HashSet<string>)> requiredfields
                                                                      ,List<string> cand_headers
                                                                      ,List<string> don_headers
                                                                      ,Dictionary<string, string> derived_list)
        {
            var Fields = new HashSet<Field>();
            Field.EvalTypeEnum fieldtype = new Field.EvalTypeEnum();
            MRGenericExpression derived_exp = null;
            foreach (var req_field in requiredfields)
            {
                // check if it is a derived field
                if (derived_list.TryGetValue(req_field.Item1, out string expression))
                {
                    derived_exp = new MRGenericExpression(expression);
                    // table field
                    if (derived_exp.Table != null)
                    {
                        fieldtype = Field.EvalTypeEnum.table;
                    }
                    // derived field
                    else
                    {
                        fieldtype = Field.EvalTypeEnum.derived;
                    }
                }
                // candidate categorical field
                else if (cand_headers.Contains(req_field.Item1) && req_field.Item2.Count > 0)
                {
                    fieldtype = Field.EvalTypeEnum.cand_categorical;
                }
                // candidate numerical field
                else if (cand_headers.Contains(req_field.Item1) && req_field.Item2.Count == 0)
                {
                    fieldtype = Field.EvalTypeEnum.cand_numeric;
                }
                // donor categorical field
                else if (don_headers.Contains(req_field.Item1) && req_field.Item2.Count > 0)
                {
                    fieldtype = Field.EvalTypeEnum.don_categorical;
                }
                // donor numerical field
                else if (don_headers.Contains(req_field.Item1) && req_field.Item2.Count == 0)
                {
                    fieldtype = Field.EvalTypeEnum.don_numeric;
                }
                // add it to the Field list with selected type and expression
                Fields.Add(new Field(req_field.Item1, fieldtype, derived_exp));
                // reset expression for non-derived fields
                derived_exp = null;
            }

            return Fields;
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
        /// Creates a list of candidate objects with required fields from given input file
        /// </summary>
        public static List<DataClasses.CandidateClass> ParseCandidateFile(string file_path
                                                                          , List<(string, HashSet<string>)> requiredfields)
        {
            var candidatelist = new List<DataClasses.CandidateClass>();
            // get all non-comment lines
            string[] cand_file = File.ReadAllLines(file_path).Where(x => !x.StartsWith("#")).ToArray();
            // find the positions of the required fields
            string[] headers = cand_file[0].Replace("\"", "").Split(",");
            var reqfields_and_positions = CreateRequiredFieldsAndPositions(headers, requiredfields);
            int id_position = Array.IndexOf(headers, "ID");
            // parse the candidates
            foreach (string line in cand_file.Skip(1))
            {
                string[] values = line.Replace("\"", "").Split(",");
                string id = values[id_position];
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var candidate = new DataClasses.CandidateClass(id, new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields);
                foreach (var field in reqfields_and_positions)
                {
                    string file_value = values[field.Item1].Trim();
                    ParseField(file_value, field, candidate.NumericValues, candidate.CategoricalValues, id);
                }
                // add it to the candidate list
                candidatelist.Add(candidate);
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a list of donor objects with required fields from given input file
        /// </summary>
        public static List<DataClasses.DonorClass> ParseDonorFile(string file_path
                                                           , List<(string, HashSet<string>)> requiredfields)
        {
            var donorlist = new List<DataClasses.DonorClass>();
            // get all non-comment lines
            string[] don_file = File.ReadAllLines(file_path).Where(x => !x.StartsWith("#")).ToArray();
            // find the positions of the required fields
            string[] headers = don_file[0].Replace("\"", "").Split(",");
            var reqfields_and_positions = CreateRequiredFieldsAndPositions(headers, requiredfields);
            int id_position = Array.IndexOf(headers, "ID");
            // parse the donors
            foreach (string line in don_file.Skip(1))
            {
                string[] values = line.Replace("\"", "").Split(",");
                string id = values[id_position];
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var donor = new DataClasses.DonorClass(id, "organ_1", numericfields, categoricalfields);
                foreach (var field in reqfields_and_positions)
                {
                    string file_value = values[field.Item1].Trim();
                    ParseField(file_value, field, donor.NumericValues, donor.CategoricalValues, id);
                }
                // add it to the candidate list
                donorlist.Add(donor);
            }
            return donorlist;
        }

        /// <summary>
        /// Creates a a list of the required fields and their column indices 
        /// </summary>
        public static List<(int, string, HashSet<string>)> CreateRequiredFieldsAndPositions(string[] values
                                                                                    ,List<(string, HashSet<string>)> requiredfields)
        {
            var reqfields_and_positions = new List<(int, string, HashSet<string>)>();
            // if the id is not found (TODO: add checking for organs too)
            int id = Array.IndexOf(values, "ID");
            if (id == -1)
            {
                throw new ArgumentException("Error: ID column not found in candidate file");
            }
            // TODO: get a list of indeces of multiple organs needed
            // get only required fields for the file by intersecting its headers with the full requiredfields list and saving its position
            foreach (string field in requiredfields.Select(x => x.Item1))
            {
                if (values.Contains(field))
                {
                    var field_levels = requiredfields.Find(x => x.Item1 == field).Item2;
                    reqfields_and_positions.Add((Array.IndexOf(values, field), field, field_levels));
                }
            }
            return reqfields_and_positions;
        }

        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        public static void ParseField(string file_value
                                      , (int, string, HashSet<string>) field
                                      , Dictionary<string, double?> numericfields
                                      , Dictionary<string, string> categoricalfields
                                      , string id)
        {
            // 0 = numerical, 1 = categorical
            int fieldtype = field.Item3.Count;
            // check for null value
            if (file_value == "NULL")
            {
                if (fieldtype == 0)
                {
                    numericfields.Add(field.Item2, double.NaN);
                }
                else
                {
                    categoricalfields.Add(field.Item2, null);
                }
            }
            else
            {
                if (fieldtype == 0)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + field.Item2);
                    }
                    numericfields.Add(field.Item2, numeric_value);
                }
                else
                {
                    if (!field.Item3.Contains(file_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + field.Item2);
                    }
                    categoricalfields.Add(field.Item2, file_value);
                }
            }
        }

            /// <summary>
            /// Creates a list of patient objects with required fields from given input file
            /// </summary>
            public static object ParsePatientFile(string file_path
                                          , List<(string, HashSet<string>)> requiredfields
                                          , string source)
        {
            var candidatelist = new List<DataClasses.CandidateClass>();
            var donorlist = new List<DataClasses.DonorClass>();
            Dictionary<string, double?> numericfields;
            Dictionary<string, string> categoricalfields;
            double numeric_value;
            int id = -1;
            bool headers_checked = false;
            var reqfields_and_positions = new List<(int, string, HashSet<string>)>();
            // parse the input file
            foreach (string line in File.ReadLines(file_path))
            {
                // skip comment lines
                if (line.StartsWith("#")) continue;
                string[] values = line.Replace("\"", "").Split(",");
                if (!headers_checked)
                {
                    // if the id is not found (TODO: add checking for organs too)
                    id = Array.IndexOf(values, "ID");
                    if (id == -1)
                    {
                        throw new ArgumentException("Error: ID column not found in patient file");
                    }
                    // TODO: get a list of indeces of multiple organs needed
                    // get only required fields for the file by intersecting its headers with the full requiredfields list and saving its position
                    foreach (string field in requiredfields.Select(x => x.Item1))
                    {
                        if (values.Contains(field))
                        {
                            var field_levels = requiredfields.Find(x => x.Item1 == field).Item2;
                            reqfields_and_positions.Add((Array.IndexOf(values, field), field, field_levels));
                        }
                    }
                    headers_checked = true;
                    continue;
                }
                // every line after this should be a patient
                numericfields = new Dictionary<string, double?>();
                categoricalfields = new Dictionary<string, string>();
                foreach (var field in reqfields_and_positions)
                {
                    string file_value = values[field.Item1].Trim();
                    if (file_value != "NULL")
                    {
                        // if the hashset is empty, it's a numerical
                        if (field.Item3.Count == 0)
                        {
                            // try parsing the value as a double and exit with an error message if it fails
                            if (!double.TryParse(file_value, out numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                            {
                                throw new ArgumentException("Error: Patient with ID " + values[id] + " has an uparsable value of " + file_value + " for " + field.Item2);
                            }
                            numericfields.Add(field.Item2, numeric_value);
                        }
                        // categorical field, also check if level is correct
                        else
                        {
                            if (!field.Item3.Contains(file_value))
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
                if (source == "candidate")
                {
                    candidatelist.Add(new DataClasses.CandidateClass(values[id], new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields));
                }
                else if (source == "donor")
                {
                    donorlist.Add(new DataClasses.DonorClass(values[id], "organ_1", numericfields, categoricalfields));
                }               
            }

            if (source == "candidate")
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
