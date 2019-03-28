using System;
using System.Collections.Generic;
using System.Text;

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
        /// Returns the list of required fields and levels given a policy object
        /// </summary>
        public static List<FieldClasses.Field> GetRequiredFields(PolicyClass Policy)
        {
            List<FieldClasses.Field> requiredfields = new List<FieldClasses.Field>();
            foreach (var Rule in Policy.RuleList)
            {
                //FIXME when we have expression parsing:
                // parse the Rule.DonorFilter fields and levels (?)
                foreach (var Tier in Rule.TierList)
                {
                    //FIXME when we have expression parsing:
                    // parse the Tier.CandidateFilter fields and levels
                    foreach (var Sort in Tier.SortFields)
                    {
                        foreach (var SortFieldName in Sort.SortNumber.FieldNames)
                        {
                            if (!requiredfields.Exists(x => (x.FieldName.Equals(SortFieldName))))
                            {
                                //TODO: can we count on fields in the sort being candidate fields only?
                                requiredfields.Add(new FieldClasses.NumericField(SortFieldName, FieldClasses.DataSource_EnumValues.candidate));
                            }
                        }
                    }
                }
            }
            return requiredfields;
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
        public List<TierClass> TierList { get; set; }
        
        public RuleClass(string rulename
                         , string filter
                         , List<TierClass> tiers)
        {
            Name = rulename;
            DonorFilter = new MRBooleanExpression(filter);
            TierList = new List<TierClass>();
            TierList.AddRange(tiers);
        }

        public RuleClass() { }
    }

    /// <summary>
    /// Stores a single tier object, associated with a certain rule object (which is associated with a certain policy object) (<see cref="RuleClass"/>)
    /// </summary>
    /// <value>Property <c>CandidateFilter</c> is an expression that defines which candidates the given tier applies to.</value>
    /// <value>Property <c>SortFields</c> is a <c>List<T></c> of type <c>FieldClasses.NumericField</c> (<see cref="FieldClasses.NumericField"/>), used to sort the selected candidates, in the order in which they appear in the list.</value>
    public class TierClass
    {
        public MRBooleanExpression CandidateFilter { get; set; }
        public List<SortClass> SortFields { get; set; }

        public TierClass(string filter
                         , List<SortClass> fields)
        {
            CandidateFilter = new MRBooleanExpression(filter);
            SortFields = new List<SortClass>();
            SortFields.AddRange(fields);
        }

        public TierClass() { }
    }

    public class SortClass
    {
        public MRNumericExpression SortNumber { get; set; }

        public SortClass(string ExpressionString)
        {
            SortNumber = new MRNumericExpression(ExpressionString);
        }

        public SortClass() { }
    }
}
