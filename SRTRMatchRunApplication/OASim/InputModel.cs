namespace OASim
{
    public class InputModel
    {
        public class Input
        {
            public string name { get; set; }
            public string metapolicy_file { get; set; }
            public string random_seed { get; set; }
            public string cutoff_date { get; set; }
            public string candidate_folder { get; set; }
            public string donor_folder { get; set; }
            public string output_file { get; set; }
        }
    }
}
