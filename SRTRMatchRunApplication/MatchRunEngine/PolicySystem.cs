using System;
using System.Collections.Generic;
using System.Text;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using System.Threading;

namespace MatchRunEngine
{
    public class PolicySystem
    {
        public PolicyClass Policy { get; set; }

        public List<ExpressionField> Screens {get; set;}

        public Validation_Results_Output validation_results { get; set; }

        public Dictionary<string, RequiredField> requiredfields { get; set; }

        public Dictionary<string, IField> Fields { get; set; }

        public List<Table> Tables { get; set; }  

        public PolicySystem(PolicyClass policy, List<ExpressionFieldDescriptor> screens)
        {
            Policy = policy;
            Screens = CreateScreenedFields(screens);
            validation_results = Validate_Policy_File(policy, GetValidationFields(policy, screens), screens);
        }

        public void GenerateRequiredFields(List<IDerivedFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, MRFunction.OutputType outputType, CancellationToken token = default)
        {
            requiredfields = GetRequiredFields(Policy, derived_list, Screens, tables_list, outputType, token);
        }
    }
}
