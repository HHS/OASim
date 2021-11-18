using System;
using System.Collections.Generic;

namespace SimulationEngine
{
    public class IterationInputs
    {
        public string Candidate_Folder { get; set; }
        public string Donor_Folder { get; set; }
    }

    public class SimulationInputs
    {
        public string Policy_File { get; set; }
        public string Derived_File { get; set; }
        public string Screened_File { get; set; }
        public string Tables_File { get; set; }
        public Model_Type Model_Type { get; set; }
        public string Model_File { get; set; }
        public int? Random_Seed { get; set; }
        public DateTime? Cutoff_Date { get; set; }

        public List<IterationInputs> Iterations { get; set; }
    }
}
