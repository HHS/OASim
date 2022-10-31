using System.Collections.Generic;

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
            public List<(string cand_folder, string don_folder)> iterations { get; set; }
            public string output_file { get; set; }
        }
    }
}
