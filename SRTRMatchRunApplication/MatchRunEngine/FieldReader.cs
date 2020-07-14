using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.Table;

namespace MatchRunEngine
{
    public class FieldReader
    {
        /// <summary>
        /// Checks that the given candidate and donor headers have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        public static (bool valid,List<string> missingfields) ValidateFields(List<string> candidate_headers
                                                                            , List<string> donor_headers
                                                                            , Dictionary<string, RequiredField> requiredfields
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

        public static Dictionary<string, string> GetFieldSources(Dictionary<string, RequiredField> requiredfields
                                                              , List<string> cand_headers
                                                              , List<string> don_headers
                                                              , List<IDerivedFieldDescriptor> derived_list)
        {
            var Fields = new Dictionary<string, string>();
            string source;
            foreach (var field in requiredfields.Values)
            {
                if (cand_headers.Contains(field.Name))
                    source = InputSource.candidate.ToString();
                else if (don_headers.Contains(field.Name))
                    source = InputSource.donor.ToString();
                else if (derived_list.Select(x => x.Name).Contains(field.Name))
                    source = "derived";
                else
                    source = "MISSING";

                Fields.Add(field.Name, source);
            }

            return Fields;
        }
                
        /// <summary>
        /// Creates a list of Fields for all the fields required to run the policy
        /// </summary>
        public static Dictionary<string, IField> CreateFields(Dictionary<string, RequiredField> requiredfields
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

            foreach (var req_field in requiredfields.Values)
            {
                // check if it is a derived field
                var field = derived_list.Find(x => x.Name == req_field.Name);
                if (field != null)
                {
                    if (field is ExpressionFieldDescriptor)
                    {
                        var expression = (field as ExpressionFieldDescriptor).Expression;
                        Fields.Add(field.Name, new ExpressionField(field.Name, expression, req_field.Type));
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
                    InputSource source = default;
                    if (cand_headers.Contains(req_field.Name))
                        source = InputSource.candidate;
                    else if (don_headers.Contains(req_field.Name))
                        source = InputSource.donor;
                    else
                        throw new Exception("Invalid type of required input field" + req_field.Name);

                    Fields.Add(req_field.Name, new InputField(req_field.Name, source, req_field.Type));
                }                
            }
            return Fields;
        }

        public static List<ExpressionField> CreateScreenedFields(List<ExpressionFieldDescriptor> screened_descriptors)
        {
            var ScreenedFields = new List<ExpressionField>();
            foreach (var screen in screened_descriptors)
            {
                var expression = screen.Expression;
                ScreenedFields.Add(new ExpressionField(screen.Name, expression, DataType.boolean));
            }
            return ScreenedFields;
        }

        /// <summary>
        /// Creates a list of candidate objects with required fields from given table. Use allfields flag to save the original fields
        /// </summary>
        public static List<DataClasses.Candidate> ParseCandidateTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<DataClasses.Candidate>();
            if (!table.Values.Columns.Contains(DataClasses.candid))
            {
                throw new Exception(string.Format("candidate id must be specified in the input data as {0}", DataClasses.candid));
            }
            var reqtable = CreateRequiredDataTable(DataClasses.candid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var booleanvalues = new Dictionary<string, bool>();
                var origfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][DataClasses.candid].ToString().Trim();

                ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);
                var candidate = new DataClasses.Candidate(patid, new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields, booleanvalues, origfields);
                candidatelist.Add(candidate);
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a list of candidate objects with required fields from given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        public static List<DataClasses.Candidate> ParseCandidateTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var candidatelist = new List<DataClasses.Candidate>();
            if (!ReturnTableColumns(tables).Contains(DataClasses.candid))
            {
                throw new Exception(string.Format("candidate id must be specified in the input data as {0}", DataClasses.candid));
            }
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                var reqtable = CreateRequiredDataTable(DataClasses.candid, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][DataClasses.candid].ToString().Trim();

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);

