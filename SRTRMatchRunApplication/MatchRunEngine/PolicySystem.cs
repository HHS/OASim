using System;
using System.Collections.Generic;
using System.Text;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.MRFunction;
using System.Threading;
using System.Threading.Tasks;

namespace MatchRunEngine
{
    public class PolicySystem
    {
        public PolicyClass Policy { get; set; }

        public List<ExpressionField> Screens {get; set;}

        public Validation_Results_Output validation_results { get; set; }

        public Dictionary<string, RequiredField> requiredfields { get; set; }

        public Dictionary<string, IField> Fields { get; set; }

        public PolicySystem(PolicyClass policy, List<ExpressionFieldDescriptor> screens)
        {
            Policy = policy;
            Screens = CreateScreenedFields(screens);
            validation_results = Validate_Policy_File(policy, GetValidationFields(policy, screens), screens);
        }

        public void SetRequiredFields(List<IDerivedFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, MRFunction.OutputType outputType, CancellationToken token = default)
        {
            requiredfields = GetRequiredFields(Policy, derived_list, Screens, tables_list, outputType, token);
        }

        public void SetFields(List<string> cand_headers, List<string> don_headers, List<IDerivedFieldDescriptor> derived_list, List<ITableDescriptor> tables)
        {
            Fields = CreateFields(requiredfields, cand_headers, don_headers, derived_list, tables);
        }

        public (List<DataClasses.Candidate> parsed_candidates, HashSet<string> null_cand_ids) RunMatchRun(List<DataClasses.Candidate> candidates, DataClasses.Donor donor, CancellationToken token = default)
        {
            return RunMRFunction(Policy, candidates, donor, Fields, Screens, token);
        }
    }
}
