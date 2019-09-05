using Avalonia;
using Avalonia.Controls;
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
using System.Threading.Tasks;
using System.Windows.Input;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.Table;

namespace MatchRunGUI
{
    public class MainWindow : Window
    {
        readonly string linebreak = new string('-', 100);
        public static InputControl inputpanel;
        public static Button runmr_button;
        public static Button stopmr_button;
        TextBox infobox;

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

            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            runmr_button = this.FindControl<Button>("runmr_button");
            stopmr_button = this.FindControl<Button>("stopmr_button");
            infobox = this.FindControl<TextBox>("infotext");
            inputpanel = this.FindControl<InputControl>("Inputs");
            inputpanel.SetUpInputControl();

            this.FindControl<MenuItem>("Exit").GetObservable(MenuItem.ClickEvent).Subscribe(x => ExitMenuItem());
            this.FindControl<MenuItem>("About").GetObservable(MenuItem.ClickEvent).Subscribe(x => AboutMenuItemAsync());
            this.FindControl<MenuItem>("ClearForm").GetObservable(MenuItem.ClickEvent).Subscribe(x => ClearFormMenuItem());

            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            WriteToInfoBox($"MatchRun GUI Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion}");
            WriteToInfoBox(linebreak);
        }

        public async void StopMatchRun(object sender, RoutedEventArgs e)
        {

        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            SetupRun();
            try
            {
                // create the Policy object from the policy_file
                WriteToInfoBox("Reading policy file...");
                var Policy = await Task.Run(() => ReadPolicyFile(inputpanel.policy_file.value));
                // read the derived fields file
                WriteToInfoBox("Reading derived fields file...");
                var derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                WriteToInfoBox("Reading screened fields file...");
                var screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                WriteToInfoBox("Reading tables file...");
                var tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                // create the required fields list from the Policy object
                WriteToInfoBox("Creating list of required fields and levels...");
                var RequiredFields = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list));
                foreach (var msg in query_info)
                    WriteToInfoBox(msg);
                query_info.Clear();

                // read the candidate and donor file headers to check if they have all the required fields
                WriteToInfoBox("Creating candidate table...");
                var cand_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.candidate_table));
                WriteToInfoBox(query_info[0]);
                WriteToInfoBox("Creating donor table...");
                var don_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.donor_table));
                WriteToInfoBox(query_info[1]);
                var cand_headers = ReturnTableColumns(cand_table);
                var don_headers = ReturnTableColumns(don_table);
                WriteToInfoBox("Validating that all required fields are present in input data...");
                await ValidateReqFieldsAsync(cand_headers, don_headers, RequiredFields, derivedfile_list);

                // create the set of Fields and Tables from the RequiredFieldsList
                var FieldList = await Task.Run(() => CreateFields(RequiredFields, cand_headers, don_headers, derivedfile_list, tablesfile_list));
                var ScreeenList = await Task.Run(() => CreateScreenedFields(screenedfile_list));
                // create the candidate and donor lists
                WriteToInfoBox("Parsing candidate file...");
                var candidates = await Task.Run(() => ParseCandidateTable(cand_table, RequiredFields));
                WriteToInfoBox("Parsing donor file...");
                var donors = await Task.Run(() => ParseDonorTable(don_table, RequiredFields));

                // run the matchrun to get the sorted list of candidates
                WriteToInfoBox("Running matchrun function...");
                await RunMRFunctionAsync(Policy, candidates, donors[0], FieldList, ScreeenList);

                WriteToInfoBox("Matchrun completed");
                if (inputpanel.log_level != "0")
                {
                    WriteToInfoBox("Log file written with level " + inputpanel.log_level);
                }
                WriteToInfoBox("Matchrun file written to " + inputpanel.output_file.value);

            }
            catch (Exception ex)
            {
                WriteToInfoBox(ex.Message);
                FinishRun();
                await MessageBox.Show(this, ex.Message, "Error:", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Error, 500, 350);
                return;
            }
            FinishRun();
            var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + inputpanel.output_file.value;
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Result, 500, 350);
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

        /// <summary>
        /// Checks that all required fields are present, 
        /// if not writes the missing fields out and quits matchrun
        /// </summary>
        private async Task ValidateReqFieldsAsync(List<string> cand_headers
                                          , List<string> don_headers
                                          , Dictionary<string, HashSet<string>> requiredfields
                                          , List<IDerivedFieldDescriptor> derivedfieldlist)
        {
            var validate_result = await Task.Run(() => ValidateFields(cand_headers, don_headers, requiredfields, derivedfieldlist));
            if (!validate_result.valid)
            {
                var missing_message = "Error: The following required fields are missing: ";
                foreach (var field in validate_result.missingfields)
                { 
                    missing_message = missing_message + Environment.NewLine + field;
                }
                throw new Exception(missing_message);
            }
        }

        /// <summary>
        /// Runs the matchrun, writes out candidates that couldnt be matched (if any),
        /// and writes the candidates to file
        /// </summary>
        private async Task RunMRFunctionAsync(PolicyClass policy
                                                      , List<DataClasses.CandidateClass> candidates
                                                      , DataClasses.DonorClass donor
                                                      , Dictionary<string,IField> FieldList
                                                      , Dictionary<string,ExpressionField> screened_list)
        {
            var mr_result = await Task.Run(() => RunMRFunction(policy, candidates, donor, FieldList, screened_list));
            // if any candidates couldn't be matched because of null values, output them to file
            if (mr_result.null_cand_ids.Count > 0)
            {
                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                WriteToInfoBox("Candidates could not be matched due to null values");
                await Task.Run(() => WriteNullCandidateIDsToFile(mr_result.null_cand_ids.ToList(), null_cands_output_file));
                WriteToInfoBox("Null candidate ids written to " + null_cands_output_file);
            }
            // output the sorted candidates to file
            await Task.Run(() => WriteCandidatesToFile(mr_result.parsed_candidates, inputpanel.output_file.value));
        }

        private void SetupRun()
        {
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            inputpanel.IsEnabled = false;
            SetUpLogger(inputpanel.log_level);
            inputpanel.CreateTableDescriptors();
            WriteToInfoBox("Matchrun started on " + DateTime.Now.ToString());
            WriteToInfoBox(linebreak);
        }
        
        private void FinishRun()
        {
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            runmr_button.IsVisible = true;
            stopmr_button.IsVisible = false;
            inputpanel.IsEnabled = true;
            query_info.Clear();
            WriteToInfoBox(linebreak);
        }

        public void WriteToInfoBox(string text)
        {
            infobox.Text += text;
            infobox.Text += Environment.NewLine;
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
            await MessageBox.Show(this, message, "About MatchRunGUI", MessageBox.MessageBoxButtons.None, MessageBox.MessageBoxType.Result,350, 400);
        }

        private void ClearFormMenuItem()
        {
            inputpanel.ClearForm();
        }
    }
}
