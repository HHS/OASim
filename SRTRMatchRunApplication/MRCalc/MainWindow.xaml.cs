using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using System;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using MatchRunEngine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.TableCache;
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
        public static NativeMenuItem fields_option;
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
            fields_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;
            validation_option = (NativeMenu.GetMenu(this).Items[1] as NativeMenuItem).Menu.Items[2] as NativeMenuItem;
            clearform_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[0] as NativeMenuItem;
            import_option = (NativeMenu.GetMenu(this).Items[0] as NativeMenuItem).Menu.Items[1] as NativeMenuItem;

            Closing += SaveInput;

            string GUIassemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
            string MREassemblyVersion = System.Reflection.Assembly.GetAssembly(typeof(MRFunction)).GetName().Version.ToString();
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            WriteToInfoBox($"MRCalc Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} ({FrameworkVersion})");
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
            inputpanel.CheckMRStatus(runmr_button, reqfields_option, fields_option, validation_option);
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

                // Create inputs for match run system
                var inputs = new MatchRunInputs
                {
                    Policy_File = inputpanel.policy_file.value,
                    Derived_File = inputpanel.derived_file.value,
                    Screened_File = inputpanel.screened_file.value,
                    Tables_File = inputpanel.tables_file.value,
                    CandidateDescriptor = inputpanel.candidate_table,
                    DonorDescriptor = inputpanel.donor_table
                };
                CancelOrWriteNextStep("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs, cancelToken.Token);
                if (inputpanel.validate_policy) await ValidatePolicyAsync(system, true);
                CancelOrWriteNextStep("Parsing tables and creating the list of required fields and levels...");
                await Task.Run(() => system.SetRequiredFieldsAndParseTables());
                CancelOrWriteTableInfo();
                WriteToInfoBox("Validating that all required fields are present in input data...");
                await ValidateReqFieldsAsync(system);
                // Run the matchrun
                CancelOrWriteNextStep("Running the matchrun...");
                await RunMRFunctionAsync(system);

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
            fields_option.IsEnabled = false;
            inputpanel.IsEnabled = false;
            inputpanel.CreateTableDescriptors();
            WriteToInfoBox("Policy validation report started on " + DateTime.Now.ToString());
            WriteToInfoBox(linebreak);

            try
            {
                // Read in policy and field information and create a list of Required Fields and levels
                WriteToInfoBox("Reading allocation file...");
                // Validate the Policy
                var system = new MatchRunSystem
                {
                    PolicySystem = new PolicySystem(inputpanel.policy_file.value, inputpanel.screened_file.value),
                    Inputs = new MatchRunInputs()
                };
                system.Inputs.Screened_File = inputpanel.screened_file.value;
                system.Inputs.Policy_File = inputpanel.policy_file.value;
                var result = await ValidatePolicyAsync(system, false);
                if (result)
                {
                    WriteToInfoBox("Policy is valid");
                }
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
                // Create inputs for match run system
                var inputs = new MatchRunInputs
                {
                    Policy_File = inputpanel.policy_file.value,
                    Derived_File = inputpanel.derived_file.value,
                    Screened_File = inputpanel.screened_file.value,
                    Tables_File = inputpanel.tables_file.value,
                    CandidateDescriptor = inputpanel.candidate_table,
                    DonorDescriptor = inputpanel.donor_table
                };
                CancelOrWriteNextStep("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs, cancelToken.Token);
                // Prepare the report
                CancelOrWriteNextStep("Preparing report...");
                await Task.Run(() => system.WriteReqFieldReport(filepath));
                CancelOrWriteTableInfo();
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

        public async void GenerateFields()
        {
            await SetupRun("0", "Fields report started on " + DateTime.Now.ToString());
            var filepath = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "fields.csv");
            try
            {
                // Create inputs for match run system
                var inputs = new MatchRunInputs
                {
                    Policy_File = inputpanel.policy_file.value,
                    Derived_File = inputpanel.derived_file.value,
                    Screened_File = inputpanel.screened_file.value,
                    Tables_File = inputpanel.tables_file.value,
                    CandidateDescriptor = inputpanel.candidate_table,
                    DonorDescriptor = inputpanel.donor_table
                };
                CancelOrWriteNextStep("Creating MatchRun System...");
                var system = new MatchRunSystem(inputs, cancelToken.Token);
                // Prepare the report
                CancelOrWriteNextStep("Preparing report...");
                await Task.Run(() => system.WriteFieldReport(filepath));
                CancelOrWriteTableInfo();
                WriteToInfoBox("Fields report written to " + filepath);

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

            var message = "The field report has been completed" + Environment.NewLine + Environment.NewLine + "Output written to: " + filepath;
            await MessageBox.Show(this, message, "Field Report Completed", MessageBox.MessageType.Result, 500, 350);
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
        private async Task ValidateReqFieldsAsync(MatchRunSystem system)
        {
            var (valid, missingfields) = await Task.Run(() => system.ValidateFields());
            if (!valid)
            {
                var missing_message = "Error: The following required fields are missing: ";
                foreach (var field in missingfields)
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
        private async Task RunMRFunctionAsync(MatchRunSystem system)
        {
            var candidates = await Task.Run(() => system.RunMatchRun());
            cancelToken.Token.ThrowIfCancellationRequested();
            // if any candidates couldn't be matched because of null values, output them to file
            var null_cands = candidates.Where(x => x.MatchRunResult is Null_Data).Select(x => x.Id).ToList();
            if (null_cands.Count > 0)
            {
                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(inputpanel.output_file.value), "null_candidates.csv");
                WriteToInfoBox("Candidates could not be matched due to null values");
                await Task.Run(() => WriteNullCandidateIDsToFile(null_cands, system.Donors[0].Id, null_cands_output_file));
                WriteToInfoBox("Null candidate ids written to " + null_cands_output_file);
            }
            cancelToken.Token.ThrowIfCancellationRequested();
            // output the sorted candidates to file
            await Task.Run(() => system.WriteCandsToFile(inputpanel.output_file.value));
        }

        /// <summary>
        /// Runs validation on policy, prints out any errors found and asks if the user wants to continue
        /// </summary>
        private async Task<bool> ValidatePolicyAsync(MatchRunSystem system, bool matchrun)
        {
            WriteToInfoBox("Validating that the policy is complete and disjoint...");
            var result = system.ValidatePolicy();
            if (!result.All_Rules_Valid)
            {
                var directory = Path.Combine(new FileInfo(system.Inputs.Policy_File).Directory.ToString(), "policy_validation");
                Directory.CreateDirectory(directory);
                var policydoc = Path.Combine(directory, "policy_validation_errors_" + DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".txt");
                File.WriteAllLines(policydoc, result.Messages);

                if (result.Messages.Count <= 25)
                    WriteToInfoBox(string.Join(Environment.NewLine, result.Messages));
                else
                {
                    WriteToInfoBox(string.Join(Environment.NewLine, result.Messages.Take(24)));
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
                return false;
            }
            return true;
        }

        private async Task SetupRun(string loglevel, string message)
        {
            cancelToken = new CancellationTokenSource();
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait);
            runmr_button.IsVisible = false;
            stopmr_button.IsVisible = true;
            reqfields_option.IsEnabled = false;
            fields_option.IsEnabled = false;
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
            fields_option.IsEnabled = true;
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
            string FrameworkVersion = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            var message =
                $"MRCalc Version {GUIassemblyVersion}, using MatchRunEngine Version {MREassemblyVersion} (development build)." +
                Environment.NewLine + Environment.NewLine + 
                $"Execution framework: {FrameworkVersion}" +
                Environment.NewLine + Environment.NewLine + 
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
            OpenFileDialog file_selector = new()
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
                try
                {
                    profilespanel.ImportNewProfiles(selector.FirstOrDefault());
                }
                catch (Exception e)
                {
                    var message = "Error importing profile:" + Environment.NewLine + Environment.NewLine + e?.Message;
                    WriteToInfoBox(message);
                    await MessageBox.Show(this, message, "Error:", MessageBox.MessageType.Error, 500, 350);
                }
            }
        }
    }
}
