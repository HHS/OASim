using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Configuration;
using System.Reactive.Linq;
using System.IO;
using System.Collections.Generic;

namespace MatchRunGUI
{

    public class InputControl : UserControl
    {
        public class InputFile
        {
            public TextBox textbox { get; set; }
            public string value { get; set; }

            public InputFile(TextBox textbox, string value)
            {
                this.textbox = textbox;
                this.value = value;

                this.textbox.GetObservable(TextBox.TextProperty).Skip(1).Subscribe(input => UpdateValue(input));
            }

            private void UpdateValue(string input)
            {
                this.value = input;
                AddUpdateAppSettings(textbox.Name.Replace("_text",""), value);
                var run_button = Application.Current.MainWindow?.FindControl<Button>("runmr_button");
                var inputform = Application.Current.MainWindow?.FindControl<InputControl>("Inputs");
                CheckMRStatus(inputform, run_button);
            }
        }

        public InputFile policy_file { get; set; }
        public InputFile derived_file { get; set; }
        public InputFile screened_file { get; set; }
        public InputFile tables_file { get; set; }
        public InputFile candidate_file { get; set; }
        public InputFile donor_file { get; set; }
        public InputFile output_file { get; set; }
        public string log_level { get; set; }


        public InputControl()
        {
            this.InitializeComponent();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            SetUpForm();
            ReadSavedInput();
        }

        public static void CheckMRStatus(InputControl inputform, Button run_button)
        {
            if (run_button != null)
            {
                bool button_on = true;

                if (inputform.policy_file.value == "")
                    button_on = false;
                else if (inputform.derived_file.value == "")
                    button_on = false;
                else if (inputform.screened_file.value == "")
                    button_on = false;
                else if (inputform.tables_file.value == "")
                    button_on = false;
                else if (inputform.candidate_file.value == "")
                    button_on = false;
                else if (inputform.donor_file.value == "")
                    button_on = false;
                else if (inputform.output_file.value == "")
                    button_on = false;

                run_button.IsEnabled = button_on;

            }
        }

        private void ReadSavedInput()
        {
            try
            {
                var appSettings = ConfigurationManager.AppSettings;

                policy_file.textbox.Text = appSettings["policy"];
                derived_file.textbox.Text = appSettings["derived"];
                screened_file.textbox.Text = appSettings["screened"];
                tables_file.textbox.Text = appSettings["tables"];
                candidate_file.textbox.Text = appSettings["candidate"];
                donor_file.textbox.Text = appSettings["donor"];
                output_file.textbox.Text = appSettings["output"];
                log_level = appSettings["log_level"];

                this.FindControl<RadioButton>(log_level).IsChecked = true;
                SetLogInfo("log_info", log_level);
            }
            catch (Exception e)
            {
                Console.WriteLine("Error reading app settings " + e.Message);
            }
        }

        private void SetUpForm()
        {

            policy_file = new InputFile(this.FindControl<TextBox>("policy_text"), "");
            derived_file = new InputFile(this.FindControl<TextBox>("derived_text"), "");
            screened_file = new InputFile(this.FindControl<TextBox>("screened_text"), "");
            tables_file = new InputFile(this.FindControl<TextBox>("tables_text"), "");
            candidate_file = new InputFile(this.FindControl<TextBox>("candidate_text"), "");
            donor_file = new InputFile(this.FindControl<TextBox>("donor_text"), "");
            output_file = new InputFile(this.FindControl<TextBox>("output_text"), "");
            log_level = "0";
        }

        public void ClearForm()
        {
            policy_file.textbox.Text = "";
            derived_file.textbox.Text = "";
            screened_file.textbox.Text = "";
            tables_file.textbox.Text = "";
            candidate_file.textbox.Text = "";
            donor_file.textbox.Text = "";
            output_file.textbox.Text = "";
            this.FindControl<RadioButton>("0").IsChecked = true;
            SetLogInfo("log_info", "0");
        }

        public static void AddUpdateAppSettings(string key, string value)
        {
            try
            {
                var configFile = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var settings = configFile.AppSettings.Settings;
                if (settings[key] == null)
                {
                    settings.Add(key, value);
                }
                else
                {
                    settings[key].Value = value;
                }
                configFile.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection(configFile.AppSettings.SectionInformation.Name);
            }
            catch (ConfigurationErrorsException)
            {
                Console.WriteLine("Error writing app settings");
            }
        }

        public async void OnButtonClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name.Replace("button", "text"));
            await GetPath(textbox);
        }

        public async void OnDirectoryClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name.Replace("button", "text"));
            await GetDirectory(textbox);
        }

        public void ShowLogInfo(object sender, RoutedEventArgs e)
        {
            var loglevel = sender as RadioButton;
            this.log_level = loglevel.Name;
            AddUpdateAppSettings(loglevel.GroupName, loglevel.Name);
            SetLogInfo("log_info", loglevel.Name);
        }

        private void SetLogInfo(string logname, string loglevel)
        {
            var loginfo = this.FindControl<TextBlock>(logname);
            switch (loglevel)
            {
                case "0":
                    loginfo.Text = "";
                    break;
                case "1":
                    loginfo.Text = "Information: patient screening and matching";
                    break;
                case "2":
                    loginfo.Text = "Debug: Information and evaluation results";
                    break;
            }
        }

        public async Task<string> GetPath(TextBox textbox)
        {
            var selectedtextbox = textbox.Name.Replace("_text", "");
            OpenFileDialog file_selector = new OpenFileDialog
            {
                Title = "Select " + selectedtextbox,
                AllowMultiple = false,  
            };
            // set file select to yml unless its cand or donor data
            var dialog_filter = new FileDialogFilter { Name = "Policy Input", Extensions = { "yml" } };
            if (new[] {"candidate", "donor"}.Contains(selectedtextbox))
            {
                dialog_filter = new FileDialogFilter { Name = "Input Data", Extensions = { "csv", "txt" } };
            }
            file_selector.Filters.Add(dialog_filter);
            var file_selected = (await file_selector.ShowAsync((Window)this.GetVisualRoot())).FirstOrDefault();
            textbox.Text = file_selected;
            textbox.SetValue(ToolTip.TipProperty, file_selected);
            return textbox.Text;
        }

        public async Task<string> GetDirectory(TextBox textbox)
        {
            OpenFolderDialog folder_selector = new OpenFolderDialog
            {
                Title = "Select " + textbox.Name.Replace("_text", "")             
            };
            var folder_selected = await folder_selector.ShowAsync((Window)this.GetVisualRoot());
            textbox.Text = Path.Combine(folder_selected, "matchrun.csv");
            textbox.SetValue(ToolTip.TipProperty, folder_selected);
            return textbox.Text;
        }
    }
}