                    if (!candidatelist.Exists(x => x.id == patid))
                    {
                        var candidate = new DataClasses.Candidate(patid, new string[2] { "organ_1", "organ_2" }, numericfields, categoricalfields, booleanvalues, origfields);
                        candidatelist.Add(candidate);
                    }
                    else
                    {
                        var candidate = candidatelist.Where(x => x.id == patid).FirstOrDefault();
                        candidate.BooleanValues.Concat(booleanvalues);
                        candidate.CategoricalValues.Concat(categoricalfields);
                        candidate.NumericValues.Concat(numericfields);
                        candidate.OriginalFields.Concat(origfields);
                    }
                }
            }
            return candidatelist;
        }

        /// <summary>
        /// Creates a list of donor objects with required fields from given input file. Use allfields flag to save the original fields
        /// </summary>
        public static List<DataClasses.Donor> ParseDonorTable(Table table, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<DataClasses.Donor>();
            if (!table.Values.Columns.Contains(DataClasses.donid))
            {
                throw new Exception(string.Format("donor id must be specified in the input data as {0}", DataClasses.donid));
            }
            var reqtable = CreateRequiredDataTable(DataClasses.donid, table, requiredfields);
            foreach (DataRow row in reqtable.Rows)
            {
                var numericfields = new Dictionary<string, double?>();
                var categoricalfields = new Dictionary<string, string>();
                var booleanvalues = new Dictionary<string, bool>();
                var origfields = new Dictionary<string, string>();
                var rowindex = reqtable.Rows.IndexOf(row);
                var patid = reqtable.Rows[rowindex][DataClasses.donid].ToString().Trim();

                ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);
                var donor = new DataClasses.Donor(patid, "organ_1", numericfields, categoricalfields, booleanvalues, origfields);
                donorlist.Add(donor);
            }
            return donorlist;
        }

        /// <summary>
        /// Creates a list of donor objects with required fields from given list of static tables. Use allfields flag to save the original fields
        /// </summary>
        public static List<DataClasses.Donor> ParseDonorTables(List<Table> tables, Dictionary<string, RequiredField> requiredfields, bool allfields = false)
        {
            var donorlist = new List<DataClasses.Donor>();
            if (!ReturnTableColumns(tables).Contains(DataClasses.donid))
            {
                throw new Exception(string.Format("donor id must be specified in the input data as {0}", DataClasses.donid));
            }
            foreach (var table in tables.Where(x => x.Type == tabletype.stable))
            {
                var reqtable = CreateRequiredDataTable(DataClasses.donid, table, requiredfields);
                foreach (DataRow row in reqtable.Rows)
                {
                    var numericfields = new Dictionary<string, double?>();
                    var categoricalfields = new Dictionary<string, string>();
                    var booleanvalues = new Dictionary<string, bool>();
                    var origfields = new Dictionary<string, string>();
                    var rowindex = reqtable.Rows.IndexOf(row);
                    var patid = reqtable.Rows[rowindex][DataClasses.donid].ToString().Trim();

                    ParsePatientRow(patid, reqtable, rowindex, requiredfields, numericfields, categoricalfields, booleanvalues, origfields, allfields);

                    if (!donorlist.Exists(x => x.id == patid))
                    {
                        var donor = new DataClasses.Donor(patid, "organ_1", numericfields, categoricalfields, booleanvalues, origfields);
                        donorlist.Add(donor);
                    }
                    else
                    {
                        var donor = donorlist.Where(x => x.id == patid).FirstOrDefault();
                        donor.BooleanValues.Concat(booleanvalues);
                        donor.CategoricalValues.Concat(categoricalfields);
                        donor.NumericValues.Concat(numericfields);
                        donor.OriginalFields.Concat(origfields);
                    }
                }
            }
            return donorlist;
        }

        /// <summary>
        /// Parses a given row and fills in numeric and required field dictionaries
        /// </summary>
        private static void ParsePatientRow(string patid
                                            , DataTable table
                                            , int rowindex
                                            , Dictionary<string, RequiredField> requiredfields
                                            , Dictionary<string, double?> numericfields
                                            , Dictionary<string, string> categoricalfields
                                            , Dictionary<string, bool> booleanfields
                                            , Dictionary<string, string> origfields
                                            ,bool allfields)
        {
            foreach (DataColumn col in table.Columns)
            {
                var origval = table.Rows[rowindex][col.ColumnName];
                var value = origval.ToString().Trim();
                if (allfields)
                    origfields.Add(col.ColumnName, value);
                if (value == "") value = "NULL";
                ParseField(value, col.ColumnName, requiredfields, numericfields, categoricalfields, booleanfields, patid);
            }
        }

        /// <summary>
        /// Returns a DataTable with only the required columns and the index as the primary key
        /// </summary>
        private static DataTable CreateRequiredDataTable(string index, Table table, Dictionary<string, RequiredField> requiredfields)
        {
            var reqid = new Dictionary<string, RequiredField>(requiredfields);
            if (!reqid.ContainsKey(index))
            {
                reqid.Add(index, new RequiredField(index, DataType.categorical, new HashSet<string>()));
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
        private static void ParseField(string file_value
                                      , string fieldname
                                      , Dictionary<string, RequiredField> requiredfields
                                      , Dictionary<string, double?> numericfields
                                      , Dictionary<string, string> categoricalfields
                                      , Dictionary<string, bool> booleanfields
                                      , string id)
        {
            var field = requiredfields[fieldname];
            // check for null value
            if (file_value == "NULL")
            {
                if (field.Type == DataType.numeric)
                {
                    numericfields.Add(fieldname, null);
                }
                else if (field.Type == DataType.categorical)
                {
                    categoricalfields.Add(fieldname, null);
                }
                else
                {
                    booleanfields.Add(fieldname, false);
                }
            }
            else
            {
                if (field.Type == DataType.numeric)
                {
                    // try parsing the value as a double and exit with an error message if it fails
                    if (!double.TryParse(file_value, out double numeric_value) && !DateTime.TryParse(file_value, out DateTime dt))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has an uparsable value of " + file_value + " for " + fieldname);
                    }
                    numericfields.Add(fieldname, numeric_value);
                }
                else if (field.Type == DataType.categorical)
                {
                    if (field.checkLevels && !field.Levels.Contains(file_value))
                    {
                        throw new ArgumentException("Error: Candidate with ID " + id + " has a value not found in the policy file " + file_value + " for " + fieldname);
                    }
                    categoricalfields.Add(fieldname, file_value);
                }
                else
                {
                    var boolval = file_value.ToLower() switch
                    {
                        "1" => true,
                        "0" => false,
                        "t" => true,
                        "f" => false,
                        _ => Convert.ToBoolean(file_value),
                    };
                    booleanfields.Add(fieldname, boolval);
                }
            }
        }
    }
}
