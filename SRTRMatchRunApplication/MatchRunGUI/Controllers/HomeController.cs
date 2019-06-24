using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using MatchRunEngine;
using MatchRunGUI.Models;
using Microsoft.AspNetCore.Hosting.Internal;
using Microsoft.AspNetCore.Mvc;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;

namespace MatchRunGUI.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index(bool matchran)
        {
            HomeViewModel vm = new HomeViewModel();
            if (matchran)
            {
                vm.matchrunrun = true;
            }
            else
            {
                vm.matchrunrun = false;
            }
            return View(vm);
        }

        [HttpPost]
        public ActionResult RunMatchRun()
        {
            try
            {
                var policy_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Input_Files/LungAllocationPolicy.yml";
                var derivedfields_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Input_Files/derivedfields.csv";
                var screenedfields_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Input_Files/screenedfields.csv";
                var candidate_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Input_Files/Test_Data/cand_table.csv";
                var donor_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Input_Files/Test_Data/don_table_filtered.csv";
                var output_file = "C:/Users/EShteyn/Documents/Gamgee/Scratch_And_Prototypes/Test_Output_Files/results.csv";



                // create the Policy object from the policy_file
                PolicyClass Policy = ReadPolicyFile(policy_file);
                // read the derived fields file
                Dictionary<string, string> derived_list = ParseCreatedFields(derivedfields_file);
                Dictionary<string, string> screened_list = ParseCreatedFields(screenedfields_file);
                // create the required fields list from the Policy object
                List<(string, HashSet<string>)> RequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list);
                // read the candidate and donor file headers to check if they have all the required fields
                List<string> cand_headers = ReturnHeaders(candidate_file);
                List<string> don_headers = ReturnHeaders(donor_file);
                bool field_check = ValidateFields(cand_headers, don_headers, RequiredFieldsList, derived_list, out List<string> missingfields);
                if (!field_check)
                {
                    Console.WriteLine("Error: The following required fields are missing: ");
                    foreach (var field in missingfields)
                    {
                        Console.WriteLine(field);
                    }
                    Environment.Exit(0);
                }
                // create the set of Fields from the RequiredFieldsList
                HashSet<Field> FieldList = CreateFields(RequiredFieldsList, cand_headers, don_headers, derived_list);
                // create the candidate and donor lists
                List<DataClasses.CandidateClass> candidates = ParseCandidateFile(candidate_file, RequiredFieldsList);
                List<DataClasses.DonorClass> donors = ParseDonorFile(donor_file, RequiredFieldsList);
                // run the matchrun to get the sorted list of candidates
                List<MRCandidate> sorted_candidates = RunMRFunction(Policy, candidates, donors[0], FieldList, screened_list, out HashSet<string> null_cand_ids);
                // if any candidates couldn't be matched because of null vales, output them to file
                if (null_cand_ids.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), "null_candidates.csv");
                    WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                }
                // output the sorted candidates to file
                WriteCandidatesToFile(sorted_candidates, output_file);
                Console.WriteLine("Matchrun file written to " + output_file);
            }

            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Environment.Exit(0);
            }

            return RedirectToAction("Index", "Home", new { matchran = true });
        }
    }
}
