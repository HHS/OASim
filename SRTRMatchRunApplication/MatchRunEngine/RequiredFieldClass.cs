using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;

namespace MatchRunEngine
{

    public class RequiredField
    {
        public DataType Type { get; set; }
        /// <summary>
        /// True if user input for categorical field must be found in the policy files
        /// </summary>
        public bool checkLevels { get; set; } = true;
        public string Name { get; set; }
        /// <summary>
        /// Set of values found for the categorical field in the policy files
        /// </summary>
        public HashSet<string> Levels { get; set; }
        public RequiredField(string name, DataType type, HashSet<string> levels)
        {
            Name = name;
            Type = type;
            Levels = levels;
        }

        public void AddLevels(HashSet<string> levels)
        {
            if (levels != null)
            {
                Levels.UnionWith(levels.Select(x => x.Trim('\'')));
            }
        }

        public string ToString(string source)
        {
            if (Type is DataType.categorical)
                return string.Join(',', Name, Type.ToString(), source, "\"" + string.Join(", ", Levels) + "\"", checkLevels.ToString());
            else
                return string.Join(',', Name, Type.ToString(), source);
        }

        private static CancellationToken cancelToken;
        public static readonly Dictionary<string, Table> loaded_tables = new Dictionary<string, Table>();

        /// <summary>
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        public static Dictionary<string, RequiredField> GetRequiredFields(PolicyClass Policy
                                                                        , List<IDerivedFieldDescriptor> derived_list
                                                                        , List<ExpressionFieldDescriptor> screened_list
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
            AddRequiredFields(requiredfields, DataClasses.candid, DataType.categorical, (false, null));
            AddRequiredFields(requiredfields, DataClasses.donid, DataType.categorical, (false, null));
            requiredfields[DataClasses.candid].Levels.Clear();
            requiredfields[DataClasses.donid].Levels.Clear();

            return requiredfields;
        }

        /// <summary>
        /// Returns the list of required fields and levels needed to validate the policy
        /// </summary>
        public static Dictionary<string, RequiredField> GetValidationFields(PolicyClass Policy, List<ExpressionFieldDescriptor> screened_list)
        {
            var requiredfields = new Dictionary<string, RequiredField>();
            // add all the fields and levels used in the policy
            AddPolicyRequiredFields(Policy, requiredfields);
            // add all the fields and levels used in screened fields when specifictier is true
            AddScreenedRequiredFields(screened_list.Where(item => item.SpecificTier).ToList(), requiredfields);

            return requiredfields;
        }

