using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;

namespace MatchRunEngine
{
    /// <summary>
    /// Stores policy objects
    /// </summary>
    /// <value>Property <c>Name</c> is the policy name.</value>
    /// <value>Property <c>RuleList</c> is a <c>List<T></c> of type <c>RuleClass</c> (<see cref="RuleClass"/>), that define allocation rules for all donor types. </value>
    public class PolicyClass
    {
        public string Name { get; set; }
        public List<RuleClass> RuleList { get; set; }

        public PolicyClass(string policyname
                           , List<RuleClass> rules)
        {
            Name = policyname;
            RuleList = new List<RuleClass>();
            RuleList.AddRange(rules);
        }

        public PolicyClass() { }

        /// <summary>
        /// Reads in the policy file, in .yml format, 
        /// and creates a PolicyClass object directly
        /// from the file using YamlDotNet's Deserializer
        /// </summary>
        /// <param name="policy_path"></param>
        /// <returns> Returns PolicyClass object </returns>
        public static PolicyClass DeseralizePolicy(string policy_path)
        {
            var input = new StreamReader(policy_path);
            var deserializer = new Deserializer();
            var Policy = deserializer.Deserialize<PolicyClass>(input);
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
    /// Stores a single rule object, associated with a certain policy object (<see cref="PolicyClass"/>)
    /// </summary>
    /// <value>Property <c>Name</c> is the Rule name.</value>
    /// <value>Property <c>DonorFilter</c> is an expression that defines when this rule is to be implemented based on donor characteristics. </value>
    /// <value>Property <c>TierList</c> is a <c>List<T></c> of type <c>TierClass</c> (<see cref="TierClass"/>), that define how the organ is to be allocated to all candidates.</value>
    public class RuleClass
    {
        public string Name { get; set; }
        public MRBooleanExpression DonorFilter { get; set; }
        public string DonorFilterText { get; set; }
        public List<TierClass> TierList { get; set; }
        
        public RuleClass(string rulename
                         , string filter
                         , List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilterText = filter;
            DonorFilter = new MRBooleanExpression(filter);
            TierList = new List<TierClass>();
            TierList.AddRange(tiers);
        }

        public RuleClass() { }

        public List<MRBooleanExpression> GetFilters()
        {
            List<MRBooleanExpression> filters = new List<MRBooleanExpression>();

            foreach (TierClass tier in TierList)
            {
                filters.Add(tier.CandidateFilter);
            }

            return filters;
        }
    }

    /// <summary>
    /// Stores a single tier object, associated with a certain rule object (which is associated with a certain policy object) (<see cref="RuleClass"/>)
    /// </summary>
    /// <value>Property <c>CandidateFilter</c> is an expression that defines which candidates the given tier applies to.</value>
    /// <value>Property <c>SortFields</c> is a <c>List<T></c> of type <c>FieldClasses.NumericField</c> (<see cref="FieldClasses.NumericField"/>), used to sort the selected candidates, in the order in which they appear in the list.</value>
    public class TierClass
    {
        public MRBooleanExpression CandidateFilter { get; set; }
        public string CandidateFilterText { get; set; }
        public List<SortClass> SortFields { get; set; }

        public TierClass(string filter
                         , List<SortClass> fields)
        {
            CandidateFilterText = filter;
            CandidateFilter = new MRBooleanExpression(filter);
            SortFields = new List<SortClass>();
            SortFields.AddRange(fields);
        }

        public TierClass() { }
    }

    public class SortClass
    {
        public MRExpression SortNumber { get; set; }
        public string SortNumberText { get; set; }

        // this constructor is only used for unit testing purposes
        public SortClass(string ExpressionString)
        {
            SortNumberText = ExpressionString;
            if (MRExpression.ReturnType(ExpressionString) == DataType.datetime)
                SortNumber = new MRDatetimeExpression(ExpressionString);
            else SortNumber = new MRNumericExpression(ExpressionString);
        }

        public SortClass() { }
    }
}
