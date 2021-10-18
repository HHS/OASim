using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Reactive.Linq;
using System.IO;
using static MatchRunEngine.TableDescriptor;
using static MRCalc.InputModel;
using static MatchRunEngine.MRFunction;

namespace MRCalc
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
                this.textbox.PointerEnter += SetTooltip;
            }

            private void SetTooltip(object sender, RoutedEventArgs e)
            {
                if (value == "")
                    textbox.SetValue(ToolTip.TipProperty, null);
                else
                    textbox.SetValue(ToolTip.TipProperty, value);
            }

            private void UpdateValue(string input)
            {
                value = input;
                MainWindow.inputpanel.CheckMRStatus(MainWindow.runmr_button, MainWindow.reqfields_option, MainWindow.validation_option);
                Profiles.DisplayUnsavedChanges();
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

        public string log_level = "0";

        public OutputType output_type = OutputType.standard;

        public RadioButton cand_file_checker { get; set; }
        public RadioButton don_file_checker { get; set; }

        public InputControl()
        {
            AvaloniaXamlLoader.Load(this);
            SetUpForm();
        }

        public void CheckMRStatus(Button run_button, NativeMenuItem req_option, NativeMenuItem validation_option)
        {
            bool reports = true;
            bool validation = true;

            if (policy_file.value == "")
            {
                reports = false;
                validation = false;
            }
            else if ((cand_file_checker.IsChecked == true) && (string.IsNullOrEmpty(candidate_file.value)))
                reports = false;
            else if ((cand_file_checker.IsChecked == false) && (string.IsNullOrEmpty((candidate_query.value)) || string.IsNullOrEmpty((candidate_dsn.value))))
                reports = false;
            else if ((don_file_checker.IsChecked == true) && (string.IsNullOrEmpty(donor_file.value)))
                reports = false;
            else if ((don_file_checker.IsChecked == false) && (string.IsNullOrEmpty((donor_query.value)) || string.IsNullOrEmpty((donor_dsn.value))))
                reports = false;
            else if (string.IsNullOrEmpty(output_file.value))
                reports = false;

            run_button.IsEnabled = reports;
            req_option.IsEnabled = reports;
            validation_option.IsEnabled = validation;
        }

        public void SetUpInput(Input profile)
        {
            try
            {
                policy_file.textbox.Text = profile.policy;
                derived_file.textbox.Text = profile.derived;
                screened_file.textbox.Text = profile.screened;
                tables_file.textbox.Text = profile.tables;
                candidate_file.textbox.Text = profile.candidate_file;
                candidate_query.textbox.Text = profile.candidate_query;
                candidate_dsn.textbox.Text = profile.candidate_dsn;
                donor_file.textbox.Text = profile.donor_file;
                donor_query.textbox.Text = profile.donor_query;
                donor_dsn.textbox.Text = profile.donor_dsn;
                output_file.textbox.Text = profile.output_file;

                if (profile.candidate_type == datatype.dsn)
                    cand_file_checker.IsChecked = false;
                else
                    cand_file_checker.IsChecked = true;
                ShowCorrectSelector("candidate");
                if (profile.donor_type == datatype.dsn)
                    don_file_checker.IsChecked = false;
                else
                    don_file_checker.IsChecked = true;
                ShowCorrectSelector("donor");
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

            cand_file_checker = this.FindControl<RadioButton>("candidate" + "_file");
            don_file_checker = this.FindControl<RadioButton>("donor" + "_file");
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

            this.FindControl<RadioButton>("standard").IsChecked = true;

            cand_file_checker.IsChecked = true;
            don_file_checker.IsChecked = true;
            ShowCorrectSelector("candidate");
            ShowCorrectSelector("donor");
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
            var selectedlevel = (sender as RadioButton).Name;
            SetLogInfo("log_info", selectedlevel);
        }

        public void SelectOutputType(object sender, RoutedEventArgs e)
        {
            var selectedoutput = (sender as RadioButton).Name;
            Enum.TryParse(selectedoutput, out OutputType result);
            output_type = result;
            SetOutputInfo("output_info", output_type);
        }

        private void SetOutputInfo(string outputinfo, OutputType type)
        {
            var output_box = this.FindControl<TextBlock>(outputinfo);
            switch (type)
            {
                case OutputType.standard:
                    output_box.Text = "";
                    break;
                case OutputType.reqfields:
                    output_box.Text = "Required Fields: prints all required fields";
                    break;
                case OutputType.derivedfields:
                    output_box.Text = "Derived Fields: prints all derived fields";
                    break;
                case OutputType.allfields:
                    output_box.Text = "All Fields: prints all the fields";
                    break;
            }
        }

        private void SetLogInfo(string logname, string selectedlevel)
        {
            log_level = selectedlevel;
            var loginfo = this.FindControl<TextBlock>(logname);
            switch (selectedlevel)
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
            var db_checked = this.FindControl<RadioButton>(type + "_db");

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

                db_checked.IsChecked = true;
            }
            CheckMRStatus(MainWindow.runmr_button, MainWindow.reqfields_option, MainWindow.validation_option);
            Profiles.DisplayUnsavedChanges();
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
