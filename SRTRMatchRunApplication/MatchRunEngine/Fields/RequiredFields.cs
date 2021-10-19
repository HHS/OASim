using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;

namespace MatchRunEngine
{
    /// <summary>
    /// The RequiredField class generates the required fields and their levels from the policy files, data and expressions
    /// </summary>
    public class RequiredField
    {
        /// <summary>
        /// The name of the field as defined in the files
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// What type of field it is, such as boolean or numeric
        /// </summary>
        public DataType Type { get; set; }
        /// <summary>
        /// True if user input for categorical field must be found in the policy files
        /// </summary>
        public bool CheckLevels { get; set; } = true;
        /// <summary>
        /// Set of values found for the categorical field in the policy files
        /// </summary>
        public HashSet<string> Levels { get; set; }

        /// <summary>
        /// Constructor for the Required Field 
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="type">The type of the field</param>
        /// <param name="levels">The set of levels for the field found in the data</param>
        public RequiredField(string name, DataType type, HashSet<string> levels)
        {
            Name = name;
            Type = type;
            Levels = levels;
        }

        /// <summary>
        /// Adds the given set of levels to the existing set
        /// </summary>
        /// <param name="levels">The set of levels to add</param>
        public void AddLevels(HashSet<string> levels)
        {
            if (levels != null)
            {
                Levels.UnionWith(levels.Select(x => x.Trim('\'')));
            }
        }

        /// <summary>
        /// Returns a string with the field name, type and if its categorical its levels.
        /// Used to generate the required fields report
        /// </summary>
        /// <param name="source">The source of the field as found by GetFieldSources</param>
        /// <returns>The field information in string format</returns>
        public string ToString(string source)
        {
            if (Type is DataType.categorical)
                return string.Join(',', Name, Type.ToString(), source, "\"" + string.Join(", ", Levels) + "\"", CheckLevels.ToString());
            else
                return string.Join(',', Name, Type.ToString(), source);
        }

        /// <summary>
        /// A cancellation token used to stop upon user request
        /// </summary>
        private static CancellationToken cancelToken;
        /// <summary>
        /// The dictionary of tables that have been parsed and saved to avoid doing it more than once
        /// </summary>
        public static readonly Dictionary<string, Table> loaded_tables = new Dictionary<string, Table>();

        /// <summary>
        /// Returns the dictionary of required fields and levels for the given policy
        /// </summary>
        /// <param name="Policy">The Policy in PolicyClass format</param>
        /// <param name="derived_list">The list of derived field descriptors</param>
        /// <param name="screened_list">The list of screened expression fields </param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <param name="outputType">The output type which specifies which fields are required</param>
        /// <param name="token">The cancellationtoken passed in from the user or default</param>
        /// <returns>The dictionary of required fields</returns>
        public static Dictionary<string, RequiredField> GetRequiredFields(PolicyClass Policy
                                                                        , List<IFieldDescriptor> derived_list
                                                                        , List<ExpressionField> screened_list
                                                                        , List<ITableDescriptor> tables_list
                                                                        , MRFunction.OutputType outputType
                                                                        , CancellationToken token = default)
        {
            cancelToken = token;
            var requiredfields = new Dictionary<string, RequiredField>();
            // add all the fields and levels used in the policy
            AddPolicyRequiredFields(Policy, requiredfields);
            // add all the fields and levels used in screened fields
            AddScreenedRequiredFields(screened_list, requiredfields);
            // add all the fields and levels used in derived fields
            AddDerivedFields(derived_list, tables_list, requiredfields, true);
            // parse other derived fields if needed
            if (outputType is MRFunction.OutputType.derivedfields || outputType is MRFunction.OutputType.allfields)
                AddDerivedFields(derived_list, tables_list, requiredfields, false);

            // add candid and donid as required fields that don't need validation and clear its levels
            AddRequiredFields(requiredfields, candid, DataType.categorical, (false, null));
            AddRequiredFields(requiredfields, donid, DataType.categorical, (false, null));
            requiredfields[candid].Levels.Clear();
            requiredfields[donid].Levels.Clear();

            return requiredfields;
        }

