using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static MRCalc.MainWindow;
using static MRCalc.InputModel;
using static MatchRunEngine.DescriptorClass;
using Avalonia.Interactivity;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System.Text.Json;
using MatchRunEngine;
using YamlDotNet.Serialization;

namespace MRCalc
{
    public class Profiles: UserControl
    {
        public static ComboBox profileSelector;
        public static Button newprofile;
        public static Button saveprofile;
        public static Button deleteprofile;
        public static TextBlock unsavedprofile;

        private static readonly FileInfo profileinfo = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SRTR", "MRCalc", "profiles.json"));

        public static string defaultprofile = " ";

        public List<Input> profiles { get; set; }

        public Profiles()
        {
            AvaloniaXamlLoader.Load(this);

            newprofile = this.FindControl<Button>("create");
            saveprofile = this.FindControl<Button>("save");
            deleteprofile = this.FindControl<Button>("delete");
            unsavedprofile = this.FindControl<TextBlock>("unsavedProfile");
            profileSelector = this.FindControl<ComboBox>("profileSelector");
        }

        public void SetUpProfiles()
        {
            profiles = DeseralizeProfiles();
            inputpanel.SetUpInput(profiles[0]);

            profileSelector.DataContext = profiles.Select(x => x.name);
            profileSelector.SelectedItem = defaultprofile;
            profileSelector.SelectionChanged += ProfileChanged;

            unsavedprofile.IsVisible = false;
        }
      
        private static List<Input> DeseralizeProfiles()
        {
            if (!profileinfo.Exists)
            {
                Directory.CreateDirectory(profileinfo.DirectoryName);
                var lastused = new Input
                {
                    name = defaultprofile
                };
                var profilelist = new List<Input>
                {
                    lastused
                };
                string modelstring = JsonSerializer.Serialize(profilelist);

                File.WriteAllText(profileinfo.FullName, modelstring);
            }
            List<Input> settings = JsonSerializer.Deserialize<List<Input>>(File.ReadAllText(profileinfo.FullName));
            return settings;
        }

        private static void WriteProfiles(List<Input> profilestoread)
        {
            var serealizedprofiles = JsonSerializer.Serialize(profilestoread);
            File.WriteAllText(profileinfo.FullName, serealizedprofiles);
        }

        public static void BackupProfile()
        {
            var backup = string.Concat(profileinfo.FullName, ".backup");
            File.Move(profileinfo.FullName, backup);
            profileinfo.Refresh();
        }

        private void SaveProfile(string name)
        {
            var profile = new Input();
            if (profiles.Any(x => x.name == name))
                profile = profiles.Single(x => x.name == name);
            else
                profiles.Add(profile);

            profile.name = name;
            profile.policy = inputpanel.policy_file.textbox.Text;
            profile.derived = inputpanel.derived_file.textbox.Text;
            profile.screened = inputpanel.screened_file.textbox.Text;
            profile.tables = inputpanel.tables_file.textbox.Text;
            profile.candidate_file = inputpanel.candidate_file.textbox.Text;
            profile.candidate_query = inputpanel.candidate_query.textbox.Text;
            profile.candidate_dsn = inputpanel.candidate_dsn.textbox.Text;
            profile.donor_file = inputpanel.donor_file.textbox.Text;
            profile.donor_query = inputpanel.donor_query.textbox.Text;
            profile.donor_dsn = inputpanel.donor_dsn.textbox.Text;
            profile.output_file = inputpanel.output_file.textbox.Text;

            if (inputpanel.cand_file_checker.IsChecked == true)
                profile.candidate_type = datatype.file;
            else
                profile.candidate_type = datatype.dsn;

            if (inputpanel.don_file_checker.IsChecked == true)
                profile.donor_type = datatype.file;
            else
                profile.donor_type = datatype.dsn;
        }

        private void ProfileChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProfiles(defaultprofile);
            var name = profileSelector.SelectedItem == null? defaultprofile : profileSelector.SelectedItem.ToString();
            var profile = profiles.Where(x => x.name == name).First();
            inputpanel.SetUpInput(profile);

            if (profile.name == defaultprofile)
            {
                newprofile.IsVisible = true;
                saveprofile.IsVisible = false;
                deleteprofile.IsVisible = false;
                name = "default";
            }
            else
            {
                newprofile.IsVisible = false;
                saveprofile.IsVisible = true;
                deleteprofile.IsVisible = true;
            }

            unsavedprofile.IsVisible = false;

            // SelectionChanged fires twice so avoid writing message twice
            var message = string.Format("Profile {0} selected", name);
            var lastupdate = infobox.Text.Split(Environment.NewLine).SkipLast(1).LastOrDefault();
            if (message != lastupdate)
                WriteToInfoBox(message);
        }

        public static void DisplayUnsavedChanges()
        {
            if (defaultprofile != profileSelector?.SelectedItem?.ToString())
            {
                unsavedprofile.IsVisible = true;
                unsavedprofile.Text = "Unsaved changes to profile";
            }
        }

        public async void CreateProfile(object sender, RoutedEventArgs e)
        {
            var mainWindow = (Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime).MainWindow;
            var selectedname = await MessageBox.ShowProfileSelector(mainWindow, "Save Profile As...", 400, 150);
            if (selectedname.res == MessageBox.MessageBoxResult.Ok)
            {
                UpdateProfiles(selectedname.text);
                WriteToInfoBox(string.Format("Profile {0} created", selectedname.text));
                profileSelector.DataContext = profiles.Select(x => x.name);
                profileSelector.SelectedItem = selectedname.text;
            }
        }

        public void SaveProfile(object sender, RoutedEventArgs e)
        {
            UpdateProfiles(profileSelector.SelectedItem.ToString());
            unsavedprofile.IsVisible = false;
            WriteToInfoBox(string.Format("Profile {0} saved", profileSelector.SelectedItem.ToString()));
        }

        public void UpdateProfiles(string name)
        {
            try
            {
                SaveProfile(name);
                WriteProfiles(profiles);
            }
            catch (Exception e)
            {
                WriteToInfoBox("Error writing app settings " + e.Message);
            }
        }


        public void ImportNewProfiles(string path)
        {
            profiles = DeseralizeProfiles();
            var newprofiles = JsonSerializer.Deserialize<List<Input>>(File.ReadAllText(path));

            foreach (var profile in newprofiles)
            {
                profile.policy = CreateCompletePath(path, profile.policy);
                profile.derived = CreateCompletePath(path, profile.derived);
                profile.screened = CreateCompletePath(path, profile.screened);
                profile.tables = CreateCompletePath(path, profile.tables);
                profile.candidate_file = CreateCompletePath(path, profile.candidate_file);
                profile.donor_file = CreateCompletePath(path, profile.donor_file);
                profile.output_file = CreateCompletePath(path, "output\\output.csv");

                profiles.Add(profile);
                WriteToInfoBox(string.Format("Profile {0} added from {1}", profile.name, path));
            }

            WriteProfiles(profiles);
            profileSelector.DataContext = profiles.Select(x => x.name);
            profileSelector.SelectedItem = newprofiles.First().name;
        }

        public void DeleteProfile(object sender, RoutedEventArgs e)
        {
            if ((profiles.Count > 0) && (profileSelector.SelectedItem.ToString() != defaultprofile))
            {
                var profile = profiles.Single(x => x.name == profileSelector.SelectedItem.ToString());
                var oldname = profile.name;
                profiles.Remove(profile);
                UpdateProfiles(defaultprofile);

                profileSelector.DataContext = profiles.Select(x => x.name);
                profileSelector.SelectedItem = defaultprofile;
                inputpanel.SetUpInput(profile);
                WriteToInfoBox(string.Format("Profile {0} deleted", oldname));
            }
        }

        private string CreateCompletePath(string profilepath, string filepath)
        {
            var spitter = new string[] { "//", "\\", "/", @"\" };
            var location = Path.GetDirectoryName(profilepath).Split(spitter, StringSplitOptions.None);
            var patharray = location.Concat(filepath.Split(spitter, StringSplitOptions.None)).ToArray();

            if (profilepath.StartsWith('/'))
                patharray[0] = string.Concat('/', patharray[0]);

            var newpath = Path.GetFullPath(Path.Combine(patharray));

            return newpath;
        }
    }
}
