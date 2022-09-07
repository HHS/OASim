using System.Collections.Generic;
using System.Threading;
using static MatchRunEngine.ValidationFunctions;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using static MatchRunEngine.RequiredFieldHelper;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.TableDescriptor;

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
        /// The cancellation token that, if passed in to the contructor, is used to stop the process early
        /// </summary>
        private readonly CancellationToken _cancellationToken;


        /// <summary>
        /// The list of Field Descriptors parsed from the derived file and data
        /// </summary>
        public List<IFieldDescriptor> FieldDescriptors { get; set; }
        /// <summary>
        /// The list of Lookup Table Descriptors parsed from the given input file
        /// </summary>
        public List<ITableDescriptor> LookUpTableDescriptors { get; set; }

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
        public MRFunction MRFunction { get; set; }

        /// <summary>
        /// The DataSourceTable of candidate data created from the input
        /// </summary>
        public DataSourceTable CandidateTable { get; set; }
        /// <summary>
        /// The list of candidate objects created to use in the matchrun
        /// </summary>
        public List<Candidate> Candidates { get; set; }

        /// <summary>
        /// The DataSourceTable of donor data created from the input
        /// </summary>
        public DataSourceTable DonorTable { get; set; }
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
        /// <param name="token">An optional cancellation token for stopping the process early</param>
        public MatchRunSystem(MatchRunInputs inputs, CancellationToken token = default)
        {
            Inputs = inputs;
            _cancellationToken = token;

            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);
            MRFunction = new MRFunction(_cancellationToken);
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
            ParseCandAndDonTables();
            SetRequiredFields();
        }

        /// <summary>
        /// Validates that all the field required to run the system are found in the data
        /// </summary>
        /// <returns>True with an empty list if all the required fields are found and False with a list of missing field names if not</returns>
        public (bool valid, List<string> missingfields) ValidateFields()
        {
            return FieldHelper.ValidateFields(RequiredFields, FieldDescriptors);
        }

        /// <summary>
        /// Creates the candidates and donors, sets fields and runs the matchrun
        /// </summary>
        /// <returns>The list of candidates with the matchrun result</returns>
        public List<Candidate> RunMatchRun()
        {
            CreateCandsAndDons();
            SetFields();
            Candidates = MRFunction.RunMRFunction(PolicySystem, Candidates, Donors[0], Fields);
            return Candidates;
        }

        /// <summary>
        /// Writes the list of candidates in the system to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteCandsToFile(string outputLocation)
        {
            MRFunction.WriteCandidatesToFile(Candidates, Fields, outputLocation, _cancellationToken);
        }

        /// <summary>
        /// Writes the report of required fields and their levels to the given file location
        /// </summary>
        /// <param name="outputLocation">The location of the file to write to</param>
        public void WriteReqFieldReport(string outputLocation)
        {
            SetRequiredFieldsAndParseTables();
            var fieldsources = GetFieldSources(RequiredFields, FieldDescriptors);
            WriteRequiredFields(RequiredFields, fieldsources, outputLocation);
        }
        /// <summary>
        /// Writes the report of the fields found in the inputs and their values per candidate and donor
        /// </summary>
        /// <param name="outputLocation"></param>
        public void WriteFieldReport(string outputLocation)
        {
            SetRequiredFieldsAndParseTables();
            CreateCandsAndDons();
            SetFields();

            WriteFieldFeport(Candidates, Donors[0], Fields, outputLocation, _cancellationToken);

        }


        /// <summary>
        /// Deserializes table files, creates descriptors, and then creates the required fields dictionary
        /// </summary>
        private void SetRequiredFields()
        {
            FieldDescriptors = CreateFieldDescriptors(Inputs.Derived_File, GetHeaders(CandidateTable), GetHeaders(DonorTable));
            LookUpTableDescriptors = !string.IsNullOrWhiteSpace(Inputs.Tables_File) ? DeseralizeTableInput(Inputs.Tables_File) : new List<ITableDescriptor>();
                                      
            RequiredFields = new RequiredFieldHelper(_cancellationToken).GetRequiredFields(PolicySystem, FieldDescriptors, LookUpTableDescriptors);
        }

        /// <summary>
        /// Creates the candidate and donor tables
        /// </summary>
        private void ParseCandAndDonTables()
        {
            CandidateTable = new DataSourceTable("cand", BuildTableFromDescriptor(Inputs.CandidateDescriptor, _cancellationToken));
            DonorTable = new DataSourceTable("don", BuildTableFromDescriptor(Inputs.DonorDescriptor, _cancellationToken));
        }

        /// <summary>
        /// Creates the candidate and donor lists
        /// </summary>
        private void CreateCandsAndDons()
        {
            Candidates = ParseCandidateTable(CandidateTable, RequiredFields);
            Donors = ParseDonorTable(DonorTable, RequiredFields);
        }

        /// <summary>
        /// Creates the field dictionary to use for the matchrun
        /// </summary>
        private void SetFields()
        {
            Fields = CreateFields(RequiredFields, FieldDescriptors, LookUpTableDescriptors);
        }
    }
}
