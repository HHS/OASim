using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using System.Data;
using System.Threading.Tasks;
using System.Threading;

namespace MatchRunEngine
{
    public class FieldReader
    {
        private static readonly string donid = "don_id";
        private static readonly string candid = "cand_id";
        public static readonly Dictionary<string, Table> loaded_tables = new Dictionary<string, Table>();
        private static CancellationToken cancelToken;

        /// <summary>
        /// Checks that the given candidate and donor headers have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        public static (bool valid,List<string> missingfields) ValidateFields(List<string> candidate_headers
                                                                            , List<string> donor_headers
                                                                            , Dictionary<string, HashSet<string>> requiredfields
                                                                            , List<IDerivedFieldDescriptor> derivedfieldlist)
        {
            // create a list of headers from both cand and donor
            var headerfields = candidate_headers.Concat(donor_headers).ToList();
            var derivednames = derivedfieldlist.Select(x => x.Name);
            var requiredheaderfields = requiredfields.Select(x => x.Key).Except(derivednames).ToList();
            var missingfields = requiredheaderfields.Except(headerfields).ToList();
            // if there is at least one missing field, return false
            if (missingfields.Count > 0)
            {
                return ValueTuple.Create(false, missingfields);
            }
            return ValueTuple.Create(true, missingfields);
        }

        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        ///<param name="Policy"></param>
        public static Dictionary<string, HashSet<string>> GetRequiredFields(PolicyClass Policy
                                                                        , List<IDerivedFieldDescriptor> derived_list
                                                                        , List<ExpressionFieldDescriptor> screened_list
                                                                        , List<ITableDescriptor> tables_list
                                                                        , CancellationToken token = default)
        {
            cancelToken = token;
            var requiredfields = new Dictionary<string, HashSet<string>>();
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
                                                    , Dictionary<string, HashSet<string>> requiredfields)
        {
            List<string> FieldNames = null;
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            // parse required derived fields to get all the fields they require
            var remainder = derived_list.Where(x => requiredfields.Select(y => y.Key)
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
                        var tabledesc = GetTableDescriptor((field as LookupFieldDescriptor).Table, tables_list);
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
                                        , Dictionary<string, HashSet<string>> requiredfields)
        {
            List<string> FieldNames = null;

            var tabledesc = GetTableDescriptor(hlafield.Table1, tables_list);
            FieldNames = AddTableFields(tabledesc, requiredfields);

            tabledesc = GetTableDescriptor(hlafield.Table2, tables_list);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields));

