using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static OASim.MainWindow;
using static OASim.InputModel;
using Avalonia.Interactivity;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System.Text.Json;
using MatchRunEngine;
using Microsoft.Extensions.Options;

namespace OASim
{
    public class Profiles: UserControl
    {
        public static ComboBox profileSelector;
        public static Button newprofile;
        public static Button saveprofile;
        public static Button deleteprofile;
        public static TextBlock unsavedprofile;

        private static readonly FileInfo profileinfo = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SRTR", "OASim", "profiles.json"));

        public static string defaultprofile = " ";

        public List<Input> profiles { get; set; }

        public static JsonSerializerOptions JsonOpts = new() { IncludeFields = true };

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
                string modelstring = JsonSerializer.Serialize(profilelist, JsonOpts);

                File.WriteAllText(profileinfo.FullName, modelstring);
            }
            List<Input> settings = JsonSerializer.Deserialize<List<Input>>(File.ReadAllText(profileinfo.FullName), JsonOpts);
            return settings;
        }

        private static void WriteProfiles(List<Input> profilestoread)
        {
            var serealizedprofiles = JsonSerializer.Serialize(profilestoread, JsonOpts);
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
            profile.metapolicy_file = inputpanel.metapolicy_file.textbox.Text;
            profile.random_seed = inputpanel.random_seed.textbox.Text;
            profile.cutoff_date = inputpanel.cutoff_date.textbox.Text;
            var iter_list = new List<(string, string)>();
            foreach (var iter in inputpanel.Iterations)
            {
                iter_list.Add((iter.Cand_Folder, iter.Don_Folder));
            }
            profile.iterations = iter_list;
            profile.output_file = inputpanel.output_file.textbox.Text;
        }

        private void ProfileChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProfiles(defaultprofile);
            var name = profileSelector.SelectedItem == null ? defaultprofile : profileSelector.SelectedItem.ToString();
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

            var message = string.Format("Profile {0} selected", name);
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
            var newprofiles = JsonSerializer.Deserialize<List<Input>>(File.ReadAllText(path), JsonOpts);

            foreach (var profile in newprofiles)
            {
                profile.metapolicy_file = CreateCompletePath(path, profile.metapolicy_file);
                var iterations = new List<(string, string)>();
                foreach (var (cand_folder, don_folder) in profile.iterations)
                {
                    iterations.Add((CreateCompletePath(path, cand_folder), CreateCompletePath(path, don_folder)));
                }
                profile.iterations = iterations;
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
