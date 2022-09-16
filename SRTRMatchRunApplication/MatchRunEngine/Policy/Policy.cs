using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores the policy rules
    /// </summary>
    public class Policy
    {
        /// <summary>
        /// The name of the policy
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The list of rules
        /// </summary>
        public List<Rule> RuleList { get; set; }

        /// <summary>
        /// Constructor to create a policy from the given name and list of rules
        /// </summary>
        /// <param name="policyname">The name of the policy</param>
        /// <param name="rules">The list of rules</param>
        public Policy(string policyname, List<Rule> rules)
        {
            Name = policyname;
            RuleList = new List<Rule>();
            RuleList.AddRange(rules);
        }

        /// <summary>
        /// Empty constructor for the policy
        /// </summary>
        public Policy() { }

        /// <summary>
        /// Reads in the policy file, in .yml format, and creates a policy object directly from the file using YamlDotNet's Deserializer
        /// </summary>
        /// <param name="policy_path">The path of the policy file</param>
        /// <returns>The created Policy</returns>
        public static Policy DeseralizePolicy(string policy_path)
        {
            var input = new StreamReader(policy_path);
            var deserializer = new Deserializer();
            Policy Policy;
            try
            {
                Policy = deserializer.Deserialize<Policy>(input);
            }
            catch(System.Exception e) 
            {
                throw new System.Exception(e + "\n\nError found in policy file " + policy_path);
            }
            input.Close();

            // convert expressions to string and save them 
            foreach (var Rule in Policy.RuleList)
            {
                Rule.DonorFilterText = Rule.DonorFilter.ParserExpression.ParsedExpression.ToString();
                foreach (var Tier in Rule.TierList)
                {
                    Tier.CandidateFilterText = Tier.CandidateFilter.ParserExpression.ParsedExpression.ToString();
                    foreach (var Sort in Tier.SortFields)
                    {
                        Sort.SortNumberText = Sort.SortNumber.ParserExpression.ParsedExpression.ToString();
                    }
                }
            }
            return Policy;
        }
    }


    /// <summary>
    /// Stores a single rule object, associated with a certain policy object (<see cref="Policy"/>)
    /// </summary>
    public class Rule
    {
        /// <summary>
        /// The name of the rule
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        ///  The expression that defines when this rule is to be implemented based on donor characteristics
        /// </summary>
        public MRBooleanExpression DonorFilter { get; set; }
        /// <summary>
        /// The string representation of the DonorFilter
        /// </summary>
        public string DonorFilterText { get; set; }
        /// <summary>
        /// The list of tiers (<see cref="TierClass"/>) that define how the organ is to be allocated to all candidates
        /// </summary>
        public List<Tier> TierList { get; set; }

        /// <summary>
        /// Constructor for the Rule
        /// </summary>
        /// <param name="rulename">The name of the rule</param>
        /// <param name="filter">The string to create the DonorFilter from</param>
        /// <param name="tiers">The list of tiers for the rule</param>
        public Rule(string rulename, string filter, List<Tier> tiers)
        {
            Name = rulename;
            DonorFilterText = filter;
            DonorFilter = new MRBooleanExpression(filter);
            TierList = new List<Tier>();
            TierList.AddRange(tiers);
        }

        /// <summary>
        /// Empty constructor for the Rule
        /// </summary>
        public Rule() { }

        /// <summary>
        /// Function to get the list of filters from each tier of the rule
        /// </summary>
        /// <returns>The list of filters from the rule</returns>
        public List<MRBooleanExpression> GetFilters()
        {
            List<MRBooleanExpression> filters = new List<MRBooleanExpression>();

            foreach (Tier tier in TierList)
            {
                filters.Add(tier.CandidateFilter);
            }

            return filters;
        }
    }

    /// <summary>
    ///  Stores a single tier object, associated with a certain rule object (which is associated with a certain policy object) (<see cref="Rule"/>)
    /// </summary>
    public class Tier
    {
        /// <summary>
        /// The candidate filter for this tier
        /// </summary>
        public MRBooleanExpression CandidateFilter { get; set; }
        /// <summary>
        /// The string representation of the candidate filter
        /// </summary>
        public string CandidateFilterText { get; set; }
        /// <summary>
        /// The list of sort fields that apply to this tier
        /// </summary>
        public List<Sort> SortFields { get; set; }

        /// <summary>
        /// Constructor for the Tier
        /// </summary>
        /// <param name="filter">The string to create the candidate filter from</param>
        /// <param name="fields">The list of sort fields for the tier</param>
        public Tier(string filter, List<Sort> fields)
        {
            CandidateFilterText = filter;
            CandidateFilter = new MRBooleanExpression(filter);
            SortFields = new List<Sort>();
            SortFields.AddRange(fields);
        }

        /// <summary>
        /// Empty constructor for the Tier
        /// </summary>
        public Tier() { }
    }

    /// <summary>
    /// Stores a single sort object which is associated with a tier
    /// </summary>
    public class Sort
    {
        /// <summary>
        /// The expression that returns the sort number
        /// </summary>
        public MRExpression SortNumber { get; set; }
        /// <summary>
        /// The sort number in string form
        /// </summary>
        public string SortNumberText { get; set; }

        /// <summary>
        /// The constructor for the sort
        /// </summary>
        /// <param name="ExpressionString">The expression for the sort as a string</param>
        public Sort(string ExpressionString)
        {
            SortNumberText = ExpressionString;
            if (MRExpression.ReturnType(ExpressionString) == DataType.datetime)
                SortNumber = new MRDatetimeExpression(ExpressionString);
            else SortNumber = new MRNumericExpression(ExpressionString);
        }

        /// <summary>
        /// The empty constructor for the sort
        /// </summary>
        public Sort() { }
    }
}