            tabledesc = GetTableDescriptor(hlafield.Table3, tables_list);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields));

            var uniquefields = FieldNames.GroupBy(x => x).Where(x => x.Count() == 1).Select(x => x.First()).ToList();
            FieldNames = FieldNames.Except(uniquefields).ToList();
            foreach (var field in FieldNames)
            {
                requiredfields.Remove(field);
            }

            return uniquefields;
        }

        public static List<string> AddTableFields(ITableDescriptor tabledesc
                                          , Dictionary<string, HashSet<string>> requiredfields
                                          , string column = null)
        {
            var FieldNames = new List<string>();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            IEnumerable<string> distinctrow = null;
            if (!loaded_tables.TryGetValue(tabledesc.Name, out Table table))
            {
                table = Table.BuildTableFromDescriptor(tabledesc, column, cancelToken);
                loaded_tables.Add(table.Name, table);
            }
            FieldNames = table.Values.Columns.Cast<DataColumn>().Where(x => x.ColumnName != column).Select(x => x.ColumnName).ToList();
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

        private static ITableDescriptor GetTableDescriptor(string table, List<ITableDescriptor> tables_list)
        {
            var tabledesc = tables_list.Find(x => x.Name == table);
            if (tabledesc == null)
                throw new Exception(string.Format("Table {0} not found", table));
            else
                return tabledesc;
              
        }

        /// <summary>
        /// Adds all the fields in the screened file that are required to run the policy
        /// </summary>
        public static void AddScreenedRequiredFields(List<ExpressionFieldDescriptor> screened_list, Dictionary<string, HashSet<string>> requiredfields)
        {
            foreach (var field in screened_list)
            {
                var screened_expression = new MRGenericExpression(field.Expression);
                foreach (var inner_field in screened_expression.FieldNames)
                {
                    AddRequiredFields(requiredfields, inner_field, screened_expression.CategoricalPairs);
                }
            }
        }

        /// <summary>
        /// Adds all the fields in the policy file that are required to run the policy
        /// </summary>
        public static void AddPolicyRequiredFields(PolicyClass Policy, Dictionary<string, HashSet<string>> requiredfields)
        {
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
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) to the required field list
        /// </summary>
        public static void AddRequiredFields(Dictionary<string, HashSet<string>> requiredfields
                                              , string fieldname
                                              , Dictionary<string, HashSet<string>> categoricalfields)
        {
            // if it's a new field, add to required fields
            if (!requiredfields.ContainsKey(fieldname))
            {
                requiredfields.Add(fieldname, new HashSet<string>());
            }
            // if it's a categorical field, also add levels
            if (categoricalfields != null && categoricalfields.ContainsKey(fieldname))
            {
                if (categoricalfields.TryGetValue(fieldname, out var currentvalues))
                {
                    requiredfields[fieldname].UnionWith(currentvalues.Select(x => x.Trim('\'')));
                }
            }
        }

        /// <summary>
        /// Creates a list of Fields for all the fields required to run the policy
        /// </summary>
        public static Dictionary<string, IField> CreateFields(Dictionary<string, HashSet<string>> requiredfields
                                                              , List<string> cand_headers
                                                              , List<string> don_headers
                                                              , List<IDerivedFieldDescriptor> derived_list
                                                              , List<ITableDescriptor> table_list)
        {
            var Fields = new Dictionary<string, IField>();
            // check that each required field is unique
            var AllFields = derived_list.Select(x => x.Name).Concat(cand_headers).Concat(don_headers);
            var repeatfields = AllFields.GroupBy(x => x).Where(x => x.Count() > 1).SelectMany(x => x);
            var reqduplicates = requiredfields.Select(x => x.Key).Intersect(repeatfields).ToList();
            if (reqduplicates.Count > 0)
            {
                var issue = Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, reqduplicates);
                throw new Exception("Error: duplicate required fields found: " + issue);
            }

            foreach (var req_field in requiredfields)
            {
                // check if it is a derived field
                var field = derived_list.Find(x => x.Name == req_field.Key);
                if (field != null)
                {
                    if (field is ExpressionFieldDescriptor)
                    {
                        var expression = (field as ExpressionFieldDescriptor).Expression;
                        Fields.Add(field.Name, new ExpressionField(field.Name, expression));
                    }
                    else if (field is LookupFieldDescriptor)
                    {
                        var fieldoftype = (field as LookupFieldDescriptor);
                        var tabledesc = table_list.Find(x => x.Name == fieldoftype.Table) as ITableDescriptor;
                        loaded_tables.TryGetValue(tabledesc.Name, out Table saved_table);
                        Fields.Add(field.Name, new LookupField(fieldoftype.Name, fieldoftype.Column, saved_table));
                    }
                    else if (field is AggrFieldDescriptor)
                    {
                        var fieldoftype = (field as AggrFieldDescriptor);
                        Fields.Add(field.Name, new AggrField(fieldoftype.Name, fieldoftype.Type, fieldoftype.Expression));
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
                        Fields.Add(field.Name, new HLACheckField(fieldoftype.Name, fieldoftype.Type, table1.Values, table2.Values, table3.Values));
                    }
                }
                else
                {
                    InputField.InputType type;
                    // candidate categorical
                    if (cand_headers.Contains(req_field.Key) && req_field.Value.Count > 0)
                        type = InputField.InputType.cand_categorical;
                    // candidate numeric
                    else if (cand_headers.Contains(req_field.Key) && req_field.Value.Count == 0)
                        type = InputField.InputType.cand_numeric;
                    // donor categorical
                    else if (don_headers.Contains(req_field.Key) && req_field.Value.Count > 0)
                        type = InputField.InputType.don_categorical;
                    // donor numeric
                    else if (don_headers.Contains(req_field.Key) && req_field.Value.Count == 0)
                        type = InputField.InputType.don_numeric;
                    else
                        throw new Exception("Invalid type of required input field: " + req_field.Key);

                    Fields.Add(req_field.Key, new InputField(req_field.Key, type));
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
                ScreenedFields.Add(screen.Name, new ExpressionField(screen.Name, expression));
            }
            return ScreenedFields;
        }

        /// <summary>
        /// Creates a list of candidate objects with required fields from given input file
        /// </summary>
        public static List<DataClasses.CandidateClass> ParseCandidateTable(Table table, Dictionary<string, HashSet<string>> requiredfields)
        {
            var candidatelist = new List<DataClasses.CandidateClass>();
            if (!table.Values.Columns.Contains(candid))
            {
                throw new Exception("candidate id must be specified in the input data as 'cand_id'");
            }
            var reqtable = CreateRequiredDataTable(candid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][candid].ToString().Trim();

                ParsePatientRow(candid, patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields);
                var candidate = new DataClasses.CandidateClass(patid, new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields);
                candidatelist.Add(candidate);
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a list of donor objects with required fields from given input file
        /// </summary>
        public static List<DataClasses.DonorClass> ParseDonorTable(Table table, Dictionary<string, HashSet<string>> requiredfields)
        {
            var donorlist = new List<DataClasses.DonorClass>();
            if (!table.Values.Columns.Contains(donid))
            {
                throw new Exception("donor id must be specified in the input data as 'don_id'");
            }
            var reqtable = CreateRequiredDataTable(donid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][donid].ToString().Trim();

                ParsePatientRow(donid, patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields);
                var donor = new DataClasses.DonorClass(patid, "organ_1", numericfields, categoricalfields);
                donorlist.Add(donor);
            }
            return donorlist;
        }

        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        private static void ParsePatientRow(string idcol
                                            , string patid
                                            , DataTable table
                                            , int rowindex
                                            , Dictionary<string, HashSet<string>> requiredfields
                                            , Dictionary<string, double?> numericfields
                                            , Dictionary<string, string> categoricalfields)
        {
            foreach (DataColumn col in table.Columns)
            {
                if (col.ColumnName == idcol) continue;
                var origval = table.Rows[rowindex][col.ColumnName];
                var value = origval.ToString().Trim();
                if (value == "") value = "NULL";
                // convert bools to numericals for now 
                if (value == "True") value = "1";
                else if (value == "False") value = "0";
                ParseField(value, col.ColumnName, requiredfields, numericfields, categoricalfields, patid);
            }
        }

        /// <summary>
        /// Returns a DataTable with only the required columns and the index as the primary key
        /// </summary>
        public static DataTable CreateRequiredDataTable(string index, Table table, Dictionary<string, HashSet<string>> requiredfields)
        {
            var reqid = new Dictionary<string, HashSet<string>>(requiredfields);
            if (!reqid.ContainsKey(index))
            {
                reqid.Add(index, new HashSet<string>());
            }
            var headers = Table.ReturnTableColumns(table);
            var removecolumns = headers.Except(reqid.Select(x => x.Key));
            foreach (var col in removecolumns)
            {
                table.Values.Columns.Remove(col);
            }
            table.Values.PrimaryKey = new DataColumn[] { table.Values.Columns[index] };
            return table.Values;
        }

        /// <summary>
        /// Verifies that the field value is correct and adds it to the dictionary 
        /// </summary>
        public static void ParseField(string file_value
                                      , string fieldname
                                      , Dictionary<string, HashSet<string>> requiredfields
                                      , Dictionary<string, double?> numericfields
                                      , Dictionary<string, string> categoricalfields
                                      , string id)
        {
            var field = requiredfields[fieldname];
            // 0 = numerical, 1 = categorical
            int fieldtype = field.Count;
            // check for null value
            if (file_value == "NULL")
            {
                if (fieldtype == 0)
                {
                    numericfields.Add(fieldname, null);
                }
                else
                {
                    categoricalfields.Add(fieldname, null);
                }
            }
            else
            {
                if (fieldtype == 0)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + fieldname);
                    }
                    numericfields.Add(fieldname, numeric_value);
                }
                else
                {
                    if (!field.Contains(file_value) && !requiredfields.ContainsKey(field.ElementAt(0).Trim('[',']')))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + fieldname);
                    }
                    categoricalfields.Add(fieldname, file_value);
                }
            }
        }
    }
}
