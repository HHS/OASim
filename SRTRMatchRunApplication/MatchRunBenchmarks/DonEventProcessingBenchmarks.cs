using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using MatchRunEngine;
using System.Linq;
using SimulationEngine;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataFile;
using System.Data;

namespace MatchRunBenchmarks
{
    /// <summary>
    /// The benchmarks in this class are designed to mimic the operation of
    /// AllocationSystem.Allocate() only broken out into individual
    /// subprocesses so that the components can be benchmarked separately.
    /// </summary>
    [ShortRunJob]
    public class DonorEventProcessingBenchmarks
    {
        //static readonly string input_root = Path.Combine("C:", "Users", "E28432", "Documents", "repositories", "OASim",
             //"Scratch_And_Prototypes", "KI2022_01_Testing");
        static readonly string input_root = Path.Combine("..", "..", "..", "..", "..", "..",
        "..", "..", "..", "..", "Scratch_And_Prototypes","KI2022_01_Testing");
        static readonly string cand_folder = Path.Combine(input_root, "Candidate_Data");
        static readonly string don_folder = Path.Combine(input_root, "Donor_Data");
        static readonly string metapolicy_path = Path.Combine(input_root, "MetapolicyKI2022_01_Current.yml");
        static readonly int seed = 9384934;

        private AllocationSystem allocation_system;
        private Metapolicy metapolicy;
        private List<Candidate> candidates;
        private Dictionary<string, IField> fields;
        private Donor donor;
        private List<Candidate> matching_cands;
        private OrganAllocation allocation;
        private List<Candidate> potential_recipients;
        private List<Candidate> filtered_cands;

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
            var required_fields = metapolicy.GetRequiredFields(OutputType.standard);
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
                    donor = (update as Don_Event).CreateDonor();
                    candidates = Candidate.ReturnEligibleCandidates(allocation_system.Candidates, update.Event_datetime);
                    break;
                }
                else if (update is Cand_Event)
                {
                    (update as Cand_Event).UpdateCand(allocation_system.Candidates[update.Id]);
                }
            }
        }

        private List<Candidate> GetMatchingCands()
        {
            // take the first OrganAllocations block (Dual Kidney-alone)
            allocation = metapolicy.OrganAllocations[0];
            var matching_cands = new List<Candidate>();
            foreach (var cand in candidates.Where(x => !x.Transplanted))
            {
                var candinfo = new { candid = cand.Id, filter = allocation.Name };
                if (allocation.ListingFilter.Evaluate(donor, cand, candidates, fields, allocation_system.MRFunction.CandDonValues))
                {
                    matching_cands.Add(cand);
                }
            }
            return matching_cands;
        }
        
        private List<Candidate> GetPotentialRecipients()
        {
            // run the match run
            var mr_candidates = allocation_system.MRFunction.RunMRFunction(metapolicy.PolicySystems[allocation.Policy], matching_cands, donor, fields);

            // select the potential recipients
            return mr_candidates.Where(c => c.MatchRunResults[donor.Id] is PotentialRecipient).ToList();
        }

        private List<Candidate> GetFilteredCandidates()
        {
            // take the first MatchRunSegments block (Dual kidney-alone donor, first kidney)
            var segment = allocation.MatchRunSegments[0];
            var filtered_cands = new List<Candidate>();
            foreach (var cand in potential_recipients.Where(x => !x.Transplanted))
            {
                var candinfo = new { candid = cand.Id, segment = segment.Name };
                if (segment.SegmentFilter.Evaluate(donor, cand, potential_recipients, fields, allocation_system.MRFunction.CandDonValues))
                {
                    filtered_cands.Add(cand);
                }
            }

            return filtered_cands;
        }

        [GlobalSetup(Targets = new[] {nameof(AllocateBenchmark), nameof(AllocateStep1MatchingCands), nameof(AllocateStep0PolicyFilter)})]
        public void GlobalSetup()
        {
            SetUpAllocation();
        }

        [GlobalSetup(Target = nameof(AllocateStep2RunMatchRun))]
        public void GlobalSetupRunMatchRun()
        {
            GlobalSetup();
            matching_cands = GetMatchingCands();
        }

        [GlobalSetup(Target = nameof(AllocateStep3SegmentFilter))]
        public void GlobalSetupSegmentFilter()
        {
            GlobalSetupRunMatchRun();
            potential_recipients = GetPotentialRecipients();
        }

        [GlobalSetup(Target = nameof(AllocateStep4PlaceOrgan))]
        public void GlobalSetupPlaceOrgan()
        {
            GlobalSetupSegmentFilter();
            filtered_cands = GetFilteredCandidates();
        }

        [Benchmark]
        public List<(string cand_id, string organ, string rank, HashSet<string> null_cand_ids)> AllocateBenchmark()
        {
            var results = allocation_system.Allocate(candidates, donor);
            return results;
        }

        [Benchmark]
        public bool AllocateStep0PolicyFilter()
        {
            return metapolicy.OrganAllocations[0].PolicyFilter.Evaluate(donor, null, null, fields, allocation_system.MRFunction.CandDonValues);
        }

        [Benchmark]
        public List<Candidate> AllocateStep1MatchingCands()
        {
            return GetMatchingCands();
        }

        [Benchmark]
        public List<Candidate> AllocateStep2RunMatchRun()
        {
            return GetPotentialRecipients();
        }

        [Benchmark]
        public List<Candidate> AllocateStep3SegmentFilter()
        {
            return GetFilteredCandidates();
        }

        [Benchmark]
        public string AllocateStep4PlaceOrgan()
        {
            var segment = allocation.MatchRunSegments[0];
            return metapolicy.PlacementModels[segment.PlacementModel].PlaceOrgan(donor, filtered_cands, fields, allocation_system.Random);
        }
    }
}
