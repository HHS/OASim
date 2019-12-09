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
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using System.Threading;
using System.Diagnostics;
using static MatchRunEngine.ValidationFunctions;

namespace MatchRunGUI
{
    public class MainWindow : Window
    {
        readonly string linebreak = new string('-', 100);
        public static InputControl inputpanel;
        public static Button runmr_button;
        public static Button stopmr_button;
        public static ComboBox profileSelector;
        public static Button newprofile;
        public static Button saveprofile;
        public static Button deleteprofile;
        public static TextBlock unsavedprofile;

        TextBox infobox;
        public CancellationTokenSource cancelToken;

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
            newprofile = this.FindControl<Button>("create");
            saveprofile = this.FindControl<Button>("save");
            deleteprofile = this.FindControl<Button>("delete");
            unsavedprofile = this.FindControl<TextBlock>("unsavedProfile");
            inputpanel = this.FindControl<InputControl>("Inputs");

            Closing += SaveInput;

            this.FindControl<MenuItem>("Exit").GetObservable(MenuItem.ClickEvent).Subscribe(x => ExitMenuItem());
            this.FindControl<MenuItem>("About").GetObservable(MenuItem.ClickEvent).Subscribe(x => AboutMenuItemAsync());
            this.FindControl<MenuItem>("ClearForm").GetObservable(MenuItem.ClickEvent).Subscribe(x => ClearFormMenuItem());

            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            string MRRassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MatchRunReader.FileReader)).GetName().Version.ToString();
            WriteToInfoBox($"MatchRun GUI Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} and MatchRunReader Version {MRRassemblyVersion}");
            WriteToInfoBox(linebreak);

            try
            {
                inputpanel.SetUpInputControl();
            }
            catch (Exception)
            {
                InputModel.BackupProfile();
                inputpanel.SetUpInputControl();
                WriteToInfoBox("Error reading profiles.json file. It has been backed up the AppData directory");
            }
            unsavedprofile.IsVisible = false;

            profileSelector = this.FindControl<ComboBox>("profileSelector");
            profileSelector.DataContext = inputpanel.profiles.Select(x => x.name);
            profileSelector.SelectedItem = InputModel.defaultprofile;
            profileSelector.SelectionChanged += ProfileChanged;

        }

        private void ProfileChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProfiles(InputModel.defaultprofile);
            var name = profileSelector.SelectedItem.ToString();
            var profile = inputpanel.profiles.Single(x => x.name == name);
            inputpanel.SetUpInput(profile);

            if (profile.name == InputModel.defaultprofile)
            {
                newprofile.IsVisible = true;
                saveprofile.IsVisible = false;
                deleteprofile.IsVisible = false;
                name = "default";
            }
            else
            {
                newprofile.IsVisible = false;
                saveprofile.IsVisible = true;
                deleteprofile.IsVisible = true;
            }

            unsavedprofile.IsVisible = false;

            // SelectionChanged fires twice so avoid writing message twice
            var message = string.Format("Profile {0} selected", name);
            var lastupdate = infobox.Text.Split(Environment.NewLine).SkipLast(1).LastOrDefault();
            if (message != lastupdate)
                WriteToInfoBox(message);
        }

        private void SaveInput(object sender, System.ComponentModel.CancelEventArgs e)
        {
            UpdateProfiles(InputModel.defaultprofile);
        }

        public async void CreateProfile(object sender, RoutedEventArgs e)
        {
            var selectedname = await MessageBox.ShowProfileSelector(this, "Save Profile As...", 400, 150);
            if (selectedname.res == MessageBox.MessageBoxResult.Ok)
            {
                UpdateProfiles(selectedname.text);
                WriteToInfoBox(string.Format("Profile {0} created", selectedname.text));
                profileSelector.DataContext = inputpanel.profiles.Select(x => x.name);
                profileSelector.SelectedItem = selectedname.text;
            }
        }

        public void SaveProfile(object sender, RoutedEventArgs e)
        {
            UpdateProfiles(profileSelector.SelectedItem.ToString());
            unsavedprofile.IsVisible = false;
            WriteToInfoBox(string.Format("Profile {0} saved", profileSelector.SelectedItem.ToString()));
        }

        private void UpdateProfiles(string name)
        {
            inputpanel.SaveProfile(name);
            InputModel.WriteProfiles(inputpanel.profiles);
        }

        public void DeleteProfile(object sender, RoutedEventArgs e)
        {
            if ((inputpanel.profiles.Count > 0) && (profileSelector.SelectedItem.ToString() != InputModel.defaultprofile))
            {
                var profile = inputpanel.profiles.Single(x => x.name == profileSelector.SelectedItem.ToString());
                var oldname = profile.name;
                inputpanel.profiles.Remove(profile);
                UpdateProfiles(InputModel.defaultprofile);

                profileSelector.DataContext = inputpanel.profiles.Select(x => x.name);
                profileSelector.SelectedItem = InputModel.defaultprofile;
                WriteToInfoBox(string.Format("Profile {0} deleted", oldname));
            }
        }

        public void StopMatchRun(object sender, RoutedEventArgs e)
        {
            cancelToken.Cancel();
            stopmr_button.IsEnabled = false;
            WriteToInfoBox("Cancelling run...");
        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            SetupRun();
            try
            {
                var stopwatch = new Stopwatch();
                stopwatch.Start();

                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading policy file...");
                var Policy = await Task.Run(() => DeseralizePolicy(inputpanel.policy_file.value));
                // Validate the Policy
                await ValidatePolicyAsync(Policy);
                CancelOrWriteNextStep("Reading derived fields file...");
                var derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                CancelOrWriteNextStep("Reading screened fields file...");
                var screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                CancelOrWriteNextStep("Reading tables file...");
                var tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                CancelOrWriteNextStep("Creating list of required fields and levels...");
                var RequiredFields = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list, cancelToken.Token));
                CancelOrWriteTableInfo();

                // Create candidate and donor tables and validate that all the required fields are present
                CancelOrWriteNextStep("Creating candidate table...");
                var cand_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.candidate_table, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                CancelOrWriteNextStep("Creating donor table...");
                var don_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.donor_table, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                var cand_headers = await Task.Run(() => ReturnTableColumns(cand_table));
                var don_headers = await Task.Run(() => ReturnTableColumns(don_table));
                WriteToInfoBox("Validating that all required fields are present in input data...");
                await ValidateReqFieldsAsync(cand_headers, don_headers, RequiredFields, derivedfile_list);

                // Create fields and screened fields and read in and validate input values
                var FieldList = await Task.Run(() => CreateFields(RequiredFields, cand_headers, don_headers, derivedfile_list, tablesfile_list));
                var ScreeenList = await Task.Run(() => CreateScreenedFields(screenedfile_list));
                CancelOrWriteNextStep("Parsing candidate file...");
                var candidates = await Task.Run(() => ParseCandidateTable(cand_table, RequiredFields));
                CancelOrWriteNextStep("Parsing donor file...");
                var donors = await Task.Run(() => ParseDonorTable(don_table, RequiredFields));

                // Run the matchrun
                CancelOrWriteNextStep("Running matchrun function...");
                await RunMRFunctionAsync(Policy, candidates, donors[0], FieldList, ScreeenList);

                stopwatch.Stop();
                WriteToInfoBox(string.Format("Matchrun completed in {0} seconds on {1}", Math.Round(stopwatch.Elapsed.TotalSeconds, 4), DateTime.Now.ToString()));
                if (inputpanel.log_level != "0")
                {
                    WriteToInfoBox("Log file written with level " + inputpanel.log_level);
                }
                WriteToInfoBox("Matchrun file written to " + inputpanel.output_file.value);

            }
            // yaml exceptions
            catch (YamlDotNet.Core.YamlException ex)
            {
                var errormessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errormessage += Environment.NewLine + ex.InnerException.Message;
                }
                await WriteAndShowErrorMessageAsync(errormessage);
                return;
            }
            // general exceptions
            catch (Exception ex)
            {
                // user requested cancellation
                if (cancelToken.IsCancellationRequested)
                {
                    WriteToInfoBox("The run has been cancelled");
                    FinishRun();
                    cancelToken.Dispose();
                    stopmr_button.IsEnabled = true;
                    return;
                }
                await WriteAndShowErrorMessageAsync(ex.Message);
                return;
            }

            FinishRun();

            var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + inputpanel.output_file.value;
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Result, 500, 350);
            return;
        }

        private async Task WriteAndShowErrorMessageAsync(string message)
        {
            var lastinfo = infobox.Text.Split(Environment.NewLine).SkipLast(1).TakeLast(1).First() + Environment.NewLine + Environment.NewLine;
            WriteToInfoBox(message);
            Log.Error(message);
            FinishRun();
            await MessageBox.Show(this, lastinfo + message, "Error:", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Error, 500, 350);
        }

        private void CancelOrWriteNextStep(string message)
        {
            cancelToken.Token.ThrowIfCancellationRequested();
            WriteToInfoBox(message);
        }

        private void CancelOrWriteTableInfo()
        {
            cancelToken.Token.ThrowIfCancellationRequested();
            WriteTableCreateInfo();
        }

        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        public static void SetUpLogger(string level)
        {
            if (level == "0")
            {
                Log.Logger = new LoggerConfiguration().CreateLogger();
                return;
            }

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

        public void WriteTableCreateInfo()
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                var message = string.Format("   {0} {1} executed in {2} seconds, {3} rows read in", tabletype, msg.name, runtime, msg.rowcount);
                WriteToInfoBox(message);
            }
            query_info.Clear();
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
            cancelToken.Token.ThrowIfCancellationRequested();
            // if any candidates couldn't be matched because of null values, output them to file
            if (mr_result.null_cand_ids.Count > 0)
            {
                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                WriteToInfoBox("Candidates could not be matched due to null values");
                await Task.Run(() => WriteNullCandidateIDsToFile(mr_result.null_cand_ids.ToList(), null_cands_output_file));
                WriteToInfoBox("Null candidate ids written to " + null_cands_output_file);
            }
            cancelToken.Token.ThrowIfCancellationRequested();
            // output the sorted candidates to file
            await Task.Run(() => WriteCandidatesToFile(mr_result.parsed_candidates, inputpanel.output_file.value));
        }

        /// <summary>
        /// Runs validation on policy, prints out any errors found and asks if the user wants to continue
        /// </summary>
        private async Task ValidatePolicyAsync(PolicyClass policy)
        {
            WriteToInfoBox("Validating that the policy is complete and disjoint...");

            var policy_required = new Dictionary<string, HashSet<string>>();
            AddPolicyRequiredFields(policy, policy_required);
            var validation_results = await Task.Run(() => Validate_Policy_File(policy, policy_required));

            if (!validation_results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(inputpanel.policy_file.value).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, validation_results.Messages);

                if (validation_results.Messages.Count <= 25)
                    WriteToInfoBox(string.Join(Environment.NewLine, validation_results.Messages));
                else
                {
                    WriteToInfoBox(string.Join(Environment.NewLine, validation_results.Messages.Take(24)));
                    WriteToInfoBox("...more than 25 lines in policy validation report.");
                }
                WriteToInfoBox(string.Format("Policy is invalid. The full report has been written to {0}", policydoc));

                var lastinfo = infobox.Text.Split(Environment.NewLine).SkipLast(1).TakeLast(1).First() + Environment.NewLine + Environment.NewLine;
                var answer = await MessageBox.Show(this, lastinfo + "Continue Matchrun?", "Error:", MessageBox.MessageBoxButtons.YesNo, MessageBox.MessageBoxType.Error, 500, 350);
                if (answer == MessageBox.MessageBoxResult.No)
                {
                    cancelToken.Cancel();
                }
            }
        }

        private void SetupRun()
        {
            cancelToken = new CancellationTokenSource();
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
            loaded_tables.Clear();
            WriteToInfoBox(linebreak);
        }

        public void WriteToInfoBox(string text)
        {
            infobox.Text += text;
            infobox.Text += Environment.NewLine;
            infobox.CaretIndex = int.MaxValue;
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
            profileSelector.SelectedItem = InputModel.defaultprofile;
        }
    }
}
