using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.Policy;

namespace MatchRunEngine
{
    /// <summary>
    /// The system to run the Policy and Screens provided the candidate and donor data
    /// </summary>
    public class PolicySystem
    {
        /// <summary>
        /// The Policy to use 
        /// </summary>
        public Policy Policy { get; set; }
        /// <summary>
        /// THe list of Screens to use
        /// </summary>
        public List<ExpressionField> Screens {get; set;}
        /// <summary>
        /// The results of validating the Policy system
        /// </summary>
        public Validation_Results_Output Validation_results { get; set; }
        /// <summary>
        /// The dictionary of RequiredFields for this Policy system
        /// </summary>
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        /// <summary>
        /// The matchrun function to use to run the policy
        /// </summary>
        public MRFunction MRFunction { get; set; }

        /// <summary>
        /// The constructor for the Policy System
        /// </summary>
        /// <param name="policyfile">The location of the policy file to parse</param>
        /// <param name="screenfile">The location of the screen file to parse if it exists</param>
        public PolicySystem(string policyfile, string screenfile = null)
        {
            Policy = DeseralizePolicy(policyfile);
            var screenlist = new List<ExpressionFieldDescriptor>();
            if (!string.IsNullOrWhiteSpace(screenfile))
            {
                screenlist = DeseralizeScreenedInput(screenfile);
            }
            Screens = CreateScreenedFields(screenlist);
            MRFunction = new MRFunction();
        }

        /// <summary>
        /// Function to validate the policy and save the results
        /// </summary>
        /// <param name="screenfile">The location of the screen file since validation needs the descriptors, not fields. maybe change later?</param>
        public void ValidatePolicy(string screenfile)
        {
            var screenlist = new List<ExpressionFieldDescriptor>();
            if (!string.IsNullOrWhiteSpace(screenfile))
            {
                screenlist = DeseralizeScreenedInput(screenfile);
            }
            Validation_results = Validate_Policy_File(Policy, new RequiredFieldHelper().GetValidationFields(Policy, screenlist), screenlist);
        }

        /// <summary>
        /// Function to set the required fields for the policy system
        /// </summary>
        /// <param name="derived_list">The list of derived field descriptors</param>
        /// <param name="tables_list">The list of table descriptors</param>
        /// <param name="outputType">The type of output requested (determines which fields are required)</param>
        /// <param name="token">The cancellationtoken used to stop the function if requested</param>
        public void SetRequiredFields(List<IFieldDescriptor> derived_list, List<ITableDescriptor> tables_list, OutputType outputType, CancellationToken token = default)
        {
            RequiredFields = new RequiredFieldHelper().GetRequiredFields(Policy, derived_list, Screens, tables_list, outputType, token);
        }

        /// <summary>
        /// Function to run the matchrun and return the list of candidates
        /// </summary>
        /// <param name="candidates">List of candidates to use</param>
        /// <param name="donor">The donor to use</param>
        /// <param name="Fields">The dictionary of fields to use</param>
        /// <param name="token">The cancellationtoken used to stop the function if requested<</param>
        /// <returns>The list of sorted candidates with matchrun results</returns>
        public List<Candidate> RunMatchRun(List<Candidate> candidates, Donor donor, Dictionary<string, IField> Fields, CancellationToken token = default)
        {
            return MRFunction.RunMRFunction(Policy, candidates, donor, Fields, Screens, token);
        }
    }
}
