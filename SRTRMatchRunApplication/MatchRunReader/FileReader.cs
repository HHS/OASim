using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using System.Data;
using System.Threading.Tasks;

namespace MatchRunReader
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
            input.Close();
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
                        string[] fulltierline = line.Split(':');
                        string filter = fulltierline[0];
                        string[] tierfields = fulltierline[1].Split(',');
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
        public static (bool valid,List<string> missingfields) ValidateFields(List<string> candidate_headers
                                          , List<string> donor_headers
                                          , List<(string field, HashSet<string> levels)> requiredfieldslist
                                          , List<IDerivedFieldDescriptor> derivedfieldlist)
        {
            // create a list of headers from both cand and donor
            var headerfields = candidate_headers.Concat(donor_headers).ToList();
            var derivednames = derivedfieldlist.Select(x => x.Name);
            var requiredheaderfields = requiredfieldslist.Select(x => x.field).Except(derivednames).ToList();
            var missingfields = requiredheaderfields.Except(headerfields).ToList();
            // if there is at least one missing field, return false
            if (missingfields.Count > 0)
            {
                return ValueTuple.Create(false, missingfields);
            }
            return ValueTuple.Create(true, missingfields);
        }

        /// <summary>
        /// Returns a stringlist of the headers (first non-comment line) from given file
        /// </summary>
        public static List<string> ReturnHeaders(string file_path)
        {
            var headerstring = File.ReadLines(file_path).Where(x => !x.StartsWith("#")).First();
            var headers = headerstring.Replace("\"", "").Split(',').ToList();
            return headers;
        }

        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        ///<param name="Policy"></param>
        public static List<(string field, HashSet<string> levels)> GetRequiredFields(PolicyClass Policy
                                                                        , List<IDerivedFieldDescriptor> derived_list
                                                                        , List<ExpressionFieldDescriptor> screened_list
                                                                        , List<ITableDescriptor> tables_list)
        {
            var requiredfields = new List<(string field, HashSet<string> levels)>();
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
                var screened_expression = new MRGenericExpression(field.Expression);
                foreach (var inner_field in screened_expression.FieldNames)
                {
                    AddRequiredFields(requiredfields, inner_field, screened_expression.CategoricalPairs);
                }
            }
            // add all the fields and levels used in derived fields to required fields
            AddDerivedRequiredFields(derived_list, tables_list, requiredfields);

            return requiredfields;
        }

        /// <summary>
        /// Adds all the fields in derived fields that are required to run the policy
        /// </summary>
        public static void AddDerivedRequiredFields(List<IDerivedFieldDescriptor> derived_list
                                                    , List<ITableDescriptor> tables_list
                                                    , List<(string field, HashSet<string> levels)> requiredfields)
        {
            List<string> FieldNames = null;
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            // parse required derived fields to get all the fields they require
            var remainder = derived_list.Where(x => requiredfields.Select(y => y.field)
                                                                                .Contains(x.Name))
                                                                                .Select(x => x.Name).ToList();

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    var field = derived_list.Find(x => x.Name == fieldname);
                    // Expression field
                    if (field is ExpressionFieldDescriptor)
                    {
                        var expression = (field as ExpressionFieldDescriptor).Expression;
                        var req_expression = new MRGenericExpression(expression);
                        FieldNames = req_expression.FieldNames.ToList();
                        foreach (var inner_field in req_expression.FieldNames)
                        {
                            AddRequiredFields(requiredfields, inner_field, req_expression.CategoricalPairs);
                        }
                    }
                    // Column field
                    else if (field is LookupFieldDescriptor)
                    {
                        var tabledesc = tables_list.Find(x => x.Name == (field as LookupFieldDescriptor).Table);
                        var columnname = (field as LookupFieldDescriptor).Column;
                        FieldNames = AddTableFields(tabledesc, requiredfields, columnname);
                    }
                    // HLA field
                    else if (field is HLACheckFieldDescriptor)
                    {
                        FieldNames = AddHLATables(field as HLACheckFieldDescriptor, tables_list, requiredfields);
                    }
                    innerleftover = FieldNames.Intersect(derived_list.Select(x => x.Name)).ToList();
                    remainder = remainder.Concat(innerleftover).ToList();
                    cleared_fields.Add(fieldname);
                }
                remainder = remainder.Except(cleared_fields).ToList();
                cleared_fields.Clear();
            }
        }

        public static List<string> AddHLATables(HLACheckFieldDescriptor hlafield
                                        , List<ITableDescriptor> tables_list
                                        , List<(string field, HashSet<string> levels)> requiredfields)
        {
            List<string> FieldNames = null;

            var tabledesc = tables_list.Find(x => x.Name == hlafield.Table1);
            FieldNames = AddTableFields(tabledesc, requiredfields);

            tabledesc = tables_list.Find(x => x.Name == hlafield.Table2);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields));
            
            tabledesc = tables_list.Find(x => x.Name == hlafield.Table3);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields));

            var uniquefields = FieldNames.GroupBy(x => x).Where(x => x.Count() == 1).Select(x => x.First()).ToList();
            FieldNames = FieldNames.Except(uniquefields).ToList();
            requiredfields.RemoveAll(x => FieldNames.Contains(x.field));

            return uniquefields;
        }

        private static readonly Dictionary<string, Table> loaded_tables = new Dictionary<string, Table>(); 

        public static List<string> AddTableFields(ITableDescriptor tabledesc
                                          , List<(string field, HashSet<string> levels)> requiredfields
                                          , string column = null)
        {
            var FieldNames = new List<string>();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            IEnumerable<string> distinctrow = null;
            if (!loaded_tables.TryGetValue(tabledesc.Name, out Table table))
            {
                table = Table.BuildTableFromDescriptor(tabledesc, column);
                loaded_tables.Add(table.Name, table);
            }
            FieldNames = table.Values.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList();
            foreach (var table_field in FieldNames)
            {
                var columnindex = table.Values.Columns.IndexOf(table_field);
                var columntype = table.Values.Columns[columnindex].DataType;
                if (columntype == typeof(string))
                {
                    distinctrow = table.Values.AsEnumerable().Select(row => row.Field<string>(table_field)).Distinct();
                    var table_levels = new HashSet<string>(distinctrow);
                    table_dictionary.Add(table_field, table_levels);
                }
                AddRequiredFields(requiredfields, table_field, table_dictionary);
            }
            return FieldNames;
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) to the required field list
        /// </summary>
        public static void AddRequiredFields(List<(string field, HashSet<string> levels)> requiredfields
                                              , string fieldname
                                              , Dictionary<string, HashSet<string>> categoricalfields)
        {
            // if it's a new field, add to required fields
            if (!requiredfields.Exists(x => (x.field.Equals(fieldname))))
            {
                requiredfields.Add((fieldname, new HashSet<string>()));
            }
            // if it's a categorical field, also add levels
            if (categoricalfields != null && categoricalfields.ContainsKey(fieldname))
            {
                int fieldindex = requiredfields.FindIndex(x => (x.field == fieldname));
                if (categoricalfields.TryGetValue(fieldname, out var currentvalues))
                {
                    requiredfields[fieldindex].levels.UnionWith(currentvalues.Select(x => x.Trim('\'')));
                }
            }
        }

        /// <summary>
        /// Creates a list of Fields for all the fields required to run the policy
        /// </summary>
        public static Dictionary<string, IField> CreateFields(List<(string field, HashSet<string> levels)> requiredfields
                                                                      , List<string> cand_headers
                                                                      , List<string> don_headers
                                                                      , List<IDerivedFieldDescriptor> derived_list
                                                                      , List<ITableDescriptor> table_list)
        {
            var Fields = new Dictionary<string, IField>();
            // check that each required field is unique
            var AllFields = derived_list.Select(x => x.Name).Concat(cand_headers).Concat(don_headers);
            var repeatfields = AllFields.GroupBy(x => x).Where(x => x.Count() > 1).SelectMany(x => x);
            var reqduplicates = requiredfields.Select(x => x.field).Intersect(repeatfields).ToList();
            if (reqduplicates.Count > 0)
            {
                var issue = Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, reqduplicates);
                throw new Exception("Error: duplicate required fields found: " + issue);
            }

            foreach (var req_field in requiredfields)
            {
                // check if it is a derived field
                var field = derived_list.Find(x => x.Name == req_field.field);
                if (field != null)
                {
                    if (field is ExpressionFieldDescriptor)
                    {
                        var expression = (field as ExpressionFieldDescriptor).Expression;
                        var derived_exp = new MRGenericExpression(expression);
                        Fields.Add(field.Name, new ExpressionField(field.Name, derived_exp));
                    }
                    else if (field is LookupFieldDescriptor)
                    {
                        var fieldoftype = (field as LookupFieldDescriptor);
                        var tabledesc = table_list.Find(x => x.Name == fieldoftype.Table) as ITableDescriptor;
                        loaded_tables.TryGetValue(tabledesc.Name, out Table saved_table);
                        Fields.Add(field.Name, new LookupField(fieldoftype.Name, fieldoftype.Column, saved_table));
                    }
                    else if (field is HLACheckFieldDescriptor)
                    {
                        var fieldoftype = field as HLACheckFieldDescriptor;
                        var tabledesc1 = table_list.Find(x => x.Name == fieldoftype.Table1) as ITableDescriptor;
                        if (tabledesc1 == null)
                        {
                            throw new Exception("table not defined: " + fieldoftype.Table1);
                        }
                        loaded_tables.TryGetValue(tabledesc1.Name, out Table table1);
                        var tabledesc2 = table_list.Find(x => x.Name == fieldoftype.Table2) as ITableDescriptor;
                        if (tabledesc2 == null)
                        {
                            throw new Exception("table not defined: " + fieldoftype.Table2);
                        }
                        loaded_tables.TryGetValue(tabledesc2.Name, out Table table2);
                        var tabledesc3 = table_list.Find(x => x.Name == fieldoftype.Table3) as ITableDescriptor;
                        if (tabledesc3 == null)
                        {
                            throw new Exception("table not defined: " + fieldoftype.Table3);
                        }
                        loaded_tables.TryGetValue(tabledesc3.Name, out Table table3);
                        Fields.Add(field.Name, new HLACheckField(fieldoftype.Name, table1.Values, table2.Values, table3.Values));
                    }
                }
                else
                {
                    InputField.InputType type;
                    // candidate categorical
                    if (cand_headers.Contains(req_field.field) && req_field.levels.Count > 0)
                        type = InputField.InputType.cand_categorical;
                    // candidate numeric
                    else if (cand_headers.Contains(req_field.field) && req_field.levels.Count == 0)
                        type = InputField.InputType.cand_numeric;
                    // donor categorical
                    else if (don_headers.Contains(req_field.field) && req_field.levels.Count > 0)
                        type = InputField.InputType.don_categorical;
                    // donor numeric
                    else if (don_headers.Contains(req_field.field) && req_field.levels.Count == 0)
                        type = InputField.InputType.don_numeric;
                    else
                        throw new Exception("Invalid type of required input field" + req_field.field);

                    Fields.Add(req_field.field, new InputField(req_field.field, type));
                }
                
            }
            return Fields;
        }

        public static Dictionary<string, ExpressionField> CreateScreenedFields(List<ExpressionFieldDescriptor> screened_descriptors)
        {
            var ScreenedFields = new Dictionary<string, ExpressionField>();
            foreach (var screen in screened_descriptors)
            {
                var expression = screen.Expression;
                var derived_exp = new MRGenericExpression(expression);
                ScreenedFields.Add(screen.Name, new ExpressionField(screen.Name, derived_exp));
            }
            return ScreenedFields;
        }

        /// <summary>
        /// Creates a dictionary of field names and sources from given created fields file
        /// </summary>
        public static Dictionary<string, string> ParseCreatedFields(string file_path)
        {
            var created_fields = new Dictionary<string, string>();
            var current_directory = Path.GetDirectoryName(file_path);
            string[] file_content = File.ReadAllLines(file_path).Where(x => !x.StartsWith("#")).ToArray();
            foreach (string line in file_content.Skip(1))
            {
                string[] values = line.Replace("\"", "").Split( new char[] { ',' }, 2);
                // creates absolute file path from given source and saves it if it exists
                var created_filepath = Path.GetFullPath(Path.Combine(current_directory, values[1]));
                if (File.Exists(created_filepath)){
                    values[1] = created_filepath;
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
            // create a tuple of the patient id, numerical values and categorical values
            var candidatevalues = ReadPatientFields(file_path, requiredfields);
            foreach (var cand_line in candidatevalues)
            {
                var candidate = new DataClasses.CandidateClass(cand_line.id, new string[2] { "organ_1", "organ_2" }, cand_line.num_values, cand_line.cat_values);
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
            // create a tuple of the patient id, numerical values and categorical values
            var donorvalues = ReadPatientFields(file_path, requiredfields);
            foreach (var don_line in donorvalues)
            {
                var donor = new DataClasses.DonorClass(don_line.id, "organ_1", don_line.num_values, don_line.cat_values);
                donorlist.Add(donor);
            }
            return donorlist;
        }

        /// <summary>
        /// Creates a tuple of the patient id, numeric values and categorical values 
        /// </summary>
        public static List<(string id, Dictionary<string, double?> num_values, Dictionary<string, string> cat_values)> ReadPatientFields(string file_path
                                                                                                         , List<(string field, HashSet<string> levels)> requiredfields)
        {
            var patientlist = new List<(string, Dictionary<string, double?>, Dictionary<string, string>)>();
            // get all non-comment lines
            string[] pat_file = File.ReadAllLines(file_path).Where(x => !x.StartsWith("#")).ToArray();
            // find the positions of the required fields
            string[] headers = pat_file[0].Replace("\"", "").Split(',');
            var reqfields_and_positions = CreateRequiredFieldsAndPositions(headers, requiredfields);
            int id_position = Array.IndexOf(headers, "cand_id");
            if (id_position == -1)
                id_position = Array.IndexOf(headers, "don_id");
            if (id_position == -1)
                throw new Exception("candidate id must be specified in the input data as 'cand_id' and donor id must be specified in the input data as 'don_id'");
            List<string> required_field_names = requiredfields.Select(x => x.field).ToList();
            // parse the patients
            foreach (string line in pat_file.Skip(1))
            {
                string[] values = line.Replace("\"", "").Split(',');
                string id = values[id_position];
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                foreach (var field in reqfields_and_positions)
                {
                    string file_value = values[field.index].Trim();
                    ParseField(file_value, field, numericfields, categoricalfields, id, required_field_names);
                }
                // add it to the patient list
                patientlist.Add((id, numericfields, categoricalfields));
            }
            return patientlist;
        }

        /// <summary>
        /// Creates a a list of the required fields and their column indices 
        /// </summary>
        public static List<(int index, string field, HashSet<string> levels)> CreateRequiredFieldsAndPositions(string[] values
                                                                                    ,List<(string field, HashSet<string> levels)> requiredfields)
        {
            var reqfields_and_positions = new List<(int, string, HashSet<string>)>();
            // if the id is not found (TODO: add checking for organs too)
            int id = Array.IndexOf(values, "cand_id");
            if (id == -1)
                id = Array.IndexOf(values, "don_id");
            if (id == -1)
            {
                throw new ArgumentException("Error: ID column not found in candidate file");
            }
            // TODO: get a list of indeces of multiple organs needed
            // get only required fields for the file by intersecting its headers with the full requiredfields list and saving its position
            foreach (string field in requiredfields.Select(x => x.field))
            {
                if (values.Contains(field))
                {
                    var field_levels = requiredfields.Find(x => x.field == field).levels;
                    reqfields_and_positions.Add((Array.IndexOf(values, field), field, field_levels));
                }
            }
            return reqfields_and_positions;
        }

        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        public static void ParseField(string file_value
                                      , (int index, string fieldname, HashSet<string> levels) field
                                      , Dictionary<string, double?> numericfields
                                      , Dictionary<string, string> categoricalfields
                                      , string id
                                      , List<string> required_field_names)
        {
            // 0 = numerical, 1 = categorical
            int fieldtype = field.levels.Count;
            // check for null value
            if (file_value == "NULL")
            {
                if (fieldtype == 0)
                {
                    numericfields.Add(field.fieldname, null);
                }
                else
                {
                    categoricalfields.Add(field.fieldname, null);
                }
            }
            else
            {
                if (fieldtype == 0)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + field.fieldname);
                    }
                    numericfields.Add(field.fieldname, numeric_value);
                }
                else
                {
                    if (!field.levels.Contains(file_value) && !required_field_names.Contains(field.levels.ElementAt(0).Trim('[',']')))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + field.fieldname);
                    }
                    categoricalfields.Add(field.fieldname, file_value);
                }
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
