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
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.FieldDescriptor;
using System.Threading;
using System.Diagnostics;
using Avalonia.VisualTree;

namespace MRCalc
{
    public class MainWindow : Window
    {
        readonly string linebreak = new string('-', 120);
        public static InputControl inputpanel;
        public static Profiles profilespanel;
        public static Button runmr_button;
        public static Button stopmr_button;
        public static NativeMenuItem reqfields_option;
        public static NativeMenuItem validation_option;
        public static NativeMenuItem clearform_option;
        public static NativeMenuItem import_option;
        public static TextBox infobox;

        public CancellationTokenSource cancelToken;

        public MainWindow()
        {
            
            InitializeComponent();
//#if DEBUG
//            this.AttachDevTools();
//#endif
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);

            runmr_button = this.FindControl<Button>("runmr_button");
            stopmr_button = this.FindControl<Button>("stopmr_button");
            infobox = this.FindControl<TextBox>("infotext");          
            inputpanel = this.FindControl<InputControl>("Inputs");
            profilespanel = this.FindControl<Profiles>("Profiles");
            reqfields_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[0] as NativeMenuItem;
            validation_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;
            clearform_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[0] as NativeMenuItem;
            import_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;

            Closing += SaveInput;

            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            WriteToInfoBox($"MRCalc Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion}");
            WriteToInfoBox(linebreak);

            try
            {
                profilespanel.SetUpProfiles();
            }
            catch (Exception)
            {
                Profiles.BackupProfile();
                profilespanel.SetUpProfiles();
                WriteToInfoBox("Error reading profiles.json file. It has been backed up the AppData directory");
            }
            inputpanel.CheckMRStatus(runmr_button, reqfields_option, validation_option);
        }
    
        private void SaveInput(object sender, System.ComponentModel.CancelEventArgs e)
        {
            profilespanel.UpdateProfiles(Profiles.defaultprofile);
        }

        public void StopMatchRun(object sender, RoutedEventArgs e)
        {
            cancelToken.Cancel();
            stopmr_button.IsEnabled = false;
            WriteToInfoBox("Cancelling run...");
        }