        /// <summary>
        /// Adds all the fields in the policy file that are required to run the policy
        /// </summary>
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
                        foreach (var numericfield in Sort.SortNumber.FieldRefs.Keys)
                        {
                            AddRequiredFields(requiredfields, numericfield, DataType.numeric, (false, null));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Adds all the fields in the screened file that are required to run the policy
        /// </summary>
        private static void AddScreenedRequiredFields(List<ExpressionFieldDescriptor> screened_list, Dictionary<string, RequiredField> requiredfields)
        {
            foreach (var field in screened_list)
            {
                var screened_expression = new MRBooleanExpression(field.Expression);
                AddExpressionFields(screened_expression, requiredfields);
            }
        }

        /// <summary>
        /// Adds all the fields in derived fields. Use flag to only get fields required in policy
        /// </summary>
        private static void AddDerivedFields(List<IDerivedFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, Dictionary<string, RequiredField> requiredfields, bool reqfields)
        {
            List<string> FieldNames = null;
            List<string> innerleftover = new List<string>();
            List<string> cleared_fields = new List<string>();
            var table_dictionary = new Dictionary<string, HashSet<string>>();
            // parse required derived fields to get all the fields they require
            List<string> remainder;
            if (reqfields)
                remainder = derived_list.Where(x => requiredfields.Select(y => y.Key).Contains(x.Name)).Select(x => x.Name).ToList();
            else
                remainder = derived_list.Select(x => x.Name).ToList();

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    var field = derived_list.Find(x => x.Name == fieldname);
                    // Expression field
                    if (field is ExpressionFieldDescriptor)
                    {
                        var expression = (field as ExpressionFieldDescriptor).Expression;
                        MRExpression MRExpr;
                        DataType type;
                        if (requiredfields.ContainsKey(field.Name))
                            type = requiredfields[field.Name].Type;
                        else
                        {
                            type = MRExpression.ReturnType(expression);
                            requiredfields.Add(field.Name, new RequiredField(field.Name, type, new HashSet<string>()));
                        }

                        if (type is DataType.numeric)
                            MRExpr = new MRNumericExpression(expression);
                        else if (type is DataType.categorical)
                            MRExpr = new MRCategoricalExpression(expression);
                        else
                            MRExpr = new MRBooleanExpression(expression);
                        FieldNames = MRExpr.FieldRefs.Keys.ToList();
                        AddExpressionFields(MRExpr, requiredfields);
                    }
                    // Aggr field
                    else if (field is AggrFieldDescriptor)
                    {
                        var expression = (field as AggrFieldDescriptor).Expression;
                        MRExpression MRExpr;
                        DataType type;
                        if (requiredfields.ContainsKey(field.Name))
                            type = requiredfields[field.Name].Type;
                        else
                        {
                            type = MRExpression.ReturnType(expression);
                            requiredfields.Add(field.Name, new RequiredField(field.Name, type, new HashSet<string>()));
                        }

                        if (type is DataType.numeric)
                            MRExpr = new MRNumericExpression(expression);
                        else if (type is DataType.categorical)
                            MRExpr = new MRCategoricalExpression(expression);
                        else
                            MRExpr = new MRBooleanExpression(expression);
                        FieldNames = MRExpr.FieldRefs.Keys.ToList();
                        AddExpressionFields(MRExpr, requiredfields);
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

        private static List<string> AddHLATables(HLACheckFieldDescriptor hlafield
                                        , List<ITableDescriptor> tables_list
                                        , Dictionary<string, RequiredField> requiredfields)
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
            foreach (var field in FieldNames)
            {
                requiredfields.Remove(field);
            }

            return uniquefields;
        }

        private static List<string> AddTableFields(ITableDescriptor tabledesc
                                          , Dictionary<string, RequiredField> requiredfields
                                          , string column = null)
        {
            var FieldNames = new List<string>();
            var table_dictionary = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            IEnumerable<string> distinctrow = null;
            if (!loaded_tables.TryGetValue(tabledesc.Name, out Table table))
            {
                table = Table.BuildTableFromDescriptor(tabledesc, column, cancelToken);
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
                    table_dictionary.Add(table_field, (true, table_levels));
                }
                AddRequiredFields(requiredfields, table_field, DataType.categorical, table_dictionary[table_field]);
            }
            return FieldNames;
        }

        private static void AddExpressionFields(MRExpression expression, Dictionary<string, RequiredField> requiredfields)
        {
            foreach (var field in expression.FieldRefs)
            {
                if (field.Value is DataType.numeric)
                    AddRequiredFields(requiredfields, field.Key, DataType.numeric, (false, null));
                else if (field.Value is DataType.categorical)
                    AddRequiredFields(requiredfields, field.Key, DataType.categorical, expression.CategoricalPairs[field.Key]);
                else
                    AddRequiredFields(requiredfields, field.Key, DataType.boolean, (false, null));

            }
        }


        /// <summary>
        /// Adds the field and its levels (if its a categorical) to the required field list
        /// </summary>
        private static void AddRequiredFields(Dictionary<string, RequiredField> requiredfields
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
                    requiredfields[fieldname].checkLevels = false;

                requiredfields[fieldname].AddLevels(levelset.levels);
            }

        }

        /// <summary>
        /// Writes the required field information to the given output directory
        /// </summary>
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
