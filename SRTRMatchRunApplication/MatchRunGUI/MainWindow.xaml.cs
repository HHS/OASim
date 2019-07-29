using Avalonia;
using Avalonia.Controls;
using Avalonia.Diagnostics.ViewModels;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;
using static MatchRunEngine.DescriptorClass;

namespace MatchRunGUI
{
    public class MainWindow : Window
    {
        readonly string linebreak = new string('-', 100);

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
            WriteToInfoBox("MatchRun GUI Version 0.1");
            WriteToInfoBox(linebreak);

            this.FindControl<MenuItem>("Exit").GetObservable(MenuItem.ClickEvent).Subscribe(x => ExitMenuItem());
            this.FindControl<MenuItem>("About").GetObservable(MenuItem.ClickEvent).Subscribe(x => AboutMenuItemAsync());
            this.FindControl<MenuItem>("ClearForm").GetObservable(MenuItem.ClickEvent).Subscribe(x => ClearFormMenuItem());
        }


        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            this.FindControl<Button>("runmr_button").IsEnabled = false;
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            var inputform = this.FindControl<InputControl>("Inputs");
            WriteToInfoBox("Matchrun started on " + DateTime.Now.ToString());
            WriteToInfoBox(linebreak);
            SetUpLogger(inputform.log_level);

            try
            {
                // create the Policy object from the policy_file
                WriteToInfoBox("Reading policy file...");
                var Policy = await Task.Run(() => ReadPolicyFile(inputform.policy_file.value));
                // read the derived fields file
                WriteToInfoBox("Reading derived fields file...");
                var derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputform.derived_file.value));
                WriteToInfoBox("Reading screened fields file...");
                var screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputform.screened_file.value));
                WriteToInfoBox("Reading tables file...");
                var tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputform.tables_file.value));
                // create the required fields list from the Policy object
                WriteToInfoBox("Creating list of required fields and levels...");
                var RequiredFieldsList = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list));
                // read the candidate and donor file headers to check if they have all the required fields
                var cand_headers = ReturnHeaders(inputform.candidate_file.value);
                var don_headers = ReturnHeaders(inputform.donor_file.value);
                WriteToInfoBox("Validating that all required fields are present in input data...");
                var validate_result = await Task.Run(() => ValidateFields(cand_headers, don_headers, RequiredFieldsList, derivedfile_list));
                if (!validate_result.Item1)
                {
                    WriteToInfoBox("Error: The following required fields are missing: ");
                    foreach (var field in validate_result.Item2)
                    {
                        WriteToInfoBox(field);
                    }
                    WriteToInfoBox(linebreak);
                    this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
                    return;
                }
                // create the set of Fields and Tables from the RequiredFieldsList
                var FieldList = await Task.Run(() => CreateFields(RequiredFieldsList, cand_headers, don_headers, derivedfile_list));
                var ScreeenList = await Task.Run(() => CreateScreenedFields(screenedfile_list));
                var TableList = await Task.Run(() => CreateTables(derivedfile_list, tablesfile_list));
                // create the candidate and donor lists
                WriteToInfoBox("Parsing candidate file...");
                var candidates = await Task.Run(() => ParseCandidateFile(inputform.candidate_file.value, RequiredFieldsList));
                WriteToInfoBox("Parsing donor file...");
                var donors = await Task.Run(() => ParseDonorFile(inputform.donor_file.value, RequiredFieldsList));
                // run the matchrun to get the sorted list of candidates
                WriteToInfoBox("Running matchrun function...");
                var mr_result = await Task.Run(() => RunMRFunction(Policy, candidates, donors[0], FieldList, TableList, ScreeenList));
                WriteToInfoBox("Matchrun completed");
                // if any candidates couldn't be matched because of null values, output them to file
                if (mr_result.Item2.Count > 0)
                {
                    var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputform.output_file.value), "null_candidates.csv");
                    WriteToInfoBox("Candidates could not be matched due to null values");
                    await Task.Run(() => WriteNullCandidateIDsToFile(mr_result.Item2.ToList(), null_cands_output_file));
                    WriteToInfoBox("Null candidate ids written to " + null_cands_output_file);
                }
                // output the sorted candidates to file
                await Task.Run(() => WriteCandidatesToFile(mr_result.Item1, inputform.output_file.value));

                if (inputform.log_level != "0")
                {
                    WriteToInfoBox("Log file written with level " + inputform.log_level);
                }
                WriteToInfoBox("Matchrun file written to " + inputform.output_file.value);
                WriteToInfoBox(linebreak);
            }

            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                WriteToInfoBox(ex.Message);
                WriteToInfoBox(linebreak);
                this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
                await MessageBox.Show(this, ex.Message, "Error:", MessageBox.MessageBoxButtons.Ok, 500, 350);
                return;
            }
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            this.FindControl<Button>("runmr_button").IsEnabled = true;
            var message = "The matchrun has been completed" + System.Environment.NewLine + "Output written to: " + inputform.output_file.value;
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok, 500, 350);
        }


        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        public static void SetUpLogger(string level)
        {
            if (level == "0") return;

            var config = new ConfigurationBuilder()
                            .AddJsonFile("appsettings.json")
                            .Build();

            var levelSwitch = new LoggingLevelSwitch(LogEventLevel.Information);

            Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .MinimumLevel.ControlledBy(levelSwitch)
            .CreateLogger();

            if (level == "2") levelSwitch.MinimumLevel = LogEventLevel.Debug;

            Log.Information("Logging turned on with level {level} on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"), level);
        }

        public void WriteToInfoBox(string text)
        {
            var infobox = this.FindControl<TextBox>("infotext");
            if (infobox.Text != "")
            {
                infobox.Text += Environment.NewLine;
            }
            infobox.Text += text;
        }

        private void ExitMenuItem()
        {
            Environment.Exit(0);
        }

        private async void AboutMenuItemAsync()
        {
            var message = "This is the about page" + Environment.NewLine + Environment.NewLine + Environment.NewLine;
            message += "The simulated allocation models (SAMs) make up a family of computer simulation programs developed by SRTR to simulate allocation of organs and outcomes of candidates on the waiting list and posttransplant.";
            message += Environment.NewLine + Environment.NewLine;
            message += "The program family consists of the liver simulated allocation model (LSAM), the thoracic simulated allocation model (TSAM), and the kidney-pancreas simulated allocation model (KPSAM).";
            await MessageBox.Show(this, message, "About MatchRunGUI", MessageBox.MessageBoxButtons.None, 350, 400);
        }

        private void ClearFormMenuItem()
        {
            var inputform = this.FindControl<InputControl>("Inputs");
            inputform.ClearForm();
        }
    }
}
