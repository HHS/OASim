using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;

namespace MatchRunGUI
{
    public class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
#if DEBUG
            this.AttachDevTools();
#endif
        }

        private void InitializeComponent()
        {          
            AvaloniaXamlLoader.Load(this);
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            InputControl.CheckMRStatus(this.FindControl<InputControl>("Inputs"), this.FindControl<Button>("runmr_button"));
        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            var inputform = this.FindControl<InputControl>("Inputs");

            try
            {
                // create the Policy object from the policy_file
                PolicyClass Policy = ReadPolicyFile(inputform.policy_file.value);
                // read the derived fields file
                Dictionary<string, string> derived_list = ParseCreatedFields(inputform.derived_file.value);
                Dictionary<string, string> screened_list = ParseCreatedFields(inputform.screened_file.value);
                // create the required fields list from the Policy object
                List<(string, HashSet<string>)> RequiredFieldsList = GetRequiredFields(Policy, derived_list, screened_list);
                // read the candidate and donor file headers to check if they have all the required fields
                List<string> cand_headers = ReturnHeaders(inputform.candidate_file.value);
                List<string> don_headers = ReturnHeaders(inputform.donor_file.value);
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
                List<DataClasses.CandidateClass> candidates = ParseCandidateFile(inputform.candidate_file.value, RequiredFieldsList);
                List<DataClasses.DonorClass> donors = ParseDonorFile(inputform.donor_file.value, RequiredFieldsList);
                // run the matchrun to get the sorted list of candidates
                List<MRCandidate> sorted_candidates = RunMRFunction(Policy, candidates, donors[0], FieldList, screened_list, out HashSet<string> null_cand_ids);
                // if any candidates couldn't be matched because of null vales, output them to file
                if (null_cand_ids.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputform.output_file.value), "null_candidates.csv");
                    WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                }
                // output the sorted candidates to file
                WriteCandidatesToFile(sorted_candidates, inputform.output_file.value);
                Console.WriteLine("Matchrun file written to " + inputform.output_file.value);
            }

            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
                //Environment.Exit(0);
                await MessageBox.Show(this, ex.Message, "Error:", MessageBox.MessageBoxButtons.Ok);
                return;
            }

            var message = "The matchrun has been completed" + System.Environment.NewLine + "Output written to: " + inputform.output_file.value;
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok);
        }
    }
}
