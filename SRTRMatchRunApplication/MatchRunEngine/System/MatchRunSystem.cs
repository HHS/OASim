using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.RequiredFieldHelper;

namespace MatchRunEngine
{
    /// <summary>
    /// The MatchRunSystem sets up and runs the matchrun based on the MatchRunInputs
    /// </summary>
    public class MatchRunSystem
    {
        /// <summary>
        /// The inputs to use for setting up and running the matchrun
        /// </summary>
        public MatchRunInputs Inputs { get; set; }
        /// <summary>
        /// The type of output requested which determines the set of fields to use
        /// </summary>
        public OutputType OutputType { get; set; }
        /// <summary>
        /// The cancellation token that, if passed in to the contructor, is used to stop the process early
        /// </summary>
        private readonly CancellationToken _cancellationToken;


        /// <summary>
        /// The list of Derived Field Descriptors parsed from the given input file
        /// </summary>
        public List<IFieldDescriptor> DerivedFieldDescriptors { get; set; } = new List<IFieldDescriptor>();
        /// <summary>
        /// The list of Table Descriptors parsed from the given input file
        /// </summary>
        public List<ITableDescriptor> TableDescriptors { get; set; } = new List<ITableDescriptor>();

        /// <summary>
        /// The Dictionary of RequiredFields as deifned by the given policy and derived fields
        /// </summary>
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        /// <summary>
        /// The Dictionary of Fields to use to run the matchrun
        /// </summary>
        public Dictionary<string, IField> Fields { get; set; }

        /// <summary>
        /// The Policy system created from the given Policy and Screened files
        /// </summary>
        public PolicySystem PolicySystem { get; set; }
        /// <summary>
        /// The MRFunction is used to run the matchrun
        /// </summary>
        public MRFunction MRFunction { get; set; } = new MRFunction();

        /// <summary>
        /// The table of candidate data created from the input
        /// </summary>
        public Table CandidateTable { get; set; }
        /// <summary>
        /// The headers for the CandidateTable that define the available candidate fields
        /// </summary>
        public List<string> CandidateHeaders { get; set; }
        /// <summary>
        /// The list of candidate objects created to use in the matchrun
        /// </summary>
        public List<Candidate> Candidates { get; set; }

        /// <summary>
        /// The table of donor data created from the input
        /// </summary>
        public Table DonorTable { get; set; }
        /// <summary>
        /// The headers for the DonorTable that define the available donor fields
        /// </summary>
        public List<string> DonorHeaders { get; set; }
        /// <summary>
        /// The list of donor objects created to use in the matchrun
        /// </summary>
        public List<Donor> Donors { get; set; }

        /// <summary>
        /// Empty constructor for the MatchRun System
        /// </summary>
        public MatchRunSystem()
        {
        }

        /// <summary>
        /// Constructor for creating the MatchRun System from the given input
        /// </summary>
        /// <param name="inputs">The MatchRunInputs to use to set up the system</param>
        /// <param name="outputType">The type of output requested</param>
        /// <param name="token">An optional cancellation token for stopping the process early</param>
        public MatchRunSystem(MatchRunInputs inputs, OutputType outputType, CancellationToken token = default)
        {
            Inputs = inputs;
            OutputType = outputType;
            _cancellationToken = token;

            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);
        }

        /// <summary>
        /// Validates the policy used in this MatchRun System
        /// </summary>
        /// <returns>The Validation Results in Validation_Results_Output format</returns>
        public Validation_Results_Output ValidatePolicy()
        {
            PolicySystem.ValidatePolicy(Inputs.Screened_File);
            return PolicySystem.Validation_results;
        }

        /// <summary>
        /// Sets the required fields for the system and then parses the candidate and donor tables
        /// </summary>
        public void SetRequiredFieldsAndParseTables()
        {
            SetRequiredFields();
            ParseCandAndDonTables();
        }

        /// <summary>
        /// Validates that all the field required to run the system are found in the data
        /// </summary>
        /// <returns>True with an empty list if all the required fields are found and False with a list of missing field names if not</returns>
        public (bool valid, List<string> missingfields) ValidateFields()
        {
            return FieldHelper.ValidateFields(CandidateHeaders, DonorHeaders, RequiredFields, DerivedFieldDescriptors);
        }

        /// <summary>
        /// Creates the candidates and donors, sets fields and runs the matchrun
        /// </summary>
        /// <returns>The list of candidates with the matchrun result</returns>
        public List<Candidate> RunMatchRun()
        {
            CreateCandsAndDons();
            SetFields();
            Candidates = MRFunction.RunMRFunction(PolicySystem.Policy, Candidates, Donors[0], Fields, PolicySystem.Screens, _cancellationToken);
            return Candidates;
        }

        /// <summary>
        /// Writes the list of candidates in the system to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteCandsToFile(string outputLocation)
        {
            MRFunction.WriteCandidatesToFile(Candidates, Donors[0], Fields, OutputType, outputLocation, _cancellationToken);
        }

        /// <summary>
        /// Writes the report of required fields and their levels to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteReqFieldReport(string outputLocation)
        {
            var fieldsources = GetFieldSources(RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors);
            WriteRequiredFields(RequiredFields, fieldsources, outputLocation);
        }

        /// <summary>
        /// Deserializes the derived field and table files and then creates the required fields dictionary
        /// </summary>
        private void SetRequiredFields()
        {
            if (!string.IsNullOrWhiteSpace(Inputs.Derived_File))
            {
                DerivedFieldDescriptors = DeseralizeDerivedInput(Inputs.Derived_File);
            }
            if (!string.IsNullOrWhiteSpace(Inputs.Tables_File))
            {
                TableDescriptors = DeseralizeTableInput(Inputs.Tables_File);
            }

            RequiredFields = new RequiredFieldHelper().GetRequiredFields(PolicySystem.Policy, DerivedFieldDescriptors, PolicySystem.Screens, TableDescriptors, OutputType, _cancellationToken);
        }

        /// <summary>
        /// Creates the candidate and donor tables and saves their headers
        /// </summary>
        private void ParseCandAndDonTables()
        {
            CandidateTable = BuildTableFromDescriptor(Inputs.CandidateDescriptor, false, null, _cancellationToken);
            CandidateHeaders = ReturnTableColumns(CandidateTable);

            DonorTable = BuildTableFromDescriptor(Inputs.DonorDescriptor, false, null, _cancellationToken);
            DonorHeaders = ReturnTableColumns(DonorTable);
        }

        /// <summary>
        /// Creates the candidate and donor lists
        /// </summary>
        private void CreateCandsAndDons()
        {
            bool allfields = OutputType == OutputType.allfields;

            Candidates = ParseCandidateTable(CandidateTable, RequiredFields, allfields);
            Donors = ParseDonorTable(DonorTable, RequiredFields, allfields);
        }

        /// <summary>
        /// Creates the field dictionary to use for the matchrun
        /// </summary>
        private void SetFields()
        {
            Fields = CreateFields(RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors, TableDescriptors);
        }
    }
}
