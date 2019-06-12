using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public class Field
    {
        public enum EvalTypeEnum { cand_numeric, cand_categorical, don_numeric, don_categorical, derived, table };

        public string FieldName { get; set; }
        public EvalTypeEnum? EvalType { get; set; }
        public MRGenericExpression Expression { get; set; }

        public Field(string name
                    , EvalTypeEnum? type = null
                    , MRGenericExpression exp = null)
        {
            FieldName = name;
            EvalType = type;
            Expression = exp;
        }
    }

    public class DataClasses
    {
        public class DonorClass
        {
            public string id { get; set; }
            public string organType { get; set; }
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }

            public DonorClass(string id
                              , string organType
                              , Dictionary<string, double?> NumericValues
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
            public Dictionary<string, double?> NumericValues { get; set; }
            public Dictionary<string, string> CategoricalValues { get; set; }
           
            public CandidateClass(string id
                                  ,string[] organsNeeded
                                  ,Dictionary<string, double?> NumericValues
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
