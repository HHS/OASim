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
      
        public static List<Input> DeseralizeProfiles()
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

        public static void WriteProfiles(List<Input> profilestoread)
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

        public void SaveProfile(string name)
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
            var name = profileSelector.SelectedItem.ToString();
            var profile = profiles.Single(x => x.name == name);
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
            var profile = JsonSerializer.Deserialize<Input>(File.ReadAllText(path));

            var spitter = new string[] { "//", "\\", "/", "//"};
            var location = Path.GetDirectoryName(path).Split(spitter, StringSplitOptions.None);
            profile.policy = Path.Combine(location.Concat(profile.policy.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.derived = Path.Combine(location.Concat(profile.derived.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.screened = Path.Combine(location.Concat(profile.screened.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.tables = Path.Combine(location.Concat(profile.tables.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.candidate_file = Path.Combine(location.Concat(profile.candidate_file.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.donor_file = Path.Combine(location.Concat(profile.donor_file.Split(spitter, StringSplitOptions.None)).ToArray());
            profile.output_file = Path.Combine(location.Concat(new string[] { "output", "output.csv" }).ToArray());

            UpdateTableFile(profile.tables, location);

            profiles.Add(profile);
            WriteProfiles(profiles);
            WriteToInfoBox(string.Format("Profile {0} added from {1}", profile.name, path));

            profileSelector.DataContext = profiles.Select(x => x.name);
            profileSelector.SelectedItem = profile.name;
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

        // update table file to use full correct paths
        private void UpdateTableFile(string tablepath, string[] directory)
        {
            var spitter = new string[] { "//", "\\", "/", "//" };
            var tables = DeseralizeTableInput(tablepath);
            foreach (var table in tables)
            {
                if (table is FileTableDescriptor)
                {
                    (table as FileTableDescriptor).Path = Path.Combine(directory.Concat((table as FileTableDescriptor).Path.Split(spitter, StringSplitOptions.None)).ToArray());
                }
                else if (table is DbTableDescriptor)
                {
                    (table as DbTableDescriptor).DsnPath = Path.Combine(directory.Concat((table as DbTableDescriptor).DsnPath.Split(spitter, StringSplitOptions.None)).ToArray());
                    (table as DbTableDescriptor).QueryPath = Path.Combine(directory.Concat((table as DbTableDescriptor).QueryPath.Split(spitter, StringSplitOptions.None)).ToArray());
                }
            }
            var serializer = new SerializerBuilder()
                            .WithTagMapping("!file", typeof(FileTableDescriptor))
                            .WithTagMapping("!db", typeof(DbTableDescriptor))
                            .Build();
            File.WriteAllText(tablepath, serializer.Serialize(tables));
        }
    }
}
