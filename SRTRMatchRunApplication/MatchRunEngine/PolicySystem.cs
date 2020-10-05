using System.Collections.Generic;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.DescriptorClass;
using System.Threading;

namespace MatchRunEngine
{
    public class PolicySystem
    {
        public PolicyClass Policy { get; set; }

        public List<ExpressionField> Screens {get; set;}

        public Validation_Results_Output validation_results { get; set; }

        public Dictionary<string, RequiredField> requiredfields { get; set; }

        public MRFunction mrFunction { get; set; }

        public PolicySystem(string policyfile, string screenfile = null)
        {
            Policy = DeseralizePolicy(policyfile);
            var screenlist = new List<ExpressionFieldDescriptor>();
            if (!string.IsNullOrWhiteSpace(screenfile))
            {
                screenlist = DeseralizeScreenedInput(screenfile);
            }
            Screens = CreateScreenedFields(screenlist);
            mrFunction = new MRFunction();
        }

        // need screenfile since validation needs the descriptors, not fields. maybe change later?
        public void ValidatePolicy(string screenfile)
        {
            var screenlist = new List<ExpressionFieldDescriptor>();
            if (!string.IsNullOrWhiteSpace(screenfile))
            {
                screenlist = DeseralizeScreenedInput(screenfile);
            }
            validation_results = Validate_Policy_File(Policy, GetValidationFields(Policy, screenlist), screenlist);
        }

        public void SetRequiredFields(List<IDerivedFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, OutputType outputType, CancellationToken token = default)
        {
            requiredfields = GetRequiredFields(Policy, derived_list, Screens, tables_list, outputType, token);
        }

        public (List<DataClasses.Candidate> parsed_candidates, HashSet<string> null_cand_ids) RunMatchRun(List<DataClasses.Candidate> candidates, DataClasses.Donor donor, Dictionary<string, IField> Fields, CancellationToken token = default)
        {
            return mrFunction.RunMRFunction(Policy, candidates, donor, Fields, Screens, token);
        }
    }
}
