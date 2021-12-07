using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using static MatchRunEngine.TableHelper;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.FieldHelper;
using System.IO;
using System.Threading.Tasks;

namespace SimulationEngine
{
    /// <summary>
    /// The AllocationSystem runs the matchrun and then places the organ
    /// </summary>
    public class AllocationSystem
    {
        private SimulationSystem MainSystem { get; set; }

        private PolicySystem PolicySystem { get; set; }
        private Dictionary<string, IField> Fields { get; set; }

        public IterationInputs IterationInputs { get; set; }

        public Dictionary<string, Candidate> Candidates { get; set; }

        public List<IEvent> Events { get; set; }

        public int Index { get; set; }

        public int Random_Seed { get; set; }
        public Random Random { get; set; }

        public MRFunction MRFunction { get; set; } = new MRFunction();

        public List<(DateTime, string, string, string)> results = new List<(DateTime, string, string, string)>();

        public AllocationSystem(SimulationSystem system, int iteration)
        {
            MainSystem = system;
            IterationInputs = system.Inputs.Iterations[iteration];
            Index = iteration;
            // create policy system and fields for each iteraton to avoid concurrency errors with expressions
            PolicySystem = new PolicySystem(MainSystem.Inputs.Policy_File, MainSystem.Inputs.Screened_File);
            Fields = CreateFields(MainSystem.RequiredFields, MainSystem.FieldDescriptors, MainSystem.TableDescriptors);
        }

        public (bool valid, List<string> missingfields) ValidateAndCreateData()
        {
            var cand_tables = BuildTablesFromDirectory(IterationInputs.Candidate_Folder);
            var don_tables = BuildTablesFromDirectory(IterationInputs.Donor_Folder);
            // validate that all the required fields are found in this iterations data
            var cand_headers = ReturnTableColumns(cand_tables);
            var don_headers = ReturnTableColumns(don_tables);
            var descriptors = CreateFieldDescriptors(MainSystem.Inputs.Derived_File, cand_headers, don_headers);
            var validation_results = ValidateFields(MainSystem.RequiredFields, descriptors);
            if (!validation_results.valid)
            {
                return validation_results;
            }
            else
            {
                Events = ParseEvents(cand_tables.Concat(don_tables).ToList(), MainSystem.RequiredFields);
                // select events before cutoff if one is used
                if (MainSystem.CutoffDate != null)
                {
                    Events = Events.Where(x => x.Event_datetime < MainSystem.CutoffDate).ToList();
                }
                Candidates = CreateCandidatesForSimulation(cand_tables, Events, MainSystem.RequiredFields);
                // create random seed and new random
                Random_Seed = MainSystem.RandomSeed + Index * 100;
                Random = new Random(Random_Seed);

                return validation_results;
            }
        }

        public async Task<int> RunSimulation(string output_file, IProgress<int> progress)
        {
            int processCount = await Task.Run(() =>
            {
                for (int i = 0; i < Events.Count; i++)
                {
                    var update = Events[i];
                    if (update is Don_Event)
                    {
                        var donor = (update as Don_Event).CreateDonor();
                        var (cand_id, null_cand_ids) = Allocate(ReturnEligibleCandidates(Candidates, update.Event_datetime), donor);
                        // add to output
                        // todo: return as progress?
                        results.Add((update.Event_datetime, (Index + 1).ToString(), donor.Id, cand_id));
                        // if any candidates couldn't be matched because of null values, output them to file
                        if (null_cand_ids.Count > 0)
                        {
                            var filename = Index + "_" + i + "_" + "null_candidates.csv";
                            var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), filename);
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
                    if (progress != null)
                    {
                        progress.Report((i+1));
                    }
                }
                return Events.Count;
            });
            return processCount;
        }

        public (string cand_id, HashSet<string> null_cand_ids) Allocate(List<Candidate> candidates, Donor donor)
        {
            // clear the cache
            MRFunction.CandDonValues.Clear();
            // run the match run
            candidates = MRFunction.RunMRFunction(PolicySystem, candidates, donor, Fields, MainSystem._cancellationToken);
            // filter down to potential recipients (offered result)
            // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
            var potential_recipients = candidates.Where(c => c.MatchRunResults[donor.Id] is Offered).ToList();
            var null_cand_ids = candidates.Where(x => x.MatchRunResults[donor.Id] is Null_Data).Select(x => x.Id).ToHashSet();
            // place the organ
            var selected_cand = MainSystem.PlacementModel.PlaceOrgan(donor, potential_recipients, Fields, Random);
            return ValueTuple.Create(selected_cand, null_cand_ids);
        }
    }
}
