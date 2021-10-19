using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using static MatchRunEngine.RequiredField;
using System.IO;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    public class FieldHelper
    {
        /// <summary>
        /// Checks that the given candidate and donor headers have all the required fields,
        /// and returns a list of missing fields if there are any
        /// </summary>
        public static (bool valid,List<string> missingfields) ValidateFields(List<string> candidate_headers
                                                                            , List<string> donor_headers
                                                                            , Dictionary<string, RequiredField> requiredfields
                                                                            , List<IFieldDescriptor> derivedfieldlist)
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
                                                              , List<IFieldDescriptor> derived_list)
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
                                                              , List<IFieldDescriptor> derived_list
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
                        var tabledesc = table_list.Find(x => x.Name == fieldoftype.Table);
                        loaded_tables.TryGetValue(tabledesc.Name, out Table saved_table);
                        Fields.Add(field.Name, new LookupField(fieldoftype.Name, fieldoftype.Column, saved_table));
                    }
                    else if (field is LookupMultipleFieldDescriptor)
                    {
                        var fieldoftype = (field as LookupMultipleFieldDescriptor);
                        var tabledesc = table_list.Find(x => x.Name == fieldoftype.Table) as ITableDescriptor;
                        loaded_tables.TryGetValue(tabledesc.Name, out Table saved_table);
                        Fields.Add(field.Name, new LookupMultipleField(fieldoftype.Name, fieldoftype.Column, saved_table, fieldoftype.Where));
                    }
                    else if (field is AggrFieldDescriptor)
                    {
                        var fieldoftype = (field as AggrFieldDescriptor);
                        Fields.Add(field.Name, new AggrField(fieldoftype.Name, fieldoftype.Type, fieldoftype.From, fieldoftype.Where, fieldoftype.Expression));
                    }
                    else if (field is HLACheckFieldDescriptor)
                    {
                        var fieldoftype = field as HLACheckFieldDescriptor;
                        var tabledesc1 = table_list.Find(x => x.Name == fieldoftype.Table1);
                        if (tabledesc1 == null)
                        {
                            throw new Exception("table not defined: " + fieldoftype.Table1);
                        }
                        loaded_tables.TryGetValue(tabledesc1.Name, out Table table1);
                        var tabledesc2 = table_list.Find(x => x.Name == fieldoftype.Table2);
                        if (tabledesc2 == null)
                        {
                            throw new Exception("table not defined: " + fieldoftype.Table2);
                        }
                        loaded_tables.TryGetValue(tabledesc2.Name, out Table table2);
                        var tabledesc3 = table_list.Find(x => x.Name == fieldoftype.Table3);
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

        public static List<IFieldDescriptor> DeseralizeDerivedInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .WithTagMapping("!lookup", typeof(LookupFieldDescriptor))
                .WithTagMapping("!lookup_multiple", typeof(LookupMultipleFieldDescriptor))
                .WithTagMapping("!aggr", typeof(AggrFieldDescriptor))
                .WithTagMapping("!hlacheck", typeof(HLACheckFieldDescriptor))
                .Build();
            var fields = derived_deserializer.Deserialize<List<IFieldDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<IFieldDescriptor>();
            return fields;
        }

        public static List<ExpressionFieldDescriptor> DeseralizeScreenedInput(string input)
        {
            var derived_input = new StreamReader(input);
            var derived_deserializer = new DeserializerBuilder()
                .WithTagMapping("!expr", typeof(ExpressionFieldDescriptor))
                .Build();
            var fields = derived_deserializer.Deserialize<List<ExpressionFieldDescriptor>>(derived_input);
            derived_input.Close();
            // create empty list if nothing is deserialized
            if (fields == null)
                fields = new List<ExpressionFieldDescriptor>();
            return fields;
        }
    }
}
