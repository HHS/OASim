namespace OASimGUI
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
            public string candidate_folder { get; set; }
            public string donor_folder { get; set; }
            public string output_file { get; set; }
        }
    }
}
