using System;
using System.IO;
using Newtonsoft.Json;
using static MatchRunGUI.InputModel;
using System.Collections.Generic;

namespace MatchRunInstallHelper
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Updating profile file...");
            var profile = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                            "SRTR", "MatchRunGUI", "profiles.json"));
            var docpath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SRTR", "MatchRunGUI");
            

            // update profile to point to the correct file paths
            if (profile.Exists && Directory.Exists(docpath))
            {
                var profiletext = File.ReadAllText(profile.FullName);
                var newprofile = profiletext.Replace("MyDocLocation", docpath);
                var testing = JsonConvert.SerializeObject(newprofile);
                File.WriteAllText(profile.FullName, testing);

            }
        }
    }
}
