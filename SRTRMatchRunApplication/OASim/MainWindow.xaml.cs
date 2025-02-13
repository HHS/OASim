using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.Configuration;
using Serilog;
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
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.TableCache;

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

        public static SimulationSystem system { get; set; }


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
            string SMEassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(AllocationSystem)).GetName().Version.ToString();
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            WriteToInfoBox($"OASim {GUIassemblyVersion} (SimulationEngine {SMEassemblyVersion}, MatchRunEngine {MREassemblyVersion}, {FrameworkVersion})");
            WriteToInfoBox(linebreak);

            try
            {
                profilespanel.SetUpProfiles();
            }
            catch (Exception)
            {
                Profiles.BackupProfile();
                profilespanel.SetUpProfiles();
                var message = "Error reading profiles.json file. It has been backed up in the AppData directory.";
                WriteToInfoBox(message);
                MessageBox.Show(this, message, "Error:", MessageBox.MessageType.Error, 500, 350);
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

                // create iterations
                var iteration_inputs = new List<IterationInputs>();
                foreach (var iter in inputpanel.Iterations)
                {
                    var iteration = new IterationInputs
                    {
                        Candidate_Folder = iter.Cand_Folder,
                        Donor_Folder = iter.Don_Folder
                    };
                    iteration_inputs.Add(iteration);
                }
                n_iter = iteration_inputs.Count;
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
                int? random_seed = null;
                var parse_seed = int.TryParse(inputpanel.random_seed.value, out var parsed_seed);
                if (parse_seed)
                {
                    random_seed = parsed_seed;
                }
                // create simulationinputs
                var inputs = new SimulationInputs
                {
                    Metapolicy_File = inputpanel.metapolicy_file.value,
                    Random_Seed = random_seed,
                    Cutoff_Date = cutoff_date,
                    Iterations = iteration_inputs
                };
                // create simulationsystem
                WriteToInfoBox("Creating Simulation System...");
                system = await Task.Run(() => new SimulationSystem(inputs, cancelToken.Token));
                // validate the policy
                if (inputpanel.validate_policy) await ValidatePolicyAsync(system, true);
                // set the required fields
                WriteToInfoBox("Setting the required fields...");
                await Task.Run(() => system.SetRequiredFields());
                await CancelOrWriteTableInfo();
                // validate each iteration
                WriteToInfoBox("Validating that each iteration contains the required fields...");
                var validation_results = system.ValidateIterations();
                if (validation_results.Any(x => !x.valid))
                {
                    var missing_message = "Error: The following iterations are missing required fields: ";
                    foreach (var (iteration, valid, missingfields) in validation_results.Where(x => !x.valid))
                    {
                        missing_message += Environment.NewLine + $"Iteration {iteration + 1} : ";
                        foreach (var field in missingfields)
                        {
                            missing_message += Environment.NewLine + field;
                        }
                        missing_message += Environment.NewLine;
                    }
                    throw new Exception(missing_message);
                }
                // set up the iterations
                WriteToInfoBox("Setting up iterations...");
                system.SetUpSystem();

                var allocation_results = new ConcurrentBag<(DateTime, string, string, string)>();               
                var iter_complete = 0;
                SetupProgressBars();
                var maingrid = progresspanel.Children[0] as Grid;
                var mainprogressbar = maingrid.Children[0] as ProgressBar;
                mainprogressbar.Maximum = n_iter;
                var mainprogresstext = maingrid.Children[1] as TextBlock;
                var tasks = new List<Task>();

                for (int i = 0; i < n_iter; i++)
                {
                    var index = i;
                    tasks.Add(Task.Run(async () =>
                    {
                        var iteration = system.Iterations[index];
                        await Task.Run(() => iteration.CreateData(system.RequiredFields, system.CutoffDate));
                        await CancelOrWriteTableInfo();
                        // write a warning if there are ineligible candidates
                        var ineligible_cands = iteration.Candidates.Count(x => x.Value.Eligibility_date == null);
                        if (ineligible_cands > 0) {
                            var message = $"Warning: {ineligible_cands} candidates in iteration {index + 1} are ineligible";
                            await CancelOrWriteNextStepAsync(message);
                        }
                        // check that there are donor events
                        if (!iteration.Events.Any(x => x is Don_Event))
                        {
                            var message = "No donor events found" + Environment.NewLine + Environment.NewLine;
                            var answer = await Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(this, message + "Continue Simulation?", "Warning:", MessageBox.MessageType.ErrorContinue, 500, 350));
                            if (answer == MessageBox.MessageBoxResult.No)
                            {
                                cancelToken.Cancel();
                            }
                        }
                        // run the simulation
                        Log.Information($"Iteration {0} using random seed {1}", iteration.Index + 1, iteration.Random_Seed);
                        await CancelOrWriteNextStepAsync(string.Format("Running iteration {0} with random seed {1}...", iteration.Index + 1, iteration.Random_Seed));
                        await RunSimulationAsync(iteration, inputpanel.output_file.value, inputpanel.output_offers);
                        await Task.Run(() => iter_complete++);
                        await Dispatcher.UIThread.InvokeAsync(() => mainprogresstext.Text = string.Format("iterations: {0}/{1}", iter_complete, n_iter));
                        await Dispatcher.UIThread.InvokeAsync(() => mainprogressbar.Value = iter_complete);
                    }));
                }
                Task t = Task.WhenAll(tasks.ToArray());
                await t;
                stopwatch.Stop();
                var elapsedtime = string.Format("{0:00}:{1:00}:{2:00}", stopwatch.Elapsed.TotalHours, stopwatch.Elapsed.Minutes, stopwatch.Elapsed.Seconds);
                WriteToInfoBox(string.Format("Simulation completed in {0} on {1}", elapsedtime, DateTime.Now.ToString()));
                if (inputpanel.log_level != "0")
                {
                    WriteToInfoBox("Log file written with level " + inputpanel.log_level);
                }
                // output the sorted candidates to file     
                var (output, output_offers, preplacement_output) = system.WriteSimulationResults(inputpanel.output_file.value, inputpanel.output_offers);

                var message = "The simulation has been completed" + Environment.NewLine + Environment.NewLine;

                if (output != Path.GetFullPath(inputpanel.output_file.value))
                {
                    WriteToInfoBox($"Error writing to {inputpanel.output_file.value}");
                    WriteToInfoBox($"File written to {output}");
                    message += $"Error writing to {inputpanel.output_file.value}.{Environment.NewLine}{Environment.NewLine}The file has been written to the {output}";
                }
                else 
                {
                    WriteToInfoBox($"Simulation result file written to {output}");
                    message += $"Output written to: {output}";
                }

                if (inputpanel.output_offers)
                {
                    WriteToInfoBox($"Output offers written to {output_offers}");
                    WriteToInfoBox($"Preplacement offers written to {preplacement_output}");
                    message += $"{Environment.NewLine}{Environment.NewLine}Output offers written to {output_offers}";
                    message += $"{Environment.NewLine}{Environment.NewLine}Preplacement written to {preplacement_output}";
                }

                FinishRun();
                await MessageBox.Show(this, message, "Simulation Completed", MessageBox.MessageType.Result, 500, 350);

                return;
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
        }

        /// <summary>
        /// Runs the simulation, writes out candidates that couldnt be matched (if any),
        /// and writes the candidates to file
        /// </summary>
        private async Task RunSimulationAsync(AllocationSystem allocationSystem, string output_file, bool output_offers)
        {
            var don_events = allocationSystem.Events.Count(x => x is Don_Event);
            var progressgrid = progresspanel.Children[allocationSystem.Index + 1] as Grid;
            var progressbar = progressgrid.Children[0] as ProgressBar;
            var progresstext = progressgrid.Children[1] as TextBlock;
            await Dispatcher.UIThread.InvokeAsync(() => progressbar.Maximum = don_events);
            async void ReportProgressAsync(int value)
            {
                await Dispatcher.UIThread.InvokeAsync(() => progresstext.Text = string.Format("iteration {0}, donor event {1}/{2}", allocationSystem.Index + 1, value, don_events));
                if (value != 0) await Dispatcher.UIThread.InvokeAsync(() => progressbar.Value++);
            }
            var progressIndicator = new Progress<int>(ReportProgressAsync);
            await allocationSystem.RunSimulationAsync(output_file, output_offers, progressIndicator);
            await Dispatcher.UIThread.InvokeAsync(() => progresstext.Text = string.Format("iteration {0} completed", allocationSystem.Index + 1));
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
                WriteToInfoBox("Disabled for now");
                /*
                // create simulationsystem
                WriteToInfoBox("Creating Simulation System...");
                var system = new SimulationSystem
                {
                    PolicySystem = new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value),
                    Inputs = new SimulationInputs()
                };
                system.Inputs.Screened_File = inputpanel.screened_file.value;
                system.Inputs.Policy_File = inputpanel.policy_file.value;
                // validate the policy
                var result = await ValidatePolicyAsync(system, false);
                if (result)
                {
                    WriteToInfoBox("Policy is valid");
                }*/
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
                // create iterations
                var iteration_inputs = new List<IterationInputs>();
                foreach (var iter in inputpanel.Iterations)
                {
                    var iteration = new IterationInputs
                    {
                        Candidate_Folder = iter.Cand_Folder,
                        Donor_Folder = iter.Don_Folder
                    };
                    iteration_inputs.Add(iteration);
                }
                n_iter = iteration_inputs.Count;
                // create simulationinputs
                var inputs = new SimulationInputs
                {
                    Metapolicy_File = inputpanel.metapolicy_file.value,
                    Iterations = iteration_inputs
                };
                // create simulationsystem
                WriteToInfoBox("Creating Simulation System...");
                system = await Task.Run(() => new SimulationSystem(inputs));
                // write report
                await Task.Run(() => system.WriteReqFieldReport(filepath));
                await CancelOrWriteTableInfo();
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

        private async Task CancelOrWriteTableInfo()
        {
            cancelToken.Token.ThrowIfCancellationRequested();
            await Dispatcher.UIThread.InvokeAsync(() => WriteTableCreateInfo());
        }

        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        private async Task SetUpLogger(string level)
        {
            if (level == "0")
            {
                Log.Logger = new LoggerConfiguration().MinimumLevel.Warning().CreateLogger();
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
                .WriteTo.File(infologpath, restrictedToMinimumLevel: LogEventLevel.Information, rollingInterval: RollingInterval.Minute, retainedFileCountLimit: 120);

                if (level == "2") 
                {
                    loggerconfig = loggerconfig.MinimumLevel.Debug();
                    loggerconfig = loggerconfig.WriteTo.File(fulllogpath, restrictedToMinimumLevel: LogEventLevel.Debug, rollingInterval: RollingInterval.Minute, retainedFileCountLimit: 120);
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
        /// Runs validation on policy, prints out any errors found and asks if the user wants to continue
        /// </summary>
        private async Task<bool> ValidatePolicyAsync(SimulationSystem system, bool matchrun)
        {
            WriteToInfoBox("Validating that the policy is complete and disjoint...");

            var results = system.ValidatePolicy();
            foreach (var (name, result) in results)
            {
                if (!result.All_Rules_Valid)
                {
                    var directory = Path.Combine(new FileInfo(inputpanel.metapolicy_file.value).Directory.ToString(), "policy_validation");
                    Directory.CreateDirectory(directory);
                    var policydoc = Path.Combine(directory, name + "_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                    File.WriteAllLines(policydoc, result.Messages);

                    if (result.Messages.Count <= 25)
                        WriteToInfoBox(string.Join(Environment.NewLine, result.Messages));
                    else
                    {
                        WriteToInfoBox(string.Join(Environment.NewLine, result.Messages.Take(24)));
                        WriteToInfoBox("...more than 25 lines in policy validation report.");
                    }
                    WriteToInfoBox(string.Format("{0} policy is invalid. The full report has been written to {1}", name, policydoc));

                    if (matchrun)
                    {
                        var lastinfo = infobox.Text.Split(Environment.NewLine).SkipLast(1).TakeLast(1).First() + Environment.NewLine + Environment.NewLine;
                        var answer = await MessageBox.Show(this, lastinfo + "Continue Simulation?", "Error:", MessageBox.MessageType.ErrorContinue, 500, 350);
                        if (answer == MessageBox.MessageBoxResult.No)
                        {
                            cancelToken.Cancel();
                            return false;
                        }
                    }
                }
            }

            // clear validation messages if run continues 
            foreach (var policy in system.Metapolicy.PolicySystems.Values)
            {
                policy.Validation_results.Messages.Clear();
            }

            return true;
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
            id_tables.Clear();
            match_tables.Clear();
            system = null;
            WriteToInfoBox(linebreak);

            GC.Collect();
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
            string SMEassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(AllocationSystem)).GetName().Version.ToString();
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            var message =
                $"OASim Version {GUIassemblyVersion}, using SimulationEngine Version {SMEassemblyVersion} and MatchRunEngine Version {MREassemblyVersion} (development build)." +
                Environment.NewLine + Environment.NewLine +
                $"Execution framework: {FrameworkVersion}." +
                Environment.NewLine + Environment.NewLine +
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

            var selector = await file_selector.ShowAsync((Window)this.GetVisualRoot());
            if (selector != null)
            {
                profilespanel.ImportNewProfiles(selector.FirstOrDefault());
            }
        }
    }
}
