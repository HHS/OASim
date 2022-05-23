using System;
using System.Collections.Generic;

namespace SimulationEngine
{
    /// <summary>
    /// The candidate and donor folders to use for the specific iteration
    /// </summary>
    public class IterationInputs
    {
        /// <summary>
        /// The location of the candidate folder which can have any number of files
        /// </summary>
        public string Candidate_Folder { get; set; }
        /// <summary>
        /// The location of the donor folder which can have any number of files
        /// </summary>
        public string Donor_Folder { get; set; }
    }

    /// <summary>
    /// The inputs for use in parsing and setting up the Simulation System
    /// </summary>
    public class SimulationInputs
    {
        /// <summary>
        /// The metapolicy defines the Policies and Placement Models used in the Simulation
        /// </summary>
        public string Metapolicy_File { get; set; }
        /// <summary>
        /// The random seed to use in the Placement Model, or null
        /// </summary>
        public int? Random_Seed { get; set; }
        /// <summary>
        /// The date to run the events until if not null
        /// </summary>
        public DateTime? Cutoff_Date { get; set; }

        /// <summary>
        /// The list of Iteration Inputs to use for setting up the Iterations
        /// </summary>
        public List<IterationInputs> Iterations { get; set; }
    }
}
