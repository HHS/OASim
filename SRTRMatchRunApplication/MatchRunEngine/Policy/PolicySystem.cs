using System.Collections.Generic;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.Policy;
using System.Linq;
using System;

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
        /// The constructor for the Policy System with one or no screen files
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
        /// The constructor for the Policy System with any number of screen files
        /// </summary>
        /// <param name="policyfile">The location of the policy file to parse</param>
        /// <param name="screenfiles">The array of locations of the screen files to parse</param>
        public PolicySystem(string policyfile, string[] screenfiles)
        {
            Policy = DeseralizePolicy(policyfile);
            var screenlist = new List<ExpressionFieldDescriptor>();
            foreach (var screen in screenfiles)
            {
                if (!string.IsNullOrWhiteSpace(screen))
                {
                    screenlist.AddRange(DeseralizeScreenedInput(screen));
                }
            }
            // check that theyre all unique
            var screened_repeats = screenlist.GroupBy(x => x.Name).Where(g => g.Count() > 1);
            if (screened_repeats.Any())
            {
                throw new Exception($"Error: Screened Fields must be unique. The following fields are repeated: " + Environment.NewLine + string.Join(',', screened_repeats.Select(x => x.Key)));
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

        /// <summary>
        /// Function to validate the policy and save the results
        /// </summary>
        /// <param name="screenfiles">The screen file array since validation needs the descriptors, not fields. maybe change later?</param>
        public void ValidatePolicy(string[] screenfiles)
        {
            var screenlist = new List<ExpressionFieldDescriptor>();
            foreach (var screen in screenfiles)
            {
                if (!string.IsNullOrWhiteSpace(screen))
                {
                    screenlist.AddRange(DeseralizeScreenedInput(screen));
                }
            }
            Validation_results = Validate_Policy_File(Policy, new RequiredFieldHelper().GetValidationFields(Policy, screenlist), screenlist);
        }
    }
}
