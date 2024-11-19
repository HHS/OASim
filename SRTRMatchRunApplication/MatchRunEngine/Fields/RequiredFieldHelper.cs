using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.TableCache;
using static MatchRunEngine.DataHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// The RequiredFieldHelper creates the dictionary of required fields by parsing the fields and expressions used in the policy
    /// </summary>
    public class RequiredFieldHelper 
    { 
        /// <summary>
        /// A cancellation token used to stop upon user request
        /// </summary>
        private static CancellationToken _cancelToken;
        /// <summary>
        /// The dictionary of required fields to return, used internally to update it
        /// </summary>
        private readonly Dictionary<string, RequiredField> _requiredfields;

        /// <summary>
        /// Empty constuctor for RequiredFieldHelper that creates a new dictionary of required fields
        /// </summary>
        public RequiredFieldHelper(CancellationToken token = default)
        {
            _requiredfields = new Dictionary<string, RequiredField>();
            _cancelToken = token;
        }

        /// <summary>
        /// The constructor for RequiredFieldHelper that uses the passed in dictionary
        /// </summary>
        public RequiredFieldHelper(Dictionary<string, RequiredField> requiredfields, CancellationToken token = default)
        {
            _requiredfields = requiredfields;
            _cancelToken = token;
        }

        /// <summary>
        /// Returns the dictionary of required fields and levels for the given policy
        /// </summary>
        /// <param name="PolicySystem">The PolicySystem to use</param>
        /// <param name="derived_list">The list of derived field descriptors</param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <param name="outputType">The output type which specifies which fields are required</param>
        /// <param name="token">The cancellationtoken passed in from the user or default</param>
        /// <returns>The dictionary of required fields</returns>
        public Dictionary<string, RequiredField> GetRequiredFields(PolicySystem PolicySystem, List<IFieldDescriptor> derived_list, List<ITableDescriptor> tables_list)
        {
            // add all the fields and levels used in the policy
            AddPolicyRequiredFields(PolicySystem.Policy);
            // add all the fields and levels used in screened fields
            AddScreenedRequiredFields(PolicySystem.Screens);
            // add all the fields and levels used in derived fields
            AddDerivedFields(derived_list, tables_list);

            // if candid or donid are required fields, don't check their levels so all ids arent required
            if (_requiredfields.ContainsKey(candid)) _requiredfields[candid].CheckLevels = false;
            if (_requiredfields.ContainsKey(donid)) _requiredfields[donid].CheckLevels = false;

            return _requiredfields;
        }

        /// <summary>
        /// Returns the dictionary of required fields needed to validate the policy
        /// </summary>
        /// <param name="Policy">The policy to be validated</param>
        /// <param name="screened_list">The list of screened fields used with the policy</param>
        /// <returns>The dictionary of fields required for the policy</returns>
        public Dictionary<string, RequiredField> GetValidationFields(Policy Policy, List<ExpressionFieldDescriptor> screened_list)
        {
            // add all the fields and levels used in the policy
            AddPolicyRequiredFields(Policy);
            // add all the fields and levels used in screened fields when specifictier is true
            var screens = CreateScreenedFields(screened_list.Where(item => item.SpecificTier).ToList());
            AddScreenedRequiredFields(screens);

            return _requiredfields;
        }

        /// <summary>
        /// Adds all the fields in the policy file that are required to run the policy to the dictionary
        /// </summary>
        /// <param name="Policy">The policy to check for fields</param>
        public void AddPolicyRequiredFields(Policy Policy)
        {
            // parse each Rule in the Policy
            foreach (var Rule in Policy.RuleList)
            {
                // parse the fields in donorfilter
                AddExpressionFields(Rule.DonorFilter);
                // parse the Tier list
                foreach (var Tier in Rule.TierList)
                {
                    // parse the fields in the candidatefilter
                    AddExpressionFields(Tier.CandidateFilter);
                    // parse the SortNumber field
                    foreach (var Sort in Tier.SortFields)
                    {
                        // parse the SortNumber numeric fields and add them to the required field list
                        foreach (var field in Sort.SortNumber.FieldRefs.Keys)
                        {
                            if (Sort.SortNumber.FieldRefs[field] == DataType.datetime)
                                AddRequiredFields(field, DataType.datetime, (false, null));
                            else 
                                AddRequiredFields(field, DataType.numeric, (false, null));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Adds all the fields in the screened file that are required to run the policy to the dictionary
        /// </summary>
        /// <param name="screened_list">The list of expression fields used for screening</param>
        public void AddScreenedRequiredFields(List<ExpressionField> screened_list)
        {
            foreach (var field in screened_list)
            {
                AddExpressionFields(field.Expression);
            }
        }

        /// <summary>
        /// Adds the fields in derived fields to the dictionary. Use the flag to only add fields required in policy
        /// </summary>
        /// <param name="derived_list">The list of derived field descriptors</param>
        /// <param name="tables_list">The list of table descriptors</param>
        public void AddDerivedFields(List<IFieldDescriptor> derived_list, List<ITableDescriptor> tables_list)
        {
            HashSet<string> FieldNames = new HashSet<string>();
            HashSet<string> addedfields = new HashSet<string>();
            HashSet<string> remainder;

            remainder = derived_list.Where(x => _requiredfields.Select(y => y.Key).Contains(x.Name)).Select(x => x.Name).ToHashSet();

            while (remainder.Any())
            {
                foreach (string fieldname in remainder)
                {
                    var field = derived_list.Find(x => x.Name == fieldname);
                    // Expression field
                    if (field is ExpressionFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(ParseExpressionField(field)).ToHashSet();                        
                    }
                    // Aggregate field
                    else if (field is AggrFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(ParseAggregateField(field)).ToHashSet();
                    }
                    // Column field
                    else if (field is LookupFieldDescriptor)
                    {
                        var tabledesc = tables_list.Find(x => x.Name == (field as LookupFieldDescriptor).Table) 
                            ?? throw new Exception($"Table {(field as LookupFieldDescriptor).Table} not found in the list of table descriptors");
                        var columnname = (field as LookupFieldDescriptor).Column;
                        FieldNames = FieldNames.Concat(AddTableFields(tabledesc, false, columnname)).ToHashSet();
                    }
                    // List field
                    else if (field is LookupMultipleFieldDescriptor)
                    {
                        var tabledesc = tables_list.Find(x => x.Name == (field as LookupMultipleFieldDescriptor).Table)
                             ?? throw new Exception($"Table {(field as LookupFieldDescriptor).Table} not found in the list of table descriptors");
                        var columnname = (field as LookupMultipleFieldDescriptor).Column;
                        FieldNames = FieldNames.Concat(AddTableFields(tabledesc, true, columnname)).ToHashSet();
                    }
                    // HLA field
                    else if (field is HLACheckFieldDescriptor)
                    {
                        FieldNames = FieldNames.Concat(AddHLATables(field as HLACheckFieldDescriptor, tables_list)).ToHashSet();
                    }
                    // InSet field
                    else if (field is InSetFieldDescriptor)
                    {
                        FieldNames.Add((field as InSetFieldDescriptor).Key);
                        FieldNames.Add((field as InSetFieldDescriptor).Set);
                    }
                    // BoolArray field
                    else if (field is BoolArrayDescriptor)
                    {
                        // create the data and save it in the tablecache
                        var fieldasdescriptor = (field as BoolArrayDescriptor);
                        //if (tables_list.Contains(x => x.Name == fieldasdescriptor.CandTable))
                        var candtable = tables_list.Find(x => x.Name == fieldasdescriptor.CandTable) as FileTableDescriptor
                            ?? throw new Exception($"Table {fieldasdescriptor.CandTable} not found in the list of table descriptors");
                        var dontable = tables_list.Find(x => x.Name == fieldasdescriptor.DonTable) as FileTableDescriptor
                            ?? throw new Exception($"Table {fieldasdescriptor.DonTable} not found in the list of table descriptors");
                        var matchtable = tables_list.Find(x => x.Name == fieldasdescriptor.MatchTable) as FileTableDescriptor
                            ?? throw new Exception($"Table {fieldasdescriptor.MatchTable} not found in the list of table descriptors");

                        var (donindex, candindex, match) = BoolArrayField.CreateData(dontable, candtable, matchtable, _cancelToken);
                        if (!id_tables.ContainsKey(candtable.Name)) id_tables.Add(candtable.Name, candindex);
                        if (!id_tables.ContainsKey(dontable.Name)) id_tables.Add(dontable.Name, donindex);
                        if (!match_tables.ContainsKey(matchtable.Name)) match_tables.Add(matchtable.Name, match);

                        // check for fields when it's not relying on cand and don ids
                        continue;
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
        /// <returns>The list of fields found in the expression</returns>
        private List<string> ParseExpressionField(IFieldDescriptor field)
        {
            MRExpression MRExpr;
            DataType type;

            var expression = (field as ExpressionFieldDescriptor).Expression ?? throw new ArgumentException("Error: Null expression", field.Name);

            if (_requiredfields.ContainsKey(field.Name))
                type = _requiredfields[field.Name].Type;
            else
            {
                if (MRExpression.ReturnType(expression) == null) 
                    throw new Exception($"Field {field.Name} could not be determined the type for expression {expression}");
                type = MRExpression.ReturnType(expression).GetValueOrDefault();
                _requiredfields.Add(field.Name, new RequiredField(field.Name, type, new HashSet<string>()));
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
                throw new Exception($"Field {field.Name} cannot reference itself in {expression}");

            AddExpressionFields(MRExpr);

            return MRExpr.FieldRefs.Keys.ToList();
        }

        /// <summary>
        /// Parse the aggregate field to get all the fields it's using
        /// </summary>
        /// <param name="field">The field descriptor to convert into an expression and parse</param>
        /// <returns>The list of fields found in the expression</returns>
        private List<string> ParseAggregateField(IFieldDescriptor field)
        {
            var fielddesciptor = (field as AggrFieldDescriptor);
            var expression = fielddesciptor.Expression ?? throw new ArgumentException("Error: Null expression", field.Name);
            var where = fielddesciptor.Where ?? throw new ArgumentException("Error: Null where expression", field.Name);

            MRExpression MRExpr;
            var WhereExpr = new MRBooleanExpression(where);

            if (fielddesciptor.Type == AggrType.count || fielddesciptor.Type == AggrType.distinct)
            {
                MRExpr = new MRCategoricalExpression(expression);
            }
            else
                MRExpr = new MRNumericExpression(expression);

            if (!_requiredfields.ContainsKey(field.Name))
                _requiredfields.Add(field.Name, new RequiredField(field.Name, DataType.numeric, new HashSet<string>()));

            if (MRExpr.FieldRefs.Keys.Contains(field.Name))
                throw new Exception($"Field {field.Name} cannot reference itself in {expression}");
            if (WhereExpr.FieldRefs.Keys.Contains(field.Name))
                throw new Exception($"Field {field.Name} cannot reference itself in {where}");

            AddExpressionFields(MRExpr);
            AddExpressionFields(WhereExpr);

            return MRExpr.FieldRefs.Keys.Concat(WhereExpr.FieldRefs.Keys).ToList();
        }

        /// <summary>
        /// Parse the HLA tables to get all the fields they're using
        /// </summary>
        /// <param name="hlafield">The field descriptor for the HLA field</param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <returns>The list of unique fields found in the three tables</returns>
        private List<string> AddHLATables(HLACheckFieldDescriptor hlafield, List<ITableDescriptor> tables_list)
        {
            List<string> FieldNames = null;

            var tabledesc1 = tables_list.Find(x => x.Name == hlafield.Table1)
                ?? throw new Exception($"Table {hlafield.Table1} not found in the list of table descriptors");
            var tabledesc2 = tables_list.Find(x => x.Name == hlafield.Table2)
                ?? throw new Exception($"Table {hlafield.Table2} not found in the list of table descriptors");
            var tabledesc3 = tables_list.Find(x => x.Name == hlafield.Table3)
                ?? throw new Exception($"Table {hlafield.Table3} not found in the list of table descriptors");

            FieldNames = AddTableFields(tabledesc1, false);
            FieldNames.AddRange(AddTableFields(tabledesc2, false));
            FieldNames.AddRange(AddTableFields(tabledesc3, false));

            var uniquefields = FieldNames.GroupBy(x => x).Where(x => x.Count() == 1).Select(x => x.First()).ToList();
            FieldNames = FieldNames.Except(uniquefields).ToList();
            foreach (var field in FieldNames)
            {
                _requiredfields.Remove(field);
            }

            return uniquefields;
        }

        /// <summary>
        /// Parse the given table to get all the fields it's using
        /// </summary>
        /// <param name="tabledesc">The descriptor for the table to parse</param>
        /// <param name="is_multiple_lookup">Flag for if the field is multiple lookup or not, used to create table</param>
        /// <param name="column">The column to use as a key for the table, null if doesn't apply</param>
        /// <returns>The list of fields found in the given table</returns>
        private List<string> AddTableFields(ITableDescriptor tabledesc, bool is_multiple_lookup, string column = null)
        {
            var table_dictionary = new Dictionary<string, (bool needs_validation, HashSet<string> levels)>();
            IEnumerable<string> distinctrow = null;
            if (!loaded_tables.TryGetValue(tabledesc.Name, out DataTable table))
            {
                table = BuildTableFromDescriptor(tabledesc, _cancelToken);
                loaded_tables.Add(tabledesc.Name, table);
            }
            var FieldNames = table.Columns.Cast<DataColumn>().Where(x => x.ColumnName != column).Select(y => y.ColumnName).ToList();
            foreach (var table_field in FieldNames)
            {
                var columnindex = table.Columns.IndexOf(table_field);
                var columntype = table.Columns[columnindex].DataType;
                if (columntype == typeof(string))
                {
                    distinctrow = table.AsEnumerable().Select(row => row.Field<string>(table_field)).Distinct();
                    var table_levels = new HashSet<string>(distinctrow);
                    table_dictionary.Add(table_field, (true, table_levels));
                }
                AddRequiredFields(table_field, DataType.categorical, table_dictionary[table_field]);
            }
            return FieldNames;
        }

        /// <summary>
        /// Adds the fields found in the expression to the dictionary
        /// </summary>
        /// <param name="expression">The expression to parse</param>
        public void AddExpressionFields(MRExpression expression)
        {
            foreach (var field in expression.FieldRefs)
            {
                if (field.Value is DataType.numeric)
                    AddRequiredFields(field.Key, DataType.numeric, (false, null));
                else if (field.Value is DataType.categorical)
                    AddRequiredFields(field.Key, DataType.categorical, expression.CategoricalPairs[field.Key]);
                else if (field.Value is DataType.collection)
                    AddRequiredFields(field.Key, DataType.collection, (false, null));
                else if (field.Value is DataType.datetime)
                    AddRequiredFields(field.Key, DataType.datetime, (false, null));
                else
                    AddRequiredFields(field.Key, DataType.boolean, (false, null));

            }
        }

        /// <summary>
        /// Adds the field and its levels (if its a categorical) ito the required field list.
        /// Creates new requiredifield if it doesnt exist yet, if it does it only adds the levels 
        /// </summary>
        /// <param name="fieldname">The name of the field to add</param>
        /// <param name="type">The type of the field to add</param>
        /// <param name="levelset">The validation flag and levels of the field to add</param>
        public void AddRequiredFields(string fieldname, DataType type, (bool needs_validation, HashSet<string> levels) levelset)
        {
            // if it's a new field, add to required fields
            if (!_requiredfields.ContainsKey(fieldname))
                _requiredfields.Add(fieldname, new RequiredField(fieldname, type, new HashSet<string>()));

            // if it's a categorical field and needs validation, add levels
            if (type == DataType.categorical)
            {
                if (!levelset.needs_validation)
                    _requiredfields[fieldname].CheckLevels = false;

                _requiredfields[fieldname].AddLevels(levelset.levels);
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
            string headers = "name,type,source,levels,levelcheck";
            field_output.Add(headers);

            foreach (var field in reqfields.Values)
                field_output.Add(field.ToString(fieldsource[field.Name]));

            File.WriteAllLines(file, field_output);
        }
    }
}