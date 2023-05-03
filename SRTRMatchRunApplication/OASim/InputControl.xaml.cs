using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using System;
using System.Linq;
using System.Reactive.Linq;
using System.IO;
using static OASim.InputModel;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OASim
{

    public class InputControl : UserControl
    {
        public class Iteration : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;
            public string Header { get; set; }
            private string cand_folder { get; set; }
            private string don_folder { get; set; }

            public Iteration(string header, string cand_folder, string don_folder)
            {
                Header = header;
                this.cand_folder = cand_folder;
                this.don_folder = don_folder;
            }

            public string Cand_Folder
            {
                get { return cand_folder; }
                set
                {
                    cand_folder = value;
                    OnPropertyChanged();
                }
            }

            public string Don_Folder
            {
                get { return don_folder; }
                set
                {
                    don_folder = value;
                    OnPropertyChanged();
                }
            }

            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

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

        public InputFile metapolicy_file { get; set; }
        public InputFile output_file { get; set; }
        public InputFile random_seed { get; set; }
        public InputFile cutoff_date { get; set; }

        public ObservableCollection<Iteration> Iterations = new();
        public TabControl IterationTabs { get; set; }

        public string log_level = "0";

        public bool validate_policy = false;

        public bool output_offers = false;


        public InputControl()
        {
            AvaloniaXamlLoader.Load(this);
            SetUpForm();
        }

        public void CheckMRStatus(Button run_button, NativeMenuItem req_option, NativeMenuItem validation_option)
        {
            bool reports = true;
            bool validation = true;

            if (metapolicy_file.value == "")
            {
                reports = false;
                validation = false;
            }
            else if (string.IsNullOrEmpty(output_file.value))
                reports = false;
            else if (Iterations != null)
            {
                foreach (var iter in Iterations)
                {
                    if (string.IsNullOrEmpty(iter.Cand_Folder) || (string.IsNullOrEmpty(iter.Don_Folder)))
                    {
                        reports = false;
                        break;
                    }
                }
            }

            run_button.IsEnabled = reports;
            req_option.IsEnabled = reports;
            validation_option.IsEnabled = validation;
        }

        public void SetUpInput(Input profile)
        {
            try
            {
                metapolicy_file.textbox.Text = profile.metapolicy_file;
				
                Iterations.Clear();
                if (profile.iterations != null)
                {
                    for (int i = 0; i < profile.iterations.Count; i++)
                    {
                        var newiter = new Iteration((i + 1).ToString(), profile.iterations[i].cand_folder, profile.iterations[i].don_folder);
                        newiter.PropertyChanged += OnTabChanged;
                        Iterations.Add(newiter);
                    }
                }
                else
                {
                    var newiter = new Iteration("1", "", "");
                    newiter.PropertyChanged += OnTabChanged;
                    Iterations.Add(newiter);
                }
                DataContext = Iterations;

                output_file.textbox.Text = profile.output_file;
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
            metapolicy_file = new InputFile(this.FindControl<TextBox>("metapolicy_text"), "");
            output_file = new InputFile(this.FindControl<TextBox>("output_text"), "");
            random_seed = new InputFile(this.FindControl<TextBox>("seed_text"), "");
            cutoff_date = new InputFile(this.FindControl<TextBox>("cutoff_text"), "");

            IterationTabs = this.FindControl<TabControl>("Iteration_Tabs");
            Iterations.Add(new Iteration("1", "", ""));
            DataContext = Iterations;

            Iterations.CollectionChanged += OnCollectionChanged;
            Iterations[0].PropertyChanged += OnTabChanged;
        }

        public void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            MainWindow.inputpanel.CheckMRStatus(MainWindow.runmr_button, MainWindow.reqfields_option, MainWindow.validation_option);
            Profiles.DisplayUnsavedChanges();
        }

        public void OnTabChanged(object sender, PropertyChangedEventArgs e)
        {
            MainWindow.inputpanel.CheckMRStatus(MainWindow.runmr_button, MainWindow.reqfields_option, MainWindow.validation_option);
            Profiles.DisplayUnsavedChanges();
        }

        public void ClearForm()
        {
            metapolicy_file.textbox.Text = "";
            Iterations.Clear();
            Iterations.Add(new Iteration("1", "", ""));
            Iterations[0].PropertyChanged += OnTabChanged;
            output_file.textbox.Text = "";
            random_seed.textbox.Text = "";
            cutoff_date.textbox.Text = "";

            this.FindControl<RadioButton>("0").IsChecked = true;
            SetLogInfo("log_info", "0");

            this.FindControl<CheckBox>("validation").IsChecked = false;
        }

        public async void OnButtonClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name.Replace("button", "text"));
            var selectedtextbox = textbox.Name.Replace("_text", "");

            OpenFileDialog file_selector = new()
            {
                Title = "Select " + selectedtextbox,
                AllowMultiple = false,
            };
            file_selector.Filters.Add(ReturnDialogFilter(selectedtextbox));

            var selector = await file_selector.ShowAsync((Window)this.GetVisualRoot());

            if (selector != null)
            {
                textbox.Text = selector.FirstOrDefault();
            }
        }

        public void AddTab(object sender, RoutedEventArgs e)
        {
            var newiter = new Iteration((Iterations.Count + 1).ToString(), "", "");
            newiter.PropertyChanged += OnTabChanged;
            Iterations.Add(newiter);
            IterationTabs.SelectedItem = newiter;
        }

        public void RemoveIter(object sender, RoutedEventArgs e)
        {
            var selection = IterationTabs.ItemCount;
            if (selection > 1)
            {
                Iterations.RemoveAt(IterationTabs.SelectedIndex);
                var newvals = 1;
                foreach (var iter in Iterations)
                {
                    iter.Header = newvals.ToString();
                    newvals++;
                }
                Iterations = new ObservableCollection<Iteration>(Iterations);
                Iterations.CollectionChanged += OnCollectionChanged;
                DataContext = Iterations;
            }
        }

        public async void SelectCandFolder(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog folder_selector = new()
            {
                Title = "Select Candidate Folder"
            };
            var selector = await folder_selector.ShowAsync((Window)this.GetVisualRoot());

            if (selector != null)
            {
                var iter = Iterations.ElementAt(IterationTabs.SelectedIndex);
                iter.Cand_Folder = selector;
                Iterations = new ObservableCollection<Iteration>(Iterations);
                Iterations.CollectionChanged += OnCollectionChanged;
                DataContext = Iterations;
            }
        }

        public async void SelectDonFolder(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog folder_selector = new()
            {
                Title = "Select Donor Folder"
            };
            var selector = await folder_selector.ShowAsync((Window)this.GetVisualRoot());

            if (selector != null)
            {
                var iter = Iterations.ElementAt(IterationTabs.SelectedIndex);
                iter.Don_Folder = selector;
                Iterations = new ObservableCollection<Iteration>(Iterations);
                Iterations.CollectionChanged += OnCollectionChanged;
                DataContext = Iterations;
            }
        }

        public async void OnDirectoryClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name.Replace("button", "text"));

            OpenFolderDialog folder_selector = new()
            {
                Title = "Select " + textbox.Name.Replace("_text", "")
            };
            var selector = await folder_selector.ShowAsync((Window)this.GetVisualRoot());

            if (selector != null)
            {
                if (textbox.Name.Contains("output"))
                {
                    textbox.Text = Path.Combine(selector, "simulation.csv");
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(textbox.Text))
                    {
                        textbox.Text = selector;
                    }
                    else if (!string.IsNullOrWhiteSpace(selector))
                    {
                        textbox.Text = textbox.Text + "," + selector;
                    }
                }
            }
        }
       
        public void ShowLogInfo(object sender, RoutedEventArgs e)
        {
            var selectedlevel = (sender as RadioButton).Name;
            SetLogInfo("log_info", selectedlevel);
        }

        public void SetValidation(object sender, RoutedEventArgs e)
        {
            var selection = (sender as CheckBox).IsChecked;
            validate_policy = (bool) selection;
        }

        public void SetOffers(object sender, RoutedEventArgs e)
        {
            var selection = (sender as CheckBox).IsChecked;
            output_offers = (bool)selection;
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

        private FileDialogFilter ReturnDialogFilter(string textbox)
        {
            var filter = new FileDialogFilter();
            filter.Name = "Policy File";
            filter.Extensions.Add("yml");
            return filter;
        }
    }
}
