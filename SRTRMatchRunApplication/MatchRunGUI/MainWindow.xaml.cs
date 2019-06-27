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
            var brush = new LinearGradientBrush();
            var a = new GradientStop
            {
                Color = Color.FromRgb(0, 171, 102),
                Offset = 0
            };
            var b = new GradientStop
            {
                Color = Color.FromRgb(0, 111, 102),
                Offset = 1
            };
            brush.GradientStops.Add(a);
            brush.GradientStops.Add(b);
            brush.Opacity = 0.5;
            var go_button = this.FindControl<Button>("runmr_button");
            go_button.Background = brush;

        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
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
                Environment.Exit(0);
            }

            var message = "The matchrun has been completed" + System.Environment.NewLine + "Output written to: " + output_file;
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok);
        }
    }
}
