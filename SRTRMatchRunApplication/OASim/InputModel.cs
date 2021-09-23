using SimulationEngine;

namespace OASim
{
    public class InputModel
    {
        public class Input
        {
            public string name { get; set; }
            public string policy { get; set; }
            public string derived { get; set; }
            public string screened { get; set; }
            public string placementmodel { get; set; }
            public IPlacementModel.model_type model_type { get; set; }
            public string random_seed { get; set; }
            public string cutoff_date { get; set; }
            public string tables { get; set; }
            public string candidate_folder { get; set; }
            public string donor_folder { get; set; }
            public string output_file { get; set; }
        }
    }
}
