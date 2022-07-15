using System;
using System.Collections.Generic;

namespace MatchRunEngine
{
    /// <summary>
    /// Interface for the different types of matchrun results so they can be compared to each other
    /// </summary>
    public interface IMRResult : IComparable<IMRResult>
    {

    }

    /// <summary>
    /// The PotentialRecipient result occurs when the candidate passes the screening and is ranked on the matchrun
    /// </summary>
    public class PotentialRecipient : IMRResult
    {
        /// <summary>
        /// The potential receipients position in the list
        /// </summary>
        public int Rank { get; set; }
        /// <summary>
        /// The tier this ofer was made in
        /// </summary>
        public int Tier { get; set; }
        /// <summary>
        /// The name of the rule that applied
        /// </summary>
        public string RuleName { get; set; }
        /// <summary>
        /// The name of the tier that applied
        /// </summary>
        public string TierName { get; set; }
        /// <summary>
        /// Flag that indicates if the candidate was offered the organ
        /// </summary>
        public bool Offered { get; set; }
        /// <summary>
        /// The list of sortfields and their values for this offer
        /// </summary>
        public List<(string name, object value)> SortFields { get; set; }

        /// <summary>
        /// Constructor to create a PotentialRecipient without sort fields
        /// </summary>
        /// <param name="tier">The tier the offer was made in</param>
        /// <param name="rulename">The name of the rule</param>
        /// <param name="tiername">The name of the tier</param>
        public PotentialRecipient(int tier, string rulename, string tiername)
        {
            Tier = tier;
            RuleName = rulename;
            TierName = tiername;
        }

        /// <summary>
        /// Constructor to create a PotentialRecipient with sort fields
        /// </summary>
        /// <param name="tier">The tier the offer was made in</param>
        /// <param name="rulename">The name of the rule</param>
        /// <param name="tiername">The name of the tier</param>
        /// <param name="sortfields">The list of sort fields</param>
        public PotentialRecipient(int tier, string rulename, string tiername, List<(string name, object value)> sortfields)
        {
            Tier = tier;
            RuleName = rulename;
            TierName = tiername;
            SortFields = sortfields;
        }

        /// <summary>
        /// Function to compare PotentialRecipient results to other IMRResults. Sorts above Screened and Null_Data, then by tier, then by sort fields
        /// </summary>
        /// <param name="other">The IMRResult to compare to</param>
        /// <returns>The result of the comparison (1 if higher, -1 if lower, 0 if equal)</returns>
        public int CompareTo(IMRResult other)
        {
            int ret;
            if (other is Screened || other is Null_Data)
                ret = -1;
            else
                ret = Tier.CompareTo((other as PotentialRecipient).Tier);

            if (ret == 0)
            {
                var other_offer = other as PotentialRecipient;
                for (int i = 0; i < SortFields.Count; i++)
                {
                    if (other_offer.SortFields[i].value is DateTime && SortFields[i].value is DateTime)
                        ret = Convert.ToDateTime(other_offer.SortFields[i].value).CompareTo(Convert.ToDateTime(SortFields[i].value));
                    else if (other_offer.SortFields[i].value is double && SortFields[i].value is double)
                        ret = Convert.ToDouble(other_offer.SortFields[i].value).CompareTo(Convert.ToDouble(SortFields[i].value));
                    else throw new Exception("candidates could not be compared with these values: " + other_offer.SortFields[i].value + ", " + SortFields[i].value);

                    if (ret != 0)
                    {
                        return ret;
                    }
                }
            }
            return ret;
        }
    }

    /// <summary>
    /// The Screened result occurs when the screening rules apply to the candidate
    /// </summary>
    public class Screened : IMRResult
    {
        /// <summary>
        /// The name of the field that screened the candidate
        /// </summary>
        public string FieldName { get; set; }
        /// <summary>
        /// The expression that screened the candidate
        /// </summary>
        public string FieldExpression { get; set; }

        /// <summary>
        /// The constructor for the Screened result
        /// </summary>
        /// <param name="fieldname">The name of the field</param>
        /// <param name="fieldexpression">The expression in string format</param>
        public Screened(string fieldname, string fieldexpression)
        {
            FieldName = fieldname;
            FieldExpression = fieldexpression;
        }

        /// <summary>
        /// Function to compare Screened results to other IMRResults. Sorts below Offered and above Null_Data
        /// </summary>
        /// <param name="other">The IMRResult to compare to</param>
        /// <returns>The result of the comparison (1 if higher, -1 if lower, 0 if equal)</returns>
        public int CompareTo(IMRResult other)
        {
            int ret = 0;

            if (other is PotentialRecipient)
                ret = 1;
            else if (other is Null_Data)
                ret = -1;

            return ret;
        }
    }
    /// <summary>
    /// The Null_Data result occurs when the candidate cannot be placed in the matchrun
    /// </summary>
    public class Null_Data : IMRResult
    {
        /// <summary>
        /// Constructor for the Null_Data result
        /// </summary>
        public Null_Data() { }

        /// <summary>
        /// Function to compare Null_Data results to other IMRResults. Sorts below Screened and Offered
        /// </summary>
        /// <param name="other">The IMRResult to compare to</param>
        /// <returns>The result of the comparison (-1 if lower, 0 if equal)</returns>
        public int CompareTo(IMRResult other)
        {
            int ret = 0;

            if (other is Screened || other is PotentialRecipient)
                ret = 1;

            return ret;
        }
    }
}
