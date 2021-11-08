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
        public Inputs Inputs { get; set; }

        public List<IFieldDescriptor> DerivedFieldDescriptors { get; set; }
        public List<ITableDescriptor> TableDescriptors { get; set; }
        public Dictionary<string, IField> Fields { get; set; }
        public PolicySystem PolicySystem { get; set; }

        public Table CandidateTable { get; set; }
        public List<string> CandidateHeaders { get; set; }
        public List<Candidate> Candidates { get; set; }

        public Table DonorTable { get; set; }
        public List<string> DonorHeaders { get; set; }
        public List<Donor> Donors { get; set; }

        private readonly CancellationToken _cancellationToken;

        public MatchRunSystem()
        {
            DerivedFieldDescriptors = new List<IFieldDescriptor>();
            TableDescriptors = new List<ITableDescriptor>();
        }
        public MatchRunSystem(Inputs inputs, CancellationToken token = default)
        {
            Inputs = inputs;

            _cancellationToken = token;

            DerivedFieldDescriptors = new List<IFieldDescriptor>();
            TableDescriptors = new List<ITableDescriptor>();
        }

        public void CreatePolicySystem()
        {
            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);
        }

        public Validation_Results_Output ValidatePolicy()
        {
            PolicySystem.ValidatePolicy(Inputs.Screened_File);
            return PolicySystem.Validation_results;
        }

        public void SetRequiredFields(OutputType outputType)
        {
            if (!string.IsNullOrWhiteSpace(Inputs.Derived_File))
            {
                DerivedFieldDescriptors = DeseralizeDerivedInput(Inputs.Derived_File);
            }
            if (!string.IsNullOrWhiteSpace(Inputs.Tables_File))
            {
                TableDescriptors = DeseralizeTableInput(Inputs.Tables_File);
            }

            PolicySystem.SetRequiredFields(DerivedFieldDescriptors, TableDescriptors, outputType, _cancellationToken);
        }

        public void ParseCandAndDonTables()
        {
            CandidateTable = BuildTableFromDescriptor(Inputs.CandidateDescriptor, false, null, _cancellationToken);
            CandidateHeaders = ReturnTableColumns(CandidateTable);

            DonorTable = BuildTableFromDescriptor(Inputs.DonorDescriptor, false, null, _cancellationToken);
            DonorHeaders = ReturnTableColumns(DonorTable);
        }

        public (bool valid, List<string> missingfields) ValidateFields()
        {
            return FieldHelper.ValidateFields(CandidateHeaders, DonorHeaders, PolicySystem.RequiredFields, DerivedFieldDescriptors);
        }

        public void CreateCandsAndDons(bool allfields)
        {
            Candidates = ParseCandidateTable(CandidateTable, PolicySystem.RequiredFields, allfields);
            Donors = ParseDonorTable(DonorTable, PolicySystem.RequiredFields, allfields);
        }

        public void SetFields()
        {
            Fields = CreateFields(PolicySystem.RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors, TableDescriptors);
        }

        public List<Candidate> RunMatchRun()
        {
            Candidates = PolicySystem.RunMatchRun(Candidates, Donors[0], Fields, _cancellationToken);
            return Candidates;
        }

        public void WriteCandsToFile(OutputType outputType, string outputLocation)
        {
            PolicySystem.MRFunction.WriteCandidatesToFile(Candidates, Donors[0], Fields, outputType, outputLocation, _cancellationToken);
        }

        public void WriteReqFieldReport(string outputLocation)
        {
            var fieldsources = GetFieldSources(PolicySystem.RequiredFields, CandidateHeaders, DonorHeaders, DerivedFieldDescriptors);
            WriteRequiredFields(PolicySystem.RequiredFields, fieldsources, outputLocation);
        }
    }
}
