using System.Collections.Generic;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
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
    }
}
