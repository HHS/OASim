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
using static OASim.InputModel;
using static MatchRunEngine.MRFunction;
using SimulationEngine;

namespace OASim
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
                if (string.IsNullOrEmpty(value))
                    textbox.SetValue(ToolTip.TipProperty, null);
                else
                {
                    var text = value.Replace(",", Environment.NewLine);
                    var numofiterations = value.Split(",").Length;
                    if (numofiterations > 1)
                    {
                        text = string.Format("iterations: {0}" + Environment.NewLine, numofiterations) + text;
                    }
                    textbox.SetValue(ToolTip.TipProperty, text);
                }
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
        public InputFile placement_file { get; set; }
        public InputFile candidate_folder { get; set; }
        public InputFile donor_folder{ get; set; }
        public InputFile output_file { get; set; }
        public InputFile random_seed { get; set; }
        public InputFile cutoff_date { get; set; }
        public ComboBox model_select { get; set; }

        public string log_level = "0";

        public OutputType output_type = OutputType.standard;
        public IPlacementModel.model_type model_type = 0;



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
            else if (placement_file.value == "")
            {
                reports = false;
            }
            else if (string.IsNullOrEmpty(candidate_folder.value))
                reports = false;
            else if (string.IsNullOrEmpty(donor_folder.value))
                reports = false;
            else if (string.IsNullOrEmpty(output_file.value))
                reports = false;

            var cand_iterations = candidate_folder.value.Split(",");
            var don_iterations = donor_folder.value.Split(",");
            if ((cand_iterations.Length != don_iterations.Length) && (cand_iterations.Length != 1) && (don_iterations.Length != 1))
            {
                reports = false;
            }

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
                placement_file.textbox.Text = profile.placementmodel;
                candidate_folder.textbox.Text = profile.candidate_folder;
                donor_folder.textbox.Text = profile.donor_folder;
                output_file.textbox.Text = profile.output_file;
                model_type = profile.model_type;
                model_select.SelectedItem = model_type.ToString();
                random_seed.textbox.Text = profile.random_seed;
                cutoff_date.textbox.Text = profile.cutoff_date;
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
            placement_file = new InputFile(this.FindControl<TextBox>("model_text"), "");
            candidate_folder = new InputFile(this.FindControl<TextBox>("candidate_text"), "");
            donor_folder = new InputFile(this.FindControl<TextBox>("donor_text"), "");
            output_file = new InputFile(this.FindControl<TextBox>("output_text"), "");
            random_seed = new InputFile(this.FindControl<TextBox>("seed_text"), "");
            cutoff_date = new InputFile(this.FindControl<TextBox>("cutoff_text"), "");
            model_select = this.FindControl<ComboBox>("model_select");
            model_select.Items = Enum.GetNames(typeof(IPlacementModel.model_type));
            model_select.SelectedIndex = 0;
            model_select.SelectionChanged += SetModelSelect;
        }

        public void ClearForm()
        {
            policy_file.textbox.Text = "";
            derived_file.textbox.Text = "";
            screened_file.textbox.Text = "";
            tables_file.textbox.Text = "";
            placement_file.textbox.Text = "";
            candidate_folder.textbox.Text = "";
            donor_folder.textbox.Text = "";
            output_file.textbox.Text = "";
            random_seed.textbox.Text = "";
            cutoff_date.textbox.Text = "";

            model_select.SelectedIndex = 0;

            this.FindControl<RadioButton>("0").IsChecked = true;
            SetLogInfo("log_info", "0");

            this.FindControl<RadioButton>("standard").IsChecked = true;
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

        public void RemoveLast(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name.Replace("remove_button", "text"));
            var newfolders = string.Join(",", textbox.Text.Split(",").SkipLast(1));
            textbox.Text = newfolders;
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

        private void SetModelSelect(object sender, SelectionChangedEventArgs e)
        {
            IPlacementModel.model_type type;
            if (model_select.SelectedIndex != -1)
                type = (IPlacementModel.model_type)model_select.SelectedIndex;
            else
                type = 0;

            if (model_type != type)
            {
                Profiles.DisplayUnsavedChanges();
            }
            model_type = type;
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
            filter.Name = "Policy File";
            filter.Extensions.Add("yml");
            return filter;
        }

        private async Task<string> GetDirectory(TextBox textbox)
        {
            OpenFolderDialog folder_selector = new OpenFolderDialog
            {
                Title = "Select " + textbox.Name.Replace("_text", "")             
            };
            var folder_selected = await folder_selector.ShowAsync((Window)this.GetVisualRoot());
            if (textbox.Name.Contains("output"))
            {
                textbox.Text = Path.Combine(folder_selected, "simulation.csv");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(textbox.Text))
                {
                    textbox.Text = folder_selected;
                }
                else if (!string.IsNullOrWhiteSpace(folder_selected))
                {
                    textbox.Text = textbox.Text + "," + folder_selected;
                }
            }
            return textbox.Text;
        }
    }
}
