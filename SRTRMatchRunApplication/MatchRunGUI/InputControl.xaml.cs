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
using static MatchRunEngine.DescriptorClass;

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
                value = input;
                if (value == "")
                    textbox.SetValue(ToolTip.TipProperty, null);
                else
                    textbox.SetValue(ToolTip.TipProperty, value);

                AddUpdateAppSettings(textbox.Name.Replace("_text", ""), value);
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
        public InputFile candidate_query { get; set; }
        public InputFile candidate_dsn { get; set; }
        public InputFile donor_file { get; set; }
        public InputFile donor_query { get; set; }
        public InputFile donor_dsn { get; set; }
        public InputFile output_file { get; set; }

        public MatchRunEngine.ITableDescriptor candidate_table { get; set; }
        public MatchRunEngine.ITableDescriptor donor_table { get; set; }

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
                var cand_file_checked = inputform.FindControl<RadioButton>("candidate" + "_file").IsChecked;
                var don_file_checked = inputform.FindControl<RadioButton>("donor" + "_file").IsChecked;

                if (inputform.policy_file.value == "")
                    button_on = false;
                else if (inputform.derived_file.value == "")
                    button_on = false;
                else if (inputform.screened_file.value == "")
                    button_on = false;
                else if (inputform.tables_file.value == "")
                    button_on = false;
                else if ((cand_file_checked == true) && (inputform.candidate_file.value == ""))
                    button_on = false;
                else if ((cand_file_checked == false) && ((inputform.candidate_query.value == "") || (inputform.candidate_dsn.value == "")))
                    button_on = false;
                else if ((don_file_checked == true) && (inputform.donor_file.value == ""))
                    button_on = false;
                else if ((don_file_checked == false) && ((inputform.donor_query.value == "") || (inputform.donor_dsn.value == "")))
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
                candidate_query.textbox.Text = appSettings["candidate_query"];
                candidate_dsn.textbox.Text = appSettings["candidate_dsn"];
                donor_file.textbox.Text = appSettings["donor"];
                donor_query.textbox.Text = appSettings["donor_query"];
                donor_dsn.textbox.Text = appSettings["donor_dsn"];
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
            candidate_query = new InputFile(this.FindControl<TextBox>("candidate_query_text"), "");
            candidate_dsn = new InputFile(this.FindControl<TextBox>("candidate_dsn_text"), "");
            donor_file = new InputFile(this.FindControl<TextBox>("donor_text"), "");
            donor_query = new InputFile(this.FindControl<TextBox>("donor_query_text"), "");
            donor_dsn = new InputFile(this.FindControl<TextBox>("donor_dsn_text"), "");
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
            candidate_query.textbox.Text = "";
            candidate_dsn.textbox.Text = "";
            donor_file.textbox.Text = "";
            donor_query.textbox.Text = "";
            donor_dsn.textbox.Text = "";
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

        private void ShowCandInput(object sender, RoutedEventArgs e)
        {
            ShowCorrectSelector("candidate");
        }

        private void ShowDonInput(object sender, RoutedEventArgs e)
        {
            ShowCorrectSelector("donor");
        }

        private void ShowCorrectSelector(string type)
        {
            var dsn_label = this.FindControl<TextBlock>(type + "_dsn_label");
            var dsn_button = this.FindControl<Button>(type + "_dsn_button");
            var dsn_text = this.FindControl<TextBox>(type + "_dsn_text");

            var query_text = this.FindControl<TextBox>(type + "_query_text");
            var query_button = this.FindControl<Button>(type + "_query_button");
            var file_text = this.FindControl<TextBox>(type + "_text");
            var file_button = this.FindControl<Button>(type + "_button");


            var file_checked = this.FindControl<RadioButton>(type + "_file").IsChecked;

            if (file_checked == true)
            {
                dsn_label.IsVisible = false;
                dsn_button.IsVisible = false;
                dsn_text.IsVisible = false;

                query_text.IsVisible = false;
                query_button.IsVisible = false;
                file_text.IsVisible = true;
                file_button.IsVisible = true;
            }
            else
            {
                dsn_label.IsVisible = true;
                dsn_button.IsVisible = true;
                dsn_text.IsVisible = true;

                query_text.IsVisible = true;
                query_button.IsVisible = true;
                file_text.IsVisible = false;
                file_button.IsVisible = false;
            }

            var run_button = Application.Current.MainWindow?.FindControl<Button>("runmr_button");
            var inputform = Application.Current.MainWindow?.FindControl<InputControl>("Inputs");
            CheckMRStatus(inputform, run_button);
        }

        public void CreateTableDescriptors()
        {
            candidate_table = CreateTableDescriptor("candidate");
            donor_table = CreateTableDescriptor("donor");
        }

        private MatchRunEngine.ITableDescriptor CreateTableDescriptor(string type)
        {
            var file_checked = this.FindControl<RadioButton>(type + "_file").IsChecked;
            if (file_checked == true)
            {
                var file_text = this.FindControl<TextBox>(type + "_text").Text;
                return ReturnTableDescriptor(type, file_text);
            }
            else
            {
                var query_text = this.FindControl<TextBox>(type + "_query_text").Text;
                var dsn_text = this.FindControl<TextBox>(type + "_dsn_text").Text;
                return ReturnTableDescriptor("candidate", query_text, dsn_text);
            }
        }

        private async Task<string> GetPath(TextBox textbox)
        {
            var selectedtextbox = textbox.Name.Replace("_text", "");
            OpenFileDialog file_selector = new OpenFileDialog
            {
                Title = "Select " + selectedtextbox,
                AllowMultiple = false,  
            };
            file_selector.Filters.Add(ReturnDialogFilter(selectedtextbox));
            var file_selected = (await file_selector.ShowAsync((Window)this.GetVisualRoot())).FirstOrDefault();
            textbox.Text = file_selected;
            return textbox.Text;
        }

        private FileDialogFilter ReturnDialogFilter(string textbox)
        {
            var filter = new FileDialogFilter();
            if (textbox.Contains("dsn"))
            {
                filter.Name = "DSN File";
                filter.Extensions.Add("dsn");
            }
            else if (textbox.Contains("query"))
            {
                filter.Name = "SQL Query";
                filter.Extensions.Add("sql");
            }
            else if (new[] { "candidate", "donor" }.Contains(textbox))
            {
                filter.Name = "Input Data";
                filter.Extensions.AddRange(new[] { "csv", "txt" });
            }
            else
            {
                filter.Name = "Policy Input";
                filter.Extensions.Add("yml");
            }

            return filter;
        }

        private async Task<string> GetDirectory(TextBox textbox)
        {
            OpenFolderDialog folder_selector = new OpenFolderDialog
            {
                Title = "Select " + textbox.Name.Replace("_text", "")             
            };
            var folder_selected = await folder_selector.ShowAsync((Window)this.GetVisualRoot());
            textbox.Text = Path.Combine(folder_selected, "matchrun.csv");
            return textbox.Text;
        }
    }
}