        public async void RunMatchRun(object sender, RoutedEventArgs e)
        {
            try
            {
                await SetupRun(inputpanel.log_level, "Matchrun started on " + DateTime.Now.ToString());
                cancelToken.Token.ThrowIfCancellationRequested();

                var stopwatch = new Stopwatch();
                stopwatch.Start();

                // Deserialize the inputs
                WriteToInfoBox("Reading allocation file...");
                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.derived_file.value))
                {
                    CancelOrWriteNextStep("Reading derived fields file...");
                    derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                }
                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.tables_file.value))
                {
                    CancelOrWriteNextStep("Reading tables file...");
                    tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                }
                // create a new PolicySystem, validate it and get required fields
                var PolicySystem = new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value);
                await ValidatePolicyAsync(PolicySystem, inputpanel.screened_file.value, true);
                CancelOrWriteNextStep("Creating list of required fields and levels...");
                await Task.Run(() => PolicySystem.SetRequiredFields(derivedfile_list, tablesfile_list, inputpanel.output_type, cancelToken.Token));
                CancelOrWriteTableInfo();
                // Create candidate and donor tables and validate that all the required fields are present
                CancelOrWriteNextStep("Creating candidate table...");
                var cand_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.candidate_table, false, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                CancelOrWriteNextStep("Creating donor table...");
                var don_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.donor_table, false, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                var cand_headers = await Task.Run(() => ReturnTableColumns(cand_table));
                var don_headers = await Task.Run(() => ReturnTableColumns(don_table));
                WriteToInfoBox("Validating that all required fields are present in input data...");
                await ValidateReqFieldsAsync(cand_headers, don_headers, PolicySystem.requiredfields, derivedfile_list);
                // Create candidate and donor lists
                CancelOrWriteNextStep("Parsing candidate file...");
                var candidates = await Task.Run(() => ParseCandidateTable(cand_table, PolicySystem.requiredfields, inputpanel.output_type == OutputType.allfields));
                CancelOrWriteNextStep("Parsing donor file...");
                var donors = await Task.Run(() => ParseDonorTable(don_table, PolicySystem.requiredfields, inputpanel.output_type == OutputType.allfields));
                // clear tables
                cand_table.Clear();
                don_table.Clear();
                // Run the matchrun
                CancelOrWriteNextStep("Running matchrun function...");
                var Fields = await Task.Run(() => CreateFields(PolicySystem.requiredfields, cand_headers, don_headers, derivedfile_list, tablesfile_list));
                await RunMRFunctionAsync(PolicySystem, candidates, donors[0], Fields);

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
            await MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageType.Result, 500, 350);
            return;
        }

        public async void ValidatePolicyReport()
        {
            cancelToken = new CancellationTokenSource();
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            reqfields_option.IsEnabled = false;
            inputpanel.IsEnabled = false;
            inputpanel.CreateTableDescriptors();
            WriteToInfoBox("Policy validation report started on " + DateTime.Now.ToString());
            WriteToInfoBox(linebreak);

            try
            {
                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading allocation file...");
                // Validate the Policy
                var PolicySystem = new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value);
                await ValidatePolicyAsync(PolicySystem, inputpanel.screened_file.value, false);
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
        }

        public async void GenerateRequiredFields()
        {
            await SetupRun("0", "Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "requiredfields.csv");
            try
            {
                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading allocation file...");
                var Policy = await Task.Run(() => DeseralizePolicy(inputpanel.policy_file.value));
                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.derived_file.value))
                {
                    CancelOrWriteNextStep("Reading derived fields file...");
                    derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                }
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.screened_file.value))
                {
                    CancelOrWriteNextStep("Reading screened fields file...");
                    screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                }
                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.tables_file.value))
                {
                    CancelOrWriteNextStep("Reading tables file...");
                    tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                }
                CancelOrWriteNextStep("Creating list of required fields and levels...");
                var RequiredFields = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, CreateScreenedFields(screenedfile_list), tablesfile_list, OutputType.reqfields, cancelToken.Token));
                CancelOrWriteTableInfo();
                // Create candidate and donor tables and validate that all the required fields are present
                CancelOrWriteNextStep("Creating candidate table...");
                var cand_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.candidate_table, false, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                CancelOrWriteNextStep("Creating donor table...");
                var don_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.donor_table, false, null, cancelToken.Token));
                CancelOrWriteTableInfo();
                var cand_headers = await Task.Run(() => ReturnTableColumns(cand_table));
                var don_headers = await Task.Run(() => ReturnTableColumns(don_table));
                // Get field sources for the report
                var FieldList = await Task.Run(() => GetFieldSources(RequiredFields, cand_headers, don_headers, derivedfile_list));
                WriteRequiredFields(RequiredFields, FieldList, filepath);

                WriteToInfoBox("Required fields report written to " + filepath);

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

            var message = "The required field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + filepath;
            await MessageBox.Show(this, message, "Required Field Report Completed", MessageBox.MessageType.Result, 500, 350);
            return;
        }

        private async Task WriteAndShowErrorMessageAsync(string message)
        {
            var lastinfo = infobox.Text.Split(Environment.NewLine).SkipLast(1).TakeLast(1).First() + Environment.NewLine + Environment.NewLine;
            WriteToInfoBox(message);
            Log.Error(message);
            FinishRun();
            await MessageBox.Show(this, lastinfo + message, "Error:", MessageBox.MessageType.Error, 500, 350);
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
        private async Task SetUpLogger(string level)
        {
            if (level == "0")
            {
                Log.Logger = new LoggerConfiguration().CreateLogger();
                return;
            }

            try
            {
                var config = new ConfigurationBuilder()
                                .AddJsonFile("appsettings.json")
                                .Build();

                var infologpath = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "log", "infolog.txt");
                var fulllogpath = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "log", "fulllog.txt");

                var loggerconfig = new LoggerConfiguration()
                .ReadFrom.Configuration(config)
                .MinimumLevel.Information()
                .WriteTo.File(infologpath, restrictedToMinimumLevel: LogEventLevel.Information, rollingInterval: RollingInterval.Minute);

                if (level == "2")
                {
                    loggerconfig = loggerconfig.MinimumLevel.Debug();
                    loggerconfig = loggerconfig.WriteTo.File(fulllogpath, restrictedToMinimumLevel: LogEventLevel.Debug, rollingInterval: RollingInterval.Minute);
                }

                Log.Logger = loggerconfig.CreateLogger();

                Log.Information("Logging turned on with level {level} on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"), level);
            }
            catch (Exception e)
            {
                inputpanel.log_level = "0";
                Log.Logger = new LoggerConfiguration().CreateLogger();
                WriteToInfoBox(e.Message);
                var answer = await MessageBox.Show(this, e.Message + Environment.NewLine + "Continue?", "Logging Error", MessageBox.MessageType.ErrorContinue, 500, 350);
                if (answer == MessageBox.MessageBoxResult.No)
                {
                    cancelToken.Cancel();
                }
            }
        }

        private void WriteTableCreateInfo()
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
                                          , Dictionary<string, RequiredField> requiredfields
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
        private async Task RunMRFunctionAsync(PolicySystem policySystem, List<Candidate> candidates, Donor donor, Dictionary<string, IField> Fields)
        {
            candidates = await Task.Run(() => policySystem.RunMatchRun(candidates, donor, Fields, cancelToken.Token));
            cancelToken.Token.ThrowIfCancellationRequested();
            // if any candidates couldn't be matched because of null values, output them to file
            var null_cands = candidates.Where(x => x.MatchRunResults[donor.Id] is IMRResult.Null_Data).Select(x => x.Id).ToList();
            if (null_cands.Count > 0)
            {
                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                WriteToInfoBox("Candidates could not be matched due to null values");
                await Task.Run(() => WriteNullCandidateIDsToFile(null_cands, null_cands_output_file));
                WriteToInfoBox("Null candidate ids written to " + null_cands_output_file);
            }
            cancelToken.Token.ThrowIfCancellationRequested();
            // output the sorted candidates to file
            await Task.Run(() => policySystem.mrFunction.WriteCandidatesToFile(candidates, donor, Fields, inputpanel.output_type, inputpanel.output_file.value, cancelToken.Token));
        }

        /// <summary>
        /// Runs validation on policy, prints out any errors found and asks if the user wants to continue
        /// </summary>
        private async Task ValidatePolicyAsync(PolicySystem policySystem, string screenfile, bool matchrun)
        {
            WriteToInfoBox("Validating that the policy is complete and disjoint...");

            policySystem.ValidatePolicy(screenfile);
            if (!policySystem.validation_results.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(inputpanel.policy_file.value).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, policySystem.validation_results.Messages);

                if (policySystem.validation_results.Messages.Count <= 25)
                    WriteToInfoBox(string.Join(Environment.NewLine, policySystem.validation_results.Messages));
                else
                {
                    WriteToInfoBox(string.Join(Environment.NewLine, policySystem.validation_results.Messages.Take(24)));
                    WriteToInfoBox("...more than 25 lines in policy validation report.");
                }
                WriteToInfoBox(string.Format("Policy is invalid. The full report has been written to {0}", policydoc));

                if (matchrun)
                {
                    var lastinfo = infobox.Text.Split(Environment.NewLine).SkipLast(1).TakeLast(1).First() + Environment.NewLine + Environment.NewLine;
                    var answer = await MessageBox.Show(this, lastinfo + "Continue Matchrun?", "Error:", MessageBox.MessageType.ErrorContinue, 500, 350);
                    if (answer == MessageBox.MessageBoxResult.No)
                    {
                        cancelToken.Cancel();
                    }
                }
            }
        }

        private async Task SetupRun(string loglevel, string message)
        {
            cancelToken = new CancellationTokenSource();
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            reqfields_option.IsEnabled = false;
            validation_option.IsEnabled = false;
            clearform_option.IsEnabled = false;
            import_option.IsEnabled = false;
            inputpanel.IsEnabled = false;
            await SetUpLogger(loglevel);
            inputpanel.CreateTableDescriptors();
            WriteToInfoBox(message);
            WriteToInfoBox(linebreak);
        }
        
        private void FinishRun()
        {
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            runmr_button.IsVisible = true;
            stopmr_button.IsVisible = false;
            reqfields_option.IsEnabled = true;
            validation_option.IsEnabled = true;
            clearform_option.IsEnabled = true;
            import_option.IsEnabled = true;
            inputpanel.IsEnabled = true;
            query_info.Clear();
            loaded_tables.Clear();
            WriteToInfoBox(linebreak);
        }

        public static void WriteToInfoBox(string text)
        {
            infobox.Text += text;
            infobox.Text += Environment.NewLine;
            infobox.CaretIndex = int.MaxValue;
        }

        public void ExitMenuItem()
        {
            Environment.Exit(0);
        }

        public async void AboutMenuItemAsync()
        {
            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            var message =
                $"MRCalc Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} (Preview Release 2, 2/1/2021)." +
                Environment.NewLine + Environment.NewLine + Environment.NewLine +
                "MRCalc is one of a family of tools for studying the organ allocation system. " +
                "For more information, contact the Scientific Registry of Transplant Recipients at srtr@srtr.org." +
                Environment.NewLine + Environment.NewLine + Environment.NewLine +
                "Please do not distribute this preview release.";
            await MessageBox.ShowAbout(this, message, "About MRCalc",350, 400);
        }


        /// <summary>
        /// opens selected url. might have issues on OSX and Linux
        /// <a href="https://github.com/dotnet/runtime/issues/28005">bug</a>
        /// </summary>
        public void OpenDocumentation()
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "http://192.168.65.125/docs/develop/",
                UseShellExecute = true
            };
            Process.Start(psi);
        }

        public void ClearFormMenuItem()
        {
            inputpanel.ClearForm();
            Profiles.profileSelector.SelectedItem = Profiles.defaultprofile;
        }

        public async void ImportProfile()
        {
            OpenFileDialog file_selector = new OpenFileDialog
            {
                Title = "Select profile to import",
                AllowMultiple = false,
            };
            var filter = new FileDialogFilter
            {
                Name = "policy"
            };
            filter.Extensions.Add("json");
            file_selector.Filters.Add(filter);

            var file_selected = (await file_selector.ShowAsync((Window)this.GetVisualRoot())).FirstOrDefault();
            if (file_selected != null)
            {
                profilespanel.ImportNewProfiles(file_selected);
            }
        }
    }
}
