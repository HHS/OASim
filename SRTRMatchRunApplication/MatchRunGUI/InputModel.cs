using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace MatchRunGUI
{
    public class InputModel
    {
        public enum datatype { file, dsn };
        private static readonly FileInfo lastused = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
            "SRTR", "MatchRunEngine", "lastused.json"));
        private static readonly FileInfo profiles = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
            "SRTR", "MatchRunEngine", "profiles.json"));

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

        public Input DeseralizeLastUsedInput()
        {
            if (!lastused.Exists)
            {
                Directory.CreateDirectory(lastused.DirectoryName);
                string modelstring = JsonConvert.SerializeObject(new Input());
                File.WriteAllText(lastused.FullName, modelstring);
            }
            Input settings = JsonConvert.DeserializeObject<Input>(File.ReadAllText(lastused.FullName));
            return settings;
        }

        public static List<Input> DeseralizeProfiles()
        {
            if (!profiles.Exists)
            {
                Directory.CreateDirectory(profiles.DirectoryName);
                List<Input> testlist = new List<Input>();
                string modelstring = JsonConvert.SerializeObject(testlist);

                File.WriteAllText(profiles.FullName, modelstring);
            }
            List<Input> settings = JsonConvert.DeserializeObject<List<Input>>(File.ReadAllText(profiles.FullName));
            return settings;
        }

        public static void WriteInput(Input input)
        {
            var seralizedinput = JsonConvert.SerializeObject(input);
            File.WriteAllText(lastused.FullName, seralizedinput);
        }

        public static void WriteProfiles(List<Input> profilestoread)
        {
            var blankprofile = profilestoread.Where(x => x.name == " ").FirstOrDefault();
            profilestoread.Remove(blankprofile);
            var serealizedprofiles = JsonConvert.SerializeObject(profilestoread);
            File.WriteAllText(profiles.FullName, serealizedprofiles);
        }
    }
}
