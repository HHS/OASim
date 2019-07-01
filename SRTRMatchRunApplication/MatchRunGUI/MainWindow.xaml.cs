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
        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);

            var InputForm = this.FindControl<UserControl>("Inputs");
            var policy_file = InputForm.FindControl<TextBox>("policy_button_fill").Text;
            var derivedfields_file = InputForm.FindControl<TextBox>("derived_button_fill").Text;
            var screenedfields_file = InputForm.FindControl<TextBox>("screened_button_fill").Text;
            var candidate_file = InputForm.FindControl<TextBox>("candidate_button_fill").Text;
            var donor_file = InputForm.FindControl<TextBox>("donor_button_fill").Text;
            var output_file = InputForm.FindControl<TextBox>("output_button_fill").Text;

            try
            {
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

            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
                //Environment.Exit(0);
                await MessageBox.Show(this, ex.Message, "Error:", MessageBox.MessageBoxButtons.Ok);
                return;
            }

            var message = "The matchrun has been completed" + System.Environment.NewLine + "Output written to: " + output_file;
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok);
        }
    }
}
