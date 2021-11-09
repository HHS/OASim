namespace MatchRunEngine
{
    public class MatchRunInputs
    {
        public string Policy_File { get; set; }
        public string Derived_File { get; set; }
        public string Screened_File { get; set; }
        public string Tables_File { get; set; }
        public ITableDescriptor CandidateDescriptor { get; set; }
        public ITableDescriptor DonorDescriptor { get; set; }
    }
}
