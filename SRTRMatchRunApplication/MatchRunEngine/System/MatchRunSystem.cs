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
    public class MatchRunSystem
    {
        public MatchRunInputs Inputs { get; set; }

        public List<IFieldDescriptor> DerivedFieldDescriptors { get; set; } = new List<IFieldDescriptor>();
        public List<ITableDescriptor> TableDescriptors { get; set; } = new List<ITableDescriptor>();
        public Dictionary<string, IField> Fields { get; set; }

        public PolicySystem PolicySystem { get; set; }

        public OutputType OutputType { get; set; }

        public Table CandidateTable { get; set; }
        public List<string> CandidateHeaders { get; set; }
        public List<Candidate> Candidates { get; set; }

        public Table DonorTable { get; set; }
        public List<string> DonorHeaders { get; set; }
        public List<Donor> Donors { get; set; }

        public Dictionary<string, RequiredField> RequiredFields { get; set; }

        public MRFunction MRFunction { get; set; } = new MRFunction();

        private readonly CancellationToken _cancellationToken;

        public MatchRunSystem()
        {
        }
        public MatchRunSystem(MatchRunInputs inputs, OutputType outputType, CancellationToken token = default)
        {
            Inputs = inputs;
            OutputType = outputType;
            _cancellationToken = token;

            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);
        }

        public Validation_Results_Output ValidatePolicy()
        {
            PolicySystem.ValidatePolicy(Inputs.Screened_File);
            return PolicySystem.Validation_results;
        }

        public void ParseTablesAndSetRequiredFields()
        {
            SetRequiredFields();
            ParseCandAndDonTables();
        }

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

        private void ParseCandAndDonTables()
        {
            CandidateTable = BuildTableFromDescriptor(Inputs.CandidateDescriptor, false, null, _cancellationToken);
            CandidateHeaders = ReturnTableColumns(CandidateTable);

            DonorTable = BuildTableFromDescriptor(Inputs.DonorDescriptor, false, null, _cancellationToken);
            DonorHeaders = ReturnTableColumns(DonorTable);
        }

        public (bool valid, List<string> missingfields) ValidateFields()
        {
            return FieldHelper.ValidateFields(CandidateHeaders, DonorHeaders, RequiredFields, DerivedFieldDescriptors);
        }

        private void CreateCandsAndDons()
        {
            bool allfields = OutputType == OutputType.allfields;

            Candidates = ParseCandidateTable(CandidateTable, RequiredFields, allfields);
            Donors = ParseDonorTable(DonorTable, RequiredFields, allfields);
        }

        private void SetFields()
        {
            Fields = CreateFields(RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors, TableDescriptors);
        }

        public List<Candidate> RunMatchRun()
        {
            CreateCandsAndDons();
            SetFields();
            Candidates = MRFunction.RunMRFunction(PolicySystem.Policy, Candidates, Donors[0], Fields, PolicySystem.Screens,_cancellationToken);
            return Candidates;
        }

        public void WriteCandsToFile(string outputLocation)
        {
            MRFunction.WriteCandidatesToFile(Candidates, Donors[0], Fields, OutputType, outputLocation, _cancellationToken);
        }

        public void WriteReqFieldReport(string outputLocation)
        {
            var fieldsources = GetFieldSources(RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors);
            WriteRequiredFields(RequiredFields, fieldsources, outputLocation);
        }
    }
}
