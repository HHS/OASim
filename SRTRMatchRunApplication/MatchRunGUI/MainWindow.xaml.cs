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
using static MatchRunEngine.PolicyClass;
using static MatchRunEngine.Table;
using System.ComponentModel;

namespace MatchRunGUI
{
    public class MainWindow : Window
    {
        readonly string linebreak = new string('-', 100);
        public static InputControl inputpanel;
        public static Button runmr_button;
        public static Button stopmr_button;
        TextBox infobox;

        private BackgroundWorker backgroundWorker;

        public MainWindow()
        {
            InitializeComponent();
#if DEBUG
            this.AttachDevTools();
#endif
        }

        private async void InitializeComponent()
        {          
            AvaloniaXamlLoader.Load(this);

            backgroundWorker = new BackgroundWorker();
            backgroundWorker.WorkerSupportsCancellation = true;
            backgroundWorker.DoWork += RunMatchRun;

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
            string MRRassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MatchRunReader.FileReader)).GetName().Version.ToString();
            await WriteToInfoBoxAsync($"MatchRun GUI Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} and MatchRunReader Version {MRRassemblyVersion}");
            await WriteToInfoBoxAsync(linebreak);
        }

        public async void StopMatchRunAsync(object sender, RoutedEventArgs e)
        {
            if (!backgroundWorker.IsBusy)
            {
                backgroundWorker.CancelAsync();

                await WriteToInfoBoxAsync("Matchrun has been cancelled");
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => FinishRunAsync());
            }
        }

        public void MatchRunClick(object sender, RoutedEventArgs e)
        {
            backgroundWorker.RunWorkerAsync();
        }

        private async void RunMatchRun(object sender, DoWorkEventArgs e)
        {
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => SetupRunAsync());
            while (!backgroundWorker.CancellationPending)
            {
                try
                {
                    // create the Policy object from the policy_file
                    await WriteToInfoBoxAsync("Reading policy file...");
                    var Policy = await Task.Run(() => DeseralizePolicy(inputpanel.policy_file.value));
                    // read the derived fields file
                    await WriteToInfoBoxAsync("Reading derived fields file...");
                    var derivedfile_list = await Task.Run(() => DeseralizeDerivedInput(inputpanel.derived_file.value));
                    await WriteToInfoBoxAsync("Reading screened fields file...");
                    var screenedfile_list = await Task.Run(() => DeseralizeScreenedInput(inputpanel.screened_file.value));
                    await WriteToInfoBoxAsync("Reading tables file...");
                    var tablesfile_list = await Task.Run(() => DeseralizeTableInput(inputpanel.tables_file.value));
                    // create the required fields list from the Policy object
                    await WriteToInfoBoxAsync("Creating list of required fields and levels...");
                    var RequiredFields = await Task.Run(() => GetRequiredFields(Policy, derivedfile_list, screenedfile_list, tablesfile_list));
                    await WriteTableCreateInfoAsync();

                    // read the candidate and donor file headers to check if they have all the required fields
                    await WriteToInfoBoxAsync("Creating candidate table...");
                    var cand_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.candidate_table));
                    await WriteTableCreateInfoAsync();
                    await WriteToInfoBoxAsync("Creating donor table...");
                    var don_table = await Task.Run(() => BuildTableFromDescriptor(inputpanel.donor_table));
                    await WriteTableCreateInfoAsync();
                    var cand_headers = await Task.Run(() => ReturnTableColumns(cand_table));
                    var don_headers = await Task.Run(() => ReturnTableColumns(don_table));
                    await WriteToInfoBoxAsync("Validating that all required fields are present in input data...");
                    await ValidateReqFieldsAsync(cand_headers, don_headers, RequiredFields, derivedfile_list);

                    // create the set of Fields and Tables from the RequiredFieldsList
                    var FieldList = await Task.Run(() => CreateFields(RequiredFields, cand_headers, don_headers, derivedfile_list, tablesfile_list));
                    var ScreeenList = await Task.Run(() => CreateScreenedFields(screenedfile_list));
                    // create the candidate and donor lists
                    await WriteToInfoBoxAsync("Parsing candidate file...");
                    var candidates = await Task.Run(() => ParseCandidateTable(cand_table, RequiredFields));
                    await WriteToInfoBoxAsync("Parsing donor file...");
                    var donors = await Task.Run(() => ParseDonorTable(don_table, RequiredFields));

                    // run the matchrun to get the sorted list of candidates
                    await WriteToInfoBoxAsync("Running matchrun function...");
                    await RunMRFunctionAsync(Policy, candidates, donors[0], FieldList, ScreeenList);

                    await WriteToInfoBoxAsync("Matchrun completed");
                    if (inputpanel.log_level != "0")
                    {
                        await WriteToInfoBoxAsync("Log file written with level " + inputpanel.log_level);
                    }
                    await WriteToInfoBoxAsync("Matchrun file written to " + inputpanel.output_file.value);

                }
                catch (Exception ex)
                {
                    await WriteToInfoBoxAsync(ex.Message);
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => FinishRunAsync());
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(this, ex.Message, "Error:", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Error, 500, 350));
                    return;
                }

                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => FinishRunAsync());

                var message = "The matchrun has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + inputpanel.output_file.value;
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(this, message, "Matchrun Completed", MessageBox.MessageBoxButtons.Ok, MessageBox.MessageBoxType.Result, 500, 350));
                return;
            }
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

        public async Task WriteTableCreateInfoAsync()
        {
            foreach (var msg in query_info)
            {
                var runtime = Math.Round(msg.time, 4).ToString();
                var tabletype = "Query";
                if (!msg.name.Contains(".sql"))
                    tabletype = "File";

                var message = string.Format("   {0} {1} executed in {2} seconds, {3} rows read in", tabletype, msg.name, runtime, msg.rowcount);
                await WriteToInfoBoxAsync(message);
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
            // if any candidates couldn't be matched because of null values, output them to file
            if (mr_result.null_cand_ids.Count > 0)
            {
                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                await WriteToInfoBoxAsync("Candidates could not be matched due to null values");
                await Task.Run(() => WriteNullCandidateIDsToFile(mr_result.null_cand_ids.ToList(), null_cands_output_file));
                await WriteToInfoBoxAsync("Null candidate ids written to " + null_cands_output_file);
            }
            // output the sorted candidates to file
            await Task.Run(() => WriteCandidatesToFile(mr_result.parsed_candidates, inputpanel.output_file.value));
        }

        private async Task SetupRunAsync()
        {
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            // disable stop button for now
            stopmr_button.IsEnabled = false;
            inputpanel.IsEnabled = false;
            SetUpLogger(inputpanel.log_level);
            inputpanel.CreateTableDescriptors();
            await WriteToInfoBoxAsync("Matchrun started on " + DateTime.Now.ToString());
            await WriteToInfoBoxAsync(linebreak);
        }
        
        private async Task FinishRunAsync()
        {
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow);
            runmr_button.IsVisible = true;
            stopmr_button.IsVisible = false;
            inputpanel.IsEnabled = true;
            query_info.Clear();
            await WriteToInfoBoxAsync(linebreak);
        }

        public async Task WriteToInfoBoxAsync(string text)
        {
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                infobox.Text += text;
                infobox.Text += Environment.NewLine;
            });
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
