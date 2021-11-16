using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Candidate;
using System.IO;

namespace SimulationEngine
{
    /// <summary>
    /// The AllocationSystem runs the matchrun and then places the organ
    /// </summary>
    public class AllocationSystem
    {
        public PolicySystem PolicySystem { get; set; }
        public IPlacementModel PlacementModel { get; set; }

        public IterationInputs IterationInputs { get; set; }

        public Dictionary<string, Candidate> Candidates { get; set; }

        public List<IEvent> Events { get; set; }

        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        public Dictionary<string, IField> Fields { get; set; }

        public DateTime? CutoffDateTime { get; set; }

        public Random Random { get; set; }

        private readonly CancellationToken _cancellationToken;



        public MRFunction MRFunction { get; set; } = new MRFunction();

        public AllocationSystem(PolicySystem policysystem, IPlacementModel placementModel, Dictionary<string, IField> fields, 
                                Dictionary<string, RequiredField> requiredfields, DateTime? cutoffDateTime, 
                                IterationInputs iterationInputs, int randomseed, CancellationToken cancellationToken = default)
        {
            PolicySystem = policysystem;
            PlacementModel = placementModel;
            RequiredFields = requiredfields;
            Fields = fields;
            CutoffDateTime = cutoffDateTime;
            IterationInputs = iterationInputs;
            Random = new Random(randomseed);

            _cancellationToken = cancellationToken;
        }

        public void SetCandidatesAndEvents()
        {
            var cand_tables = BuildTablesFromDirectory(IterationInputs.Candidate_Folder);
            var don_tables = BuildTablesFromDirectory(IterationInputs.Donor_Folder);
            Events = ParseEvents(cand_tables.Concat(don_tables).ToList(), RequiredFields);
            // select events before cutoff if one is used
            if (CutoffDateTime != null)
            {
                Events = Events.Where(x => x.Event_datetime < CutoffDateTime).ToList();
            }
            Candidates = CreateCandidatesForSimulation(cand_tables, Events, RequiredFields);
        }

        public void RunSimulation(string output_file)
        {
            foreach (var update in Events)
            {
                if (update is Don_Event)
                {
                    var donor = (update as Don_Event).CreateDonor();
                    var (cand_id, null_cand_ids) = Allocate(ReturnEligibleCandidates(Candidates, update.Event_datetime), donor);
                    // add to output
                    // todo: return as progress?
                    //allocation_results.Add((update.Event_datetime, (index + 1).ToString(), donor.Id, cand_id));
                    // if any candidates couldn't be matched because of null values, output them to file
                    if (null_cand_ids.Count > 0)
                    {
                        var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), "null_candidates.csv");
                        MRFunction.WriteNullCandidateIDsToFile(null_cand_ids.ToList(), null_cands_output_file);
                    }
                    // if organ was placed, set the candidate as transplanted
                    if (cand_id != null)
                    {
                        Candidates[cand_id].Transplanted = true;
                    }
                }
                else if (update is Cand_Event && !(Candidates[update.Id].Transplanted))
                {
                    (update as Cand_Event).UpdateCand(Candidates[update.Id]);
                }
            }
        }

        public (string cand_id, HashSet<string> null_cand_ids) Allocate(List<Candidate> candidates, Donor donor)
        {
            // clear the cache
            MRFunction.CandDonValues.Clear();
            // run the match run
            candidates = MRFunction.RunMRFunction(PolicySystem, candidates, donor, Fields, _cancellationToken);
            // filter down to potential recipients (offered result)
            // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
            var potential_recipients = candidates.Where(c => c.MatchRunResults[donor.Id] is Offered).ToList();
            var null_cand_ids = candidates.Where(x => x.MatchRunResults[donor.Id] is Null_Data).Select(x => x.Id).ToHashSet();
            // place the organ
            var selected_cand = PlacementModel.PlaceOrgan(donor, potential_recipients, Fields, Random);
            return ValueTuple.Create(selected_cand, null_cand_ids);
        }
    }
}
