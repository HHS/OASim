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
using System.Threading;
using System.Diagnostics;
using Avalonia.VisualTree;
using System.Collections.Concurrent;
using Avalonia.Threading;
using MatchRunEngine;
using SimulationEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.RequiredField;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.FieldDescriptor;

namespace OASim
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
        public static StackPanel progresspanel;
        public int n_iter;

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
            progresspanel = this.FindControl<StackPanel>("progressbars");
            reqfields_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[0] as NativeMenuItem;
            validation_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;
            clearform_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[0] as NativeMenuItem;
            import_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;

            Closing += SaveInput;

            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            WriteToInfoBox($"OASim Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion}");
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

        public void StopSimulation(object sender, RoutedEventArgs e)
        {
            cancelToken.Cancel();
            stopmr_button.IsEnabled = false;
            WriteToInfoBox("Cancelling run...");
        }

        public async void RunSimulation(object sender, RoutedEventArgs e)
        {
            try
            {
                await SetupRunAsync(inputpanel.log_level, "Simulation started on " + DateTime.Now.ToString());
                cancelToken.Token.ThrowIfCancellationRequested();

                var stopwatch = new Stopwatch();
                stopwatch.Start();
                // deserialize derived fields and tables
                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.derived_file.value))
                {
                    WriteToInfoBox("Reading derived fields file...");
                    derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                }
                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.tables_file.value))
                {
                    WriteToInfoBox("Reading tables file...");
                    tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                }
                // create a new PolicySystem and validate it
                if (!string.IsNullOrEmpty(inputpanel.screened_file.value))
                    WriteToInfoBox("Creating policy system from policy file and screened fields file...");
                else
                    WriteToInfoBox("Creating policy system from policy file...");
                var mainPolicySystem = await Task.Run(() => new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value));
                await ValidatePolicyAsync(mainPolicySystem, inputpanel.screened_file.value, true);
                // create allocation system
                await CancelOrWriteNextStepAsync("Creating allocation system...");
                var mainallocationSystem = await Task.Run(() => new AllocationSystem(mainPolicySystem, inputpanel.placement_file.value, inputpanel.model_type));
                await CancelOrWriteNextStepAsync("Creating list of required fields and levels...");
                await Task.Run(() => mainallocationSystem.SetRequiredFields(derivedfile_list, tablesfile_list, inputpanel.output_type, cancelToken.Token));
                CancelOrWriteTableInfo();
                // set up iterations
                await CancelOrWriteNextStepAsync("Setting up iterations...");
                var allocation_results = new ConcurrentBag<(DateTime, string, string, string)>();
                var seed_selected = int.TryParse(inputpanel.random_seed.value, out int parsed_seed);
                var base_seed = seed_selected ? parsed_seed : Environment.TickCount;
                var cand_iterations = inputpanel.candidate_folder.value.Split(",");
                var don_iterations = inputpanel.donor_folder.value.Split(",");
                n_iter = Math.Max(cand_iterations.Length, don_iterations.Length);
                var iter_complete = 0;
                SetupProgressBars();
                var maingrid = progresspanel.Children[0] as Grid;
                var mainprogressbar = maingrid.Children[0] as ProgressBar;
                mainprogressbar.Maximum = n_iter;
                var mainprogresstext = maingrid.Children[1] as TextBlock;
                var tasks = new List<Task>();
                // if cutoff date is used, check if its valid and then set it
                DateTime? cutoff_date = null;
                if (!string.IsNullOrEmpty(inputpanel.cutoff_date.value))
                {
                    if (!DateTime.TryParse(inputpanel.cutoff_date.value, out var checkdate))
                    {
                        var error_message = $"Cutoff of {inputpanel.cutoff_date.value} is an invalid DateTime";
                        var answer = await MessageBox.Show(this, error_message + Environment.NewLine + "Continue?", "Cutoff Error", MessageBox.MessageType.ErrorContinue, 500, 350);
                        if (answer == MessageBox.MessageBoxResult.No)
                        {
                            cancelToken.Cancel();
                        }
                    }
                    else
                    {
                        cutoff_date = checkdate;
                        WriteToInfoBox($"Using cutoff date of {cutoff_date}");
                    }
                }
                for (int i = 0; i < n_iter; i++)
                {
                    var index = i;
                    tasks.Add(Task.Run(async () =>
                    {
                        // set up random seed
                        var seed = base_seed + index * 100;
                        Log.Information("Using random seed {@seed}", seed);
                        var random = new Random(seed);
                        await CancelOrWriteNextStepAsync(string.Format("Running iteration {0} with random seed {1}...", index + 1, seed));
                        // create policy and allocation systems for each iteration
                        var PolicySystem = new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value);
                        var allocationSystem = new AllocationSystem(PolicySystem, inputpanel.placement_file.value, inputpanel.model_type);
                        allocationSystem.SetRequiredFields(derivedfile_list, tablesfile_list, inputpanel.output_type, cancelToken.Token);                   
                        // Create candidate and donor tables and validate that all the required fields are present
                        var cand_tables = BuildTablesFromDirectory(cand_iterations.Length > 1 ? cand_iterations[index] : cand_iterations[0]);
                        var don_tables = BuildTablesFromDirectory(don_iterations.Length > 1 ? don_iterations[index] : don_iterations[0]);
                        var cand_headers = ReturnTableColumns(cand_tables);
                        var don_headers = ReturnTableColumns(don_tables);
                        await ValidateReqFieldsAsync(cand_headers, don_headers, allocationSystem.requiredFields, derivedfile_list);
                        // Create list of events and candidate info
                        var all_events = ParseEvents(cand_tables.Concat(don_tables).ToList(), allocationSystem.requiredFields);
                        var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, allocationSystem.requiredFields);
                        // select events before cutoff if one is used
                        if (cutoff_date != null)
                        {
                            all_events = all_events.Where(x => x.Event_datetime < cutoff_date).ToList();
                        }

                        // check that there are donor events
                        if (!all_events.Any(x => x is Don_Event))
                        {
                            var message = "No donor events found" + Environment.NewLine + Environment.NewLine;
                            var answer = await Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(this, message + "Continue Simulation?", "Warning:", MessageBox.MessageType.ErrorContinue, 500, 350));
                            if (answer == MessageBox.MessageBoxResult.No)
                            {
                                cancelToken.Cancel();
                            }
                        }
                        // clear tables
                        cand_tables.Clear();
                        don_tables.Clear();
                        // create fields
                        var Fields = CreateFields(allocationSystem.requiredFields, cand_headers, don_headers, derivedfile_list, tablesfile_list);
                        // run the simulation
                        await RunSimulationAsync(all_events, allocationSystem, candinfo, Fields, random, index + 1, allocation_results);
                        await Task.Run(() => iter_complete++);
                        await Dispatcher.UIThread.InvokeAsync(() => mainprogresstext.Text = string.Format("iterations: {0}/{1}", iter_complete, n_iter));
                        await Dispatcher.UIThread.InvokeAsync(() => mainprogressbar.Value = iter_complete);
                    }));
                }
                Task t = Task.WhenAll(tasks.ToArray());
                await t;
                stopwatch.Stop();

                WriteToInfoBox(string.Format("Simulation completed in {0} seconds on {1}", Math.Round(stopwatch.Elapsed.TotalSeconds, 4), DateTime.Now.ToString()));
                if (inputpanel.log_level != "0")
                {
                    WriteToInfoBox("Log file written with level " + inputpanel.log_level);
                }
                // output the sorted candidates to file     
                new FileInfo(inputpanel.output_file.value).Directory.Create();
                var sorted_results = allocation_results.OrderBy(x => int.Parse(x.Item2)).ThenBy(x => x.Item1);
                var alloc_strings = sorted_results.Select(y => string.Join(",", y.Item2, y.Item3, y.Item4)).Prepend("iteration,don_id,cand_id");
                File.WriteAllLines(inputpanel.output_file.value, alloc_strings);
                WriteToInfoBox("Simulation result file written to " + inputpanel.output_file.value);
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

            var message = "The simulation has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + inputpanel.output_file.value;
            await MessageBox.Show(this, message, "Simulation Completed", MessageBox.MessageType.Result, 500, 350);

            return;
        }

        /// <summary>
        /// Runs the simulation, writes out candidates that couldnt be matched (if any),
        /// and writes the candidates to file
        /// </summary>
        private async Task RunSimulationAsync(List<IEvent> all_events, AllocationSystem allocationSystem, Dictionary<string, Candidate> candidates, Dictionary<string, IField> Fields, Random random, int iteration, ConcurrentBag<(DateTime, string, string, string)> allocation_results)
        {
            var iter_total_events = all_events.Count();
            var event_progress = (double)1 / iter_total_events;
            var update_progress = Math.Ceiling((double)iter_total_events / 100);
            var progressgrid = progresspanel.Children[iteration] as Grid;
            var progressbar = progressgrid.Children[0] as ProgressBar;
            var progresstext = progressgrid.Children[1] as TextBlock;
            await Dispatcher.UIThread.InvokeAsync(() => progressbar.Maximum = 1);
            for (int i = 0; i < iter_total_events; i++)
            {
                if (i % update_progress == 0)
                {
                    await Dispatcher.UIThread.InvokeAsync(() => progresstext.Text = string.Format("iteration {0}, event {1}/{2}", iteration, i + 1, iter_total_events));
                    await Dispatcher.UIThread.InvokeAsync(() => progressbar.Value = (i + 1) * event_progress);
                }

                var update = all_events[i];
                if (update is Don_Event)
                {
                    var donor = (update as Don_Event).CreateDonor();
                    Log.Information(string.Format("Donor event for id {0} at {1}", update.Id, update.Event_datetime));
                    var (cand_id, null_cand_ids) = await Task.Run(() => allocationSystem.Allocate(ReturnEligibleCandidates(candidates, update.Event_datetime), donor, Fields, random, cancelToken.Token));
                    // add to output
                    allocation_results.Add((update.Event_datetime, iteration.ToString(), donor.Id, cand_id));
                    // if any candidates couldn't be matched because of null values, output them to file
                    if (null_cand_ids.Count > 0)
                    {
                        var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                        //CancelOrWriteNextStep("Candidates could not be matched due to null values");
                        WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                        //CancelOrWriteNextStep("Null candidate ids written to " + null_cands_output_file);
                    }
                    // if organ was placed, set the candidate as transplanted
                    if (cand_id != null)
                    {
                        candidates[cand_id].Transplanted = true;
                    }
                }
                else if (update is Cand_Event && !(candidates[update.Id].Transplanted))
                {
                    Log.Information(string.Format("Candidate event for id {0} at {1}", update.Id, update.Event_datetime));
                    await Task.Run(() => (update as Cand_Event).UpdateCand(candidates[update.Id]));
                }
                cancelToken.Token.ThrowIfCancellationRequested();
            }
            await Dispatcher.UIThread.InvokeAsync(() => progresstext.Text = string.Format("iteration {0} completed", iteration));
        }

        public async void ValidatePolicyReport()
        {
            cancelToken = new CancellationTokenSource();
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            reqfields_option.IsEnabled = false;
            inputpanel.IsEnabled = false;
            WriteToInfoBox("Policy validation report started on " + DateTime.Now.ToString());
            WriteToInfoBox(linebreak);

            try
            {
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.screened_file.value))
                {
                    await CancelOrWriteNextStepAsync("Reading screened fields file...");
                    screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                }
                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading allocation file...");
                //var Policy = await Task.Run(() => DeseralizePolicy(inputpanel.policy_file.value));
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
            await SetupRunAsync("0", "Required fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "requiredfields.csv");
            try
            {
                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading allocation file...");
                var Policy = await Task.Run(() => DeseralizePolicy(inputpanel.policy_file.value));
                var derivedfile_list = new List<IDerivedFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.derived_file.value))
                {
                    await CancelOrWriteNextStepAsync("Reading derived fields file...");
                    derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                }
                var screenedfile_list = new List<ExpressionFieldDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.screened_file.value))
                {
                    await CancelOrWriteNextStepAsync("Reading screened fields file...");
                    screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                }
                var tablesfile_list = new List<ITableDescriptor>();
                if (!string.IsNullOrWhiteSpace(inputpanel.tables_file.value))
                {
                    await CancelOrWriteNextStepAsync("Reading tables file...");
                    tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                }
                await CancelOrWriteNextStepAsync("Creating list of required fields and levels...");
                var RequiredFields = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, CreateScreenedFields(screenedfile_list), tablesfile_list, OutputType.reqfields, cancelToken.Token));
                CancelOrWriteTableInfo();
                // Create candidate and donor tables and validate that all the required fields are present
                await CancelOrWriteNextStepAsync("Creating candidate table...");
                var cand_table = await Task.Run(() => BuildTablesFromDirectory(inputpanel.candidate_folder.value.Split(",").First()));
                CancelOrWriteTableInfo();
                await CancelOrWriteNextStepAsync("Creating donor table...");
                var don_table = await Task.Run(() => BuildTablesFromDirectory(inputpanel.donor_folder.value.Split(",").First()));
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

        private async Task CancelOrWriteNextStepAsync(string message)
        {
            cancelToken.Token.ThrowIfCancellationRequested();
            await Dispatcher.UIThread.InvokeAsync(() => WriteToInfoBox(message));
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
        /// if not writes the missing fields out and quits simulation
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
                    var answer = await MessageBox.Show(this, lastinfo + "Continue Simulation?", "Error:", MessageBox.MessageType.ErrorContinue, 500, 350);
                    if (answer == MessageBox.MessageBoxResult.No)
                    {
                        cancelToken.Cancel();
                    }
                }
            }
        }

        private async Task SetupRunAsync(string loglevel, string message)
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
            WriteToInfoBox(message);
            WriteToInfoBox(linebreak);
        }

        private void SetupProgressBars()
        {
            var iter_progress = new List<Grid>();
            // add main progress bar
            var main_grid = new Grid();
            var mainbar = new ProgressBar();
            mainbar.Classes.Add("progress");
            var maintext = new TextBlock();
            maintext.Text = string.Format("iterations: {0}/{1}", 0, n_iter);
            maintext.Classes.Add("progress_text");
            main_grid.Children.Add(mainbar);
            main_grid.Children.Add(maintext);
            main_grid.IsVisible = true;
            iter_progress.Add(main_grid);
            // create progress bars for iterations
            for (int i = 0; i < n_iter; i++)
            {
                var iter_grid = new Grid();
                var bar = new ProgressBar();
                bar.Classes.Add("iterprogress");
                var text = new TextBlock();
                text.Classes.Add("progress_text");
                text.Text = "setting up iteration " + (i + 1);
                iter_grid.Children.Add(bar);
                iter_grid.Children.Add(text);
                iter_grid.IsVisible = true;
                iter_progress.Add(iter_grid);
            }
            progresspanel.Children.Clear();
            progresspanel.Children.AddRange(iter_progress);
            // display progress bars
            inputpanel.IsVisible = false;
            progresspanel.IsVisible = true;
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
            inputpanel.IsVisible = true;
            progresspanel.IsVisible = false;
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
                $"OASim Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} (Preview Release 2, 2/1/2021)." +
                Environment.NewLine + Environment.NewLine + Environment.NewLine +
                "OASim is one of a family of tools for studying the organ allocation system. " +
                "For more information, contact the Scientific Registry of Transplant Recipients at srtr@srtr.org." +
                Environment.NewLine + Environment.NewLine + Environment.NewLine +
                "Please do not distribute this preview release.";
            await MessageBox.ShowAbout(this, message, "About OASim",350, 400);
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
