namespace MatchRunEngine
{
    /// <summary>
    /// The inputs for use in parsing and setting up the MatchRun System
    /// </summary>
    public class MatchRunInputs
    {
        /// <summary>
        /// The location of the yaml file used to create the Policy for the PolicySystem
        /// </summary>
        public string Policy_File { get; set; }
        /// <summary>
        /// The location of the yaml file that defines derived field descriptors
        /// </summary>
        public string Derived_File { get; set; }
        /// <summary>
        /// The location of the yaml file used to create Screens for the PolicySystem
        /// </summary>
        public string Screened_File { get; set; }
        /// <summary>
        /// The location of the yaml file that defines table descriptors 
        /// </summary>
        public string Tables_File { get; set; }
        /// <summary>
        /// The table descriptor for the Candidate data (file or query)
        /// </summary>
        public ITableDescriptor CandidateDescriptor { get; set; }
        /// <summary>
        /// The table descriptor for the Donor data (file or query)
        /// </summary>
        public ITableDescriptor DonorDescriptor { get; set; }
    }
}
