using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace MatchRunGUI
{
    public class InputModel
    {
        public enum datatype { file, dsn };

        private static readonly FileInfo profiles = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
            "SRTR", "MatchRunGUI", "profiles.json"));

        public static string defaultprofile = " ";

        public class Input
        {
            public string name { get; set; }
            public string policy { get; set; }
            public string derived { get; set; }
            public string screened { get; set; }
            public string tables { get; set; }
            public string candidate_file { get; set; }
            public string candidate_query { get; set; }
            public string candidate_dsn { get; set; }
            public datatype candidate_type { get; set; }
            public string donor_file { get; set; }
            public string donor_query { get; set; }
            public string donor_dsn { get; set; }
            public datatype donor_type { get; set; }
            public string output_file { get; set; }
        }

        public static List<Input> DeseralizeProfiles()
        {
            if (!profiles.Exists)
            {
                Directory.CreateDirectory(profiles.DirectoryName);
                var lastused = new Input
                {
                    name = defaultprofile
                };
                var profilelist = new List<Input>
                {
                    lastused
                };
                string modelstring = JsonConvert.SerializeObject(profilelist);

                File.WriteAllText(profiles.FullName, modelstring);
            }
            List<Input> settings = JsonConvert.DeserializeObject<List<Input>>(File.ReadAllText(profiles.FullName));
            return settings;
        }

        public static void WriteProfiles(List<Input> profilestoread)
        {
            var serealizedprofiles = JsonConvert.SerializeObject(profilestoread);
            File.WriteAllText(profiles.FullName, serealizedprofiles);
        }

        public static void BackupProfile()
        {
            var backup = string.Concat(profiles.FullName, ".backup");
            File.Move(profiles.FullName, backup);
            profiles.Refresh();
        }
    }
}
