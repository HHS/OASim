using System;
using System.IO;

namespace MatchRunProfileUpdater
{
    class Program
    {
        /// <summary>
        /// Takes a given string and updates the profile file to point to the correct location on the users computer
        /// Currently only {MyDocLocation} is supported to point to users MyDocuments folder
        /// </summary>
        /// <param name="args"></param>
        static void Main(string[] args)
        {
            if (args.Length is 0) Environment.Exit(0);
            Console.WriteLine("Updating profile file...");
            var profile = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SRTR", "MatchRunGUI", "profiles.json"));
            var docpath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SRTR", "MatchRunGUI");

            if (profile.Exists && Directory.Exists(docpath))
            {
                // add extra backslashes to make path json parsable
                docpath = docpath.Replace(@"\", @"\\");
                var profiletext = File.ReadAllText(profile.FullName);
                var newprofile = profiletext.Replace(args[0], docpath);
                File.WriteAllText(profile.FullName, newprofile);
            }
            Console.WriteLine("Profile file updated to point to {0}", docpath);
        }
    }
}
