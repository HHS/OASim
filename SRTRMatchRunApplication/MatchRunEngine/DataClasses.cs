using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class Field
    {
        public enum FieldSourceEnum { candidate, donor, both };
        public enum FieldTypeEnum { boolean, numeric, categorical };
        public enum EvalMethodEnum { direct, derived, table };

        public string FieldName { get; set; }
        public FieldSourceEnum FieldSource { get; set; }
        public FieldTypeEnum FieldType { get; set; }
        public MRGenericExpression Expression { get; set; }
        public EvalMethodEnum EvalMethod { get; set; }

        public Field(string name
                    , FieldSourceEnum source = FieldSourceEnum.both
                    , FieldTypeEnum type = FieldTypeEnum.boolean
                    , MRGenericExpression exp = null
                    , EvalMethodEnum method = EvalMethodEnum.derived)
        {
            FieldName = name;
            FieldSource = source;
            FieldType = type;
            Expression = exp;
            EvalMethod = method;
        }
    }

    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double> NumericValues
                              , Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organType = organType;
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }
          
        }

        public class CandidateClass
        {
            public string id { get; set; }
            public List<string> organsNeeded = new List<string>();
            public Dictionary<string, double> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
           
            public CandidateClass(string id
                                  ,string[] organsNeeded
                                  ,Dictionary<string, double> NumericValues
                                  ,Dictionary<string, string> CategoricalValues)
            {
                this.id = id;
                this.organsNeeded.AddRange(organsNeeded);
                this.NumericValues = NumericValues;
                this.CategoricalValues = CategoricalValues;
            }

        }

    }
}
