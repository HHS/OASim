using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.VisualTree;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Configuration;

namespace MatchRunGUI
{

    public class InputControl : UserControl
    {
        public string policy_file { get; set; }
        public string derived_file { get; set; }
        public string screened_file { get; set; }
        public string candidate_file { get; set; }
        public string donor_file { get; set; }
        public string output_file { get; set; }
        public string log_level { get; set; }

        public InputControl()
        {
            this.InitializeComponent();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            ReadSavedInput();
            SetUpForm();
            
        }

        private void ReadSavedInput()
        {
            try
            {
                var appSettings = ConfigurationManager.AppSettings;
                if (appSettings.Count == 0)
                {
                    Console.WriteLine("AppSettings is empty.");
                }
                else if (appSettings.Count == 7)
                {
                    policy_file = appSettings["policy_button_fill"];
                    derived_file = appSettings["derived_button_fill"];
                    screened_file = appSettings["screened_button_fill"];
                    candidate_file = appSettings["candidate_button_fill"];
                    donor_file = appSettings["donor_button_fill"];
                    output_file = appSettings["output_button_fill"];
                    log_level = appSettings["log_level"];
                }
                // wrong count so use blank values
                else
                {
                    policy_file = "";
                    derived_file = "";
                    screened_file = "";
                    candidate_file = "";
                    donor_file = "";
                    output_file = "";
                    log_level = "0";
                    Console.WriteLine("Not all AppSettings found");
                }
            }
            catch (ConfigurationErrorsException)
            {
                Console.WriteLine("Error reading app settings");
            }
        }

        // TODO: use binding for this instead of finding control
        private void SetUpForm()
        {
            this.FindControl<TextBox>("policy_button_fill").Text = policy_file;
            this.FindControl<TextBox>("derived_button_fill").Text = derived_file;
            this.FindControl<TextBox>("screened_button_fill").Text = screened_file;
            this.FindControl<TextBox>("candidate_button_fill").Text = candidate_file;
            this.FindControl<TextBox>("donor_button_fill").Text = donor_file;
            this.FindControl<TextBox>("output_button_fill").Text = output_file;
            this.FindControl<RadioButton>(log_level).IsChecked = true;
            SetLogInfo("log_info", log_level);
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

        public void OnButtonClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name + "_fill");
            GetPath(textbox);
        }

        public void OnDirectoryClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name + "_fill");
            GetDirectory(textbox);
        }

        public void ShowLogInfo(object sender, RoutedEventArgs e)
        {
            var loglevel = sender as RadioButton;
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
            OpenFileDialog file_selector = new OpenFileDialog
            {
                Title = "Select " + textbox.Watermark,
                AllowMultiple = false,  
            };
            file_selector.Filters.Add(new FileDialogFilter { Name = "Text Files", Extensions = { "csv", "txt", "yml" } });
            var file_selected = (await file_selector.ShowAsync((Window)this.GetVisualRoot())).FirstOrDefault();
            textbox.Text = file_selected;
            textbox.SetValue(ToolTip.TipProperty, file_selected);
            AddUpdateAppSettings(textbox.Name, file_selected);
            return textbox.Text;
        }

        public async Task<string> GetDirectory(TextBox textbox)
        {
            OpenFolderDialog folder_selector = new OpenFolderDialog
            {
                Title = "Select " + textbox.Watermark,               
            };
            var folder_selected = await folder_selector.ShowAsync((Window)this.GetVisualRoot());
            textbox.Text = folder_selected + "\\matchrun.csv";
            textbox.SetValue(ToolTip.TipProperty, folder_selected);
            AddUpdateAppSettings(textbox.Name, textbox.Text);
            return textbox.Text;
        }
    }
}
