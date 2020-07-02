using System;
using System.Collections.Generic;
using System.Text;
using static MatchRunEngine.ValidationFunctions;

namespace MatchRunEngine
{
    public static class ValidationMessageStrings
    {


        static private string Factor_Combo_To_string(NDimension_Factor factor_combo)
        {
            string out_string = "";

            if (factor_combo.Count > 0)
            {
                foreach (string key in factor_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }
                    out_string += key + " == '" + String.Join("", factor_combo[key]) + "'";
                }
            }
            return out_string;
        }

        static private string Bool_Combo_To_string(Dictionary<string, MRExpression.NegationEnum> bool_combo)
        {
            string out_string = "";

            if (bool_combo.Count > 0)
            {
                foreach (string key in bool_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }
                    if (bool_combo[key].Equals(MRExpression.NegationEnum.negated))
                    {
                        out_string += "!";
                    }
                    out_string += key;
                }
            }
            return out_string;
        }

        static private string Interval_Combo_To_string(Dictionary<string, Interval> interval_combo)
        {
            string out_string = "";

            if (interval_combo.Count > 0)
            {
                foreach (string key in interval_combo.Keys)
                {
                    if (!out_string.Equals(""))
                    {
                        out_string += " && ";
                    }

                    if (interval_combo[key].Minimum.Equals(double.NegativeInfinity) &&
                        interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                    {
                        out_string += key + " > -Inf && " + key + " < Inf";
                        continue;
                    }
                    if (interval_combo[key].Minimum.Equals(double.NegativeInfinity) ||
                        interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                    {
                        out_string += key;

                        if (interval_combo[key].Minimum.Equals(double.NegativeInfinity))
                        {
                            if (interval_combo[key].RightType.Equals(Interval.EndTypeEnum.closed))
                            {
                                out_string += " <= ";
                            }
                            else
                            {
                                out_string += " < ";
                            }
                            out_string += interval_combo[key].Maximum;
                        }
                        if (interval_combo[key].Maximum.Equals(double.PositiveInfinity))
                        {
                            if (interval_combo[key].LeftType.Equals(Interval.EndTypeEnum.closed))
                            {
                                out_string += " >= ";
                            }
                            else
                            {
                                out_string += " > ";
                            }
                            out_string += interval_combo[key].Minimum;
                        }
                    }
                    else
                    {
                        out_string += key;
                        if (interval_combo[key].LeftType.Equals(Interval.EndTypeEnum.closed))
                        {
                            out_string += " >=";
                        }
                        else
                        {
                            out_string += " >";
                        }
                        out_string += interval_combo[key].Minimum + " && " + key;

                        if (interval_combo[key].RightType.Equals(Interval.EndTypeEnum.closed))
                        {
                            out_string += " <=";
                        }
                        else
                        {
                            out_string += " <";
                        }
                        out_string += interval_combo[key].Maximum;
                    }
                }
            }
            return out_string;
        }


        static private string MRBoolExp_To_String(MRBooleanExpression MRBool_expression)
        {

            string out_string = "";

            out_string += "";

            if (MRBool_expression.CategoricalPairs.Count > 0)
            {
                out_string += Factor_Combo_To_string(new NDimension_Factor(MRBool_expression.CategoricalPairs));
            }

            if (MRBool_expression.BooleanPairs.Count > 0)
            {
                string bc_string = Bool_Combo_To_string(MRBool_expression.BooleanPairs);

                if (!out_string.Equals(""))
                {
                    out_string += " && " + bc_string;
                }
                else
                {
                    out_string += bc_string;
                }
            }

            if (MRBool_expression.NumericPairs.Count > 0)
            {
                string ic_string = Interval_Combo_To_string(MRBool_expression.NumericPairs);

                if (!out_string.Equals(""))
                {
                    out_string += " && " + ic_string;
                }
                else
                {
                    out_string += ic_string;
                }
            }
            return out_string;
        }

        static private string Incomplete_Combos_To_String(List<NDimension_MRBoolean> Incomplete_Combos)
        {
            string out_string = "    The following combinations are not allocated to:\n";

            foreach (NDimension_MRBoolean combo in Incomplete_Combos)
            {
                string amper = "        ";
                if (combo.factor_intersection_results != null)
                {
                    string factor_string = Factor_Combo_To_string(combo.factor_intersection_results);
                    if (factor_string.Length > 0)
                    {
                        out_string += amper + factor_string;
                        amper = " && ";
                    }
                }
                if (combo.interval_intersection_results != null)
                {
                    string interval_string = Interval_Combo_To_string(combo.interval_intersection_results);
                    if (interval_string.Length > 0)
                    {
                        out_string += amper + interval_string;
                    }
                }
                out_string += "\n";
            }
            return out_string;
        }

        static private string Overlapping_Tiers_To_String(List<NDimension_MRBoolean_Intersection_Result> Overlapping_Tiers)
        {
            string out_string = "    There are overlapping filters:\n";

            foreach (NDimension_MRBoolean_Intersection_Result intersect_results in Overlapping_Tiers)
            {
                out_string += "        These two filters:\n          Filter 1: " + MRBoolExp_To_String(intersect_results.Expression_1) +
                                        ", and\n          Filter 2: " +
                                        MRBoolExp_To_String(intersect_results.Expression_2) + "\n";

                out_string += "        Overlap for this group:\n          ";

                bool factors_exist = false;
                if (intersect_results.Intersection_Result.factor_intersection_results.Count > 0)
                {
                    out_string += Factor_Combo_To_string(intersect_results.Intersection_Result.factor_intersection_results);
                    factors_exist = true;
                }
                if (intersect_results.Intersection_Result.interval_intersection_results.Count > 0)
                {
                    if (factors_exist)
                    {
                        out_string += " && ";
                    }
                    out_string += Interval_Combo_To_string(intersect_results.Intersection_Result.interval_intersection_results);
                }
                out_string += "\n\n";
            }
            return out_string;
        }

        static private string ValidationError_To_Message(string error_enum)
        {

            string message_string = "";

            switch (error_enum)
            {
                case "functional_relationship":
                    message_string += "There was a functional relationship in the expression(i.e. 'num1 > num2')";
                    break;
                case "not_equals":
                    message_string += "There was a categorical inequality comparison (i.e. param1 != 'A')";
                    break;
                case "nested_bool":
                    message_string += "There was a nested boolean expression (i.e. 'not(bool1 || bool2)')";
                    break;
                case "complicated_numeric_comparison":
                    message_string += "There was a complicated numeric comparison (i.e. 'num1 + 3 > 10')";
                    break;
                case "function":
                    message_string += "There was a function in the expression (i.e. 'bool1 and if (bool2, bool3, bool4)')";
                    break;
            }
            return message_string; 
        }

        static public string Validation_Results_To_String(Validation_Results validation_results)
        {
            string out_string = "";

            if(validation_results.Unhandled_Expressions.Count > 0)
            {
                out_string += "    Has expressions that can not be validated:\n";
                foreach(string problem in validation_results.Unhandled_Expressions)
                {
                    out_string += "        " + ValidationError_To_Message(problem) + "\n";
                }
            }
            if (validation_results.Incomplete_Combos.Count > 0)
            {
                out_string += Incomplete_Combos_To_String(validation_results.Incomplete_Combos);
            }
            if (validation_results.Intersecting_Tiers.Count > 0)
            {
                out_string += Overlapping_Tiers_To_String(validation_results.Intersecting_Tiers);
            }
            return out_string;
        }

    }
}
