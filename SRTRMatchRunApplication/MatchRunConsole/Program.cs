using System;
using System.Collections.Generic;
using System.IO;
using MatchRunEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace MatchRunConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            // verifies the args and reads the files
            //ParseArguments(args);

            //PolicyClass ManualPolicy = null;
            List<RuleClass> PolicyRules = new List<RuleClass>();
            List<TierClass> TierList = new List<TierClass>();
            List<FieldClasses.NumericField> Fields = new List<FieldClasses.NumericField>();

            string PolicyName = "Test Policy, that uses this name";

            string RuleName1 = "Older Donors";
            string DonorFilter1 = "donor_numeric_1 > 1000";
            string RuleName2 = "Younger Donors";
            string DonorFilter2 = "donor_numeric_1 <= 1000";

            string CandidateFilter11 = "category_field_1 == 'A' & numeric_field_1 > 25";
            string CandidateFilter12 = "category_field_1 == 'A' & numeric_field_1 <= 25";
            string CandidateFilter13 = "category_field_1 == 'B'";

            string CandidateFilter21 = "category_field_1 == 'B' & numeric_field_1 > 25";
            string CandidateFilter22 = "category_field_1 == 'B' & numeric_field_1 <= 25";
            string CandidateFilter23 = "category_field_1 == 'A'";

            string SortNumber1 = "numeric_field_2";
            string SortNumber2 = "numeric_field_3";

            PolicyClass ManualPolicy = new PolicyClass(PolicyName, PolicyRules);

            ManualPolicy.RuleList.Add(new RuleClass(RuleName1, DonorFilter1, TierList));
            ManualPolicy.RuleList.Add(new RuleClass(RuleName2, DonorFilter2, TierList));

            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter11, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter12, Fields));
            ManualPolicy.RuleList[0].TierList.Add(new TierClass(CandidateFilter13, Fields));

            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter21, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter22, Fields));
            ManualPolicy.RuleList[1].TierList.Add(new TierClass(CandidateFilter23, Fields));

            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[0].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[0].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[0].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));

            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[1].TierList[0].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber1, "candidate"));
            ManualPolicy.RuleList[1].TierList[1].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));
            ManualPolicy.RuleList[1].TierList[2].SortFields.Add(new FieldClasses.NumericField(SortNumber2, "candidate"));

            PolicyClass TextPolicy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");

            PolicyClass Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");

            Console.WriteLine("done");
        }

        public static void ParseArguments (string[] args)
        {
            // check for the correct number of arguments
            if (args.Length != 5)
            {
                Console.WriteLine("Invalid number of arguments");
                Console.WriteLine("Format: program.exe policy_file candidate_file donor_file output_path");
                //FIXME once setting debug CLI arguments is working:
                //Environment.Exit(0);
            }

            PolicyClass Policy = null;

            // call policy reader function
            // FIXME once arguments are working (get rid of the true)
            if (Path.GetExtension(args[0]) == ".yml" || true)
            {
                Policy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                //FileReader.ReadYamlFile(args[0]);
            }
            else
            {
                Policy = FileReader.ReadPolicyFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Policy_File_TAGS.txt");
                //FileReader.ReadPolicyFile(args[0]);
            }
        }
    }
}
