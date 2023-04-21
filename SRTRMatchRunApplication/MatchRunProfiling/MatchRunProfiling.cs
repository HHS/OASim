using BenchmarkDotNet.Attributes;
using MatchRunEngine;
using SimulationEngine;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataFile;
using BenchmarkDotNet.Diagnostics.Windows.Configs;

namespace MatchRunProfiling
{
    [EtwProfiler]
    public class MatchRunProfiling
    {
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
            "..", "..", "..", "..", "Scratch_And_Prototypes", "KI2022_01_Testing");
        static readonly string cand_folder = Path.Combine(input_root, "Candidate_Data");
        static readonly string don_folder = Path.Combine(input_root, "Donor_Data");
        static readonly string metapolicy_path = Path.Combine(input_root, "MetapolicyKI2022_01_Current.yml");
        static readonly int seed = 9384934;

        private AllocationSystem? allocation_system;
        private Metapolicy? metapolicy;
        private List<Candidate>? candidates;
        private Dictionary<string, IField>? fields;
        private Donor? donor;

        private void SetUpAllocation()
        {
            // set up AllocationSystem
            var inputs = new IterationInputs
            {
                Candidate_Folder = cand_folder,
                Donor_Folder = don_folder
            };
            var cand_headers = GetHeaders(cand_folder);
            var don_headers = GetHeaders(don_folder);
            metapolicy = new Metapolicy(metapolicy_path);
            var required_fields = metapolicy.GetRequiredFields();
            var field_descriptors = FieldHelper.CreateFieldDescriptors(metapolicy.DerivedFieldDescriptors, cand_headers, don_headers);
            fields = FieldHelper.CreateFields(required_fields, field_descriptors, metapolicy.LookUpTableDescriptors);
            allocation_system = new AllocationSystem(1, inputs, metapolicy, fields, seed);

            // set up data
            allocation_system.CreateData(required_fields, null);
            for (int i = 0; i < allocation_system.Events.Count; i++)
            {
                var update = allocation_system.Events.Dequeue();
                if (update is Don_Event)
                {
                    donor = (update as Don_Event)?.CreateDonor();
                    candidates = Candidate.ReturnEligibleCandidates(allocation_system.Candidates, update.Event_datetime);
                    break;
                }
                else if (update is Cand_Event)
                {
                    (update as Cand_Event)?.UpdateCand(allocation_system.Candidates[update.Id]);
                }
            }
        }

        [GlobalSetup(Target = nameof(AllocateBenchmark))]
        public void GlobalSetup()
        {
            SetUpAllocation();
        }

        [Benchmark]
        public List<(string cand_id, string organ, string rank, HashSet<string> null_cand_ids)> AllocateBenchmark()
        {
            var results = allocation_system?.Allocate(candidates, donor);
            return results ?? new List<(string cand_id, string organ, string rank, HashSet<string> null_cand_ids)>();
        }

    }
}
