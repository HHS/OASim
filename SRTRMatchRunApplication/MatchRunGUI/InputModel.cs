using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace MatchRunGUI
{
    public class InputModel
    {
        public enum datatype { file, dsn };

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
    }
}