        /// <summary>
        /// Returns the dictionary of required fields needed to validate the policy
        /// </summary>
        /// <param name="Policy">The policy to be validated</param>
        /// <param name="screened_list">The list of screened fields used with the policy</param>
        /// <returns>The dictionary of fields required for the policy</returns>
        public static Dictionary<string, RequiredField> GetValidationFields(PolicyClass Policy, List<ExpressionFieldDescriptor> screened_list)
        {
            var requiredfields = new Dictionary<string, RequiredField>();
            // add all the fields and levels used in the policy
            AddPolicyRequiredFields(Policy, requiredfields);
            // add all the fields and levels used in screened fields when specifictier is true
            var screens = CreateScreenedFields(screened_list.Where(item => item.SpecificTier).ToList());
            AddScreenedRequiredFields(screens, requiredfields);

            return requiredfields;
        }

        /// <summary>
        /// Adds all the fields in the policy file that are required to run the policy to the dictionary
        /// </summary>
        /// <param name="Policy">The policy to check for fields</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        private static void AddPolicyRequiredFields(PolicyClass Policy, Dictionary<string, RequiredField> requiredfields)
        {
            // parse each Rule in the Policy
            foreach (var Rule in Policy.RuleList)
            {
                // parse the fields in donorfilter
                AddExpressionFields(Rule.DonorFilter, requiredfields);
                // parse the Tier list
                foreach (var Tier in Rule.TierList)
                {
                    // parse the fields in the candidatefilter
                    AddExpressionFields(Tier.CandidateFilter, requiredfields);
                    // parse the SortNumber field
                    foreach (var Sort in Tier.SortFields)
                    {
                        // parse the SortNumber numeric fields and add them to the required field list
                        foreach (var field in Sort.SortNumber.FieldRefs.Keys)
                        {
                            if (Sort.SortNumber.FieldRefs[field] == DataType.datetime)
                                AddRequiredFields(requiredfields, field, DataType.datetime, (false, null));
                            else 
                                AddRequiredFields(requiredfields, field, DataType.numeric, (false, null));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Adds all the fields in the screened file that are required to run the policy to the dictionary
        /// </summary>
        /// <param name="screened_list">The list of expression fields used for screening</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        private static void AddScreenedRequiredFields(List<ExpressionField> screened_list, Dictionary<string, RequiredField> requiredfields)
        {
            foreach (var field in screened_list)
            {
                AddExpressionFields(field.Expression, requiredfields);
            }
        }

        /// <summary>
        /// Adds the fields in derived fields to the dictionary. Use the flag to only add fields required in policy
        /// </summary>
        /// <param name="derived_list">The list of derived field descriptors</param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        /// <param name="reqfields">True to only add fields required in polciy, False to add all fields</param>
        private static void AddDerivedFields(List<IFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, Dictionary<string, RequiredField> requiredfields, bool reqfields)
        {
            HashSet<string> FieldNames = new HashSet<string>();
            HashSet<string> addedfields = new HashSet<string>();
            HashSet<string> remainder;

            if (reqfields)
                remainder = derived_list.Where(x => requiredfields.Select(y => y.Key).Contains(x.Name)).Select(x => x.Name).ToHashSet();
            else
                remainder = derived_list.Select(x => x.Name).ToHashSet();

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    var field = derived_list.Find(x => x.Name == fieldname);
                    // Expression field
                    if (field is ExpressionFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(ParseExpressionField(field, requiredfields)).ToHashSet();                        
                    }
                    // Aggregate field
                    else if (field is AggrFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(ParseAggregateField(field, requiredfields)).ToHashSet();
                    }
                    // Column field
                    else if (field is LookupFieldDescriptor)
                    {
                        var tabledesc = tables_list.Find(x => x.Name == (field as LookupFieldDescriptor).Table);
                        var columnname = (field as LookupFieldDescriptor).Column;
                        FieldNames = FieldNames.Concat(AddTableFields(tabledesc, requiredfields, false, columnname)).ToHashSet();
                    }
                    // List field
                    else if (field is LookupMultipleFieldDescriptor)
                    {
                        var tabledesc = tables_list.Find(x => x.Name == (field as LookupMultipleFieldDescriptor).Table);
                        var columnname = (field as LookupMultipleFieldDescriptor).Column;
                        FieldNames = FieldNames.Concat(AddTableFields(tabledesc, requiredfields, true, columnname)).ToHashSet();
                    }
                    // HLA field
                    else if (field is HLACheckFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(AddHLATables(field as HLACheckFieldDescriptor, tables_list, requiredfields)).ToHashSet();
                    }
                }
                addedfields = addedfields.Concat(remainder).ToHashSet();
                remainder = FieldNames.Except(addedfields).Intersect(derived_list.Select(x => x.Name)).ToHashSet();
            }
        }

        /// <summary>
        /// Parses the expression field to get all the fields it's using
        /// </summary>
        /// <param name="field">The field descriptor to convert into an expresion and parse</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        /// <returns>The list of fields found in the expression</returns>
        private static List<string> ParseExpressionField(IFieldDescriptor field, Dictionary<string, RequiredField> requiredfields)
        {
            MRExpression MRExpr;
            DataType type;

            var expression = (field as ExpressionFieldDescriptor).Expression;

            if (requiredfields.ContainsKey(field.Name))
                type = requiredfields[field.Name].Type;
            else
            {
                if (MRExpression.ReturnType(expression) == null)
                    throw new Exception("type could not be determined for expression: " + expression);
                type = MRExpression.ReturnType(expression).GetValueOrDefault();
                requiredfields.Add(field.Name, new RequiredField(field.Name, type, new HashSet<string>()));
            }

            if (type is DataType.numeric)
                MRExpr = new MRNumericExpression(expression);
            else if (type is DataType.categorical)
                MRExpr = new MRCategoricalExpression(expression);
            else if (type is DataType.collection)
                MRExpr = new MRCollectionExpression(expression);
            else if (type is DataType.datetime)
                MRExpr = new MRDatetimeExpression(expression);
            else
                MRExpr = new MRBooleanExpression(expression);

            if (MRExpr.FieldRefs.Keys.Contains(field.Name))
                throw new Exception(string.Format("Expression error: Field '{0}' cannot reference itself in '{1}'", field.Name, expression));

            AddExpressionFields(MRExpr, requiredfields);

            return MRExpr.FieldRefs.Keys.ToList();
        }

        /// <summary>
        /// Parse the aggregate field to get all the fields it's using
        /// </summary>
        /// <param name="field">The field descriptor to convert into an expression and parse</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        /// <returns>The list of fields found in the expression</returns>
        private static List<string> ParseAggregateField(IFieldDescriptor field, Dictionary<string, RequiredField> requiredfields)
        {
            var expression = (field as AggrFieldDescriptor).Expression;
            var where = (field as AggrFieldDescriptor).Where;

            var MRExpr = new MRNumericExpression(expression);
            var WhereExpr = new MRBooleanExpression(where);

            if (!requiredfields.ContainsKey(field.Name))
                requiredfields.Add(field.Name, new RequiredField(field.Name, DataType.numeric, new HashSet<string>()));

            if (MRExpr.FieldRefs.Keys.Contains(field.Name))
                throw new Exception(string.Format("Expression error: Field '{0}' cannot reference itself in '{1}'", field.Name, expression));
            if (WhereExpr.FieldRefs.Keys.Contains(field.Name))
                throw new Exception(string.Format("Expression error: Field '{0}' cannot reference itself in '{1}'", field.Name, where));

            AddExpressionFields(MRExpr, requiredfields);
            AddExpressionFields(WhereExpr, requiredfields);

            return MRExpr.FieldRefs.Keys.Concat(WhereExpr.FieldRefs.Keys).ToList();
        }

        /// <summary>
        /// Parse the HLA tables to get all the fields they're using
        /// </summary>
        /// <param name="hlafield">The field descriptor for the HLA field</param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <param name="requiredfields">The dictionary of required fields to add to/param>
        /// <returns>The list of unique fields found in the three tables</returns>
        private static List<string> AddHLATables(HLACheckFieldDescriptor hlafield
                                        , List<ITableDescriptor> tables_list
                                        , Dictionary<string, RequiredField> requiredfields)
        {
            List<string> FieldNames = null;

            var tabledesc = tables_list.Find(x => x.Name == hlafield.Table1);
            FieldNames = AddTableFields(tabledesc, requiredfields, false);

            tabledesc = tables_list.Find(x => x.Name == hlafield.Table2);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields, false));

            tabledesc = tables_list.Find(x => x.Name == hlafield.Table3);
            FieldNames.AddRange(AddTableFields(tabledesc, requiredfields, false));

            var uniquefields = FieldNames.GroupBy(x => x).Where(x => x.Count() == 1).Select(x => x.First()).ToList();
            FieldNames = FieldNames.Except(uniquefields).ToList();
            foreach (var field in FieldNames)
            {
                requiredfields.Remove(field);
            }

            return uniquefields;
        }

        /// <summary>
        /// Parse the given table to get all the fields it's using
        /// </summary>
        /// <param name="tabledesc">The descriptor for the table to parse</param>
        /// <param name="requiredfields">The dictionary of required fields to add to</param>
        /// <param name="is_multiple_lookup">Flag for if the field is multiple lookup or not, used to create table</param>
        /// <param name="column">The column to use as a key for the table, null if doesn't apply</param>
        /// <returns>The list of fields found in the given table</returns>
        private static List<string> AddTableFields(ITableDescriptor tabledesc
                                          , Dictionary<string, RequiredField> requiredfields
                                          , bool is_multiple_lookup
                                          , string column = null)
        {
            var FieldNames = new List<string>();
            var table_dictionary = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            IEnumerable<string> distinctrow = null;
            if (!loaded_tables.TryGetValue(tabledesc.Name, out Table table))
            {
                table = Table.BuildTableFromDescriptor(tabledesc, is_multiple_lookup, column, cancelToken);
                loaded_tables.Add(table.Name, table);
            }
            FieldNames = table.Values.Columns.Cast<DataColumn>().Where(x => x.ColumnName != column).Select(y => y.ColumnName).ToList();
            foreach (var table_field in FieldNames)
            {
                var columnindex = table.Values.Columns.IndexOf(table_field);
                var columntype = table.Values.Columns[columnindex].DataType;
                if (columntype == typeof(string))
                {
                    distinctrow = table.Values.AsEnumerable().Select(row => row.Field<string>(table_field)).Distinct();
                    var table_levels = new HashSet<string>(distinctrow);
                    table_dictionary.Add(table_field, (true, table_levels));
                }
                AddRequiredFields(requiredfields, table_field, DataType.categorical, table_dictionary[table_field]);
            }
            return FieldNames;
        }

        /// <summary>
        /// Adds the fields found in the expression to the dictionary
        /// </summary>
        /// <param name="expression">The expression to parse</param>
        /// <param name="requiredfields">The dictionary of requiredfields to add to</param>
        public static void AddExpressionFields(MRExpression expression, Dictionary<string, RequiredField> requiredfields)
        {
            foreach (var field in expression.FieldRefs)
            {
                if (field.Value is DataType.numeric)
                    AddRequiredFields(requiredfields, field.Key, DataType.numeric, (false, null));
                else if (field.Value is DataType.categorical)
                    AddRequiredFields(requiredfields, field.Key, DataType.categorical, expression.CategoricalPairs[field.Key]);
                else if (field.Value is DataType.collection)
                    AddRequiredFields(requiredfields, field.Key, DataType.collection, (false, null));
                else if (field.Value is DataType.datetime)
                    AddRequiredFields(requiredfields, field.Key, DataType.datetime, (false, null));
                else
                    AddRequiredFields(requiredfields, field.Key, DataType.boolean, (false, null));

            }
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) ito the required field list.
        /// Creates new requiredifield if it doesnt exist yet, if it does it only adds the levels 
        /// </summary>
        /// <param name="requiredfields">The dictionary of requiredfields to add to</param>
        /// <param name="fieldname">The name of the field to add</param>
        /// <param name="type">The type of the field to add</param>
        /// <param name="levelset">The validation flag and levels of the field to add</param>
        public static void AddRequiredFields(Dictionary<string, RequiredField> requiredfields
                                              , string fieldname
                                              , DataType type
                                              , (bool needs_validation, HashSet<string> levels) levelset)
        {
            // if it's a new field, add to required fields
            if (!requiredfields.ContainsKey(fieldname))
                requiredfields.Add(fieldname, new RequiredField(fieldname, type, new HashSet<string>()));

            // if it's a categorical field and needs validation, add levels
            if (type == DataType.categorical)
            {
                if (!levelset.needs_validation)
                    requiredfields[fieldname].CheckLevels = false;

                requiredfields[fieldname].AddLevels(levelset.levels);
            }

        }

        /// <summary>
        /// Writes the required field information to the given output directory
        /// </summary>
        /// <param name="reqfields">The dictionry of required fields to write out</param>
        /// <param name="fieldsource">The dictionary of field sources used to identify the field source</param>
        /// <param name="file">The path of the output file</param>
        public static void WriteRequiredFields(Dictionary<string, RequiredField> reqfields, Dictionary<string, string> fieldsource, string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var field_output = new List<string>();
            string headers = "name, type, source, levels, levelcheck";
            field_output.Add(headers);

            foreach (var field in reqfields.Values)
                field_output.Add(field.ToString(fieldsource[field.Name]));

            File.WriteAllLines(file, field_output);
        }
    }
}