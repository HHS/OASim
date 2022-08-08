using MatchRunEngine;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using static MatchRunEngine.DataSourceTable;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.Candidate;
using Serilog;

namespace SimulationEngine
{
    /// <summary>
    /// The AllocationSystem allocates organs by running through the events 
    /// </summary>
    public class AllocationSystem
    {
        /// <summary>
        /// The Metapolicy to use for allocation
        /// </summary>
        public Metapolicy Metapolicy { get; set; }
        /// <summary>
        /// The Dictionary of Fields to use to run the allocation
        /// </summary>
        public Dictionary<string, IField> Fields { get; set; }
        /// <summary>
        /// The CancellationToken to use to stop the run early
        /// </summary>
        private CancellationToken CancelToken { get; set; }
        /// <summary>
        /// The candidate and donor folders to parse
        /// </summary>
        public IterationInputs Inputs { get; set; }
        /// <summary>
        /// The Dictionary of Candidates at however many events have been parsed
        /// </summary>
        public Dictionary<string, Candidate> Candidates { get; set; }
        /// <summary>
        /// The List of Events to parse to update/create candidates or allocate organs
        /// </summary>
        public List<IEvent> Events { get; set; }
        /// <summary>
        /// The order of this iteration used for random numbers and output
        /// </summary>
        public int Index { get; set; }
        /// <summary>
        /// The random seed that was used to create Random
        /// </summary>
        public int Random_Seed { get; set; }
        /// <summary>
        /// The random number generator created from the Random_Seed
        /// </summary>
        public Random Random { get; set; }
        /// <summary>
        /// The Matchrun function to use for running the matchrun
        /// </summary>
        public MRFunction MRFunction { get; set; } = new MRFunction();
        /// <summary>
        /// The results of the allocation saved as the date, iteration index, don_id and cand_id and organ
        /// </summary>
        public List<(DateTime, string, string, string, string)> results = new List<(DateTime, string, string, string, string)>();

        /// <summary>
        /// The constructor for the allocation system
        /// </summary>
        /// <param name="iteration">The order of this allocationsystem</param>
        /// <param name="inputs">The candidate and donor folders</param>
        /// <param name="metapolicy">The metapolicy to use for allocation</param>
        /// <param name="randomseed">The base seed to use to create the random seed</param>
        /// <param name="token">The cancellationtoken to stop the run early</param>
        public AllocationSystem(int iteration, IterationInputs inputs, Metapolicy metapolicy, Dictionary<string, IField> fields, int randomseed, CancellationToken token = default)
        {
            Index = iteration;
            Inputs = inputs;
            Metapolicy = metapolicy;
            Fields = fields;

            // create random seed and new random
            Random_Seed = randomseed + Index * 100;
            Random = new Random(Random_Seed);

            CancelToken = token;
        }

        /// <summary>
        /// Creates the candidates and events for the allocationsystem
        /// </summary>
        /// <param name="reqfields">The dictionary of requiredfields for the system</param>
        /// <param name="cutoff">The nullable cutoff date to parse events by</param>
        public void CreateData(Dictionary<string, RequiredField> reqfields, DateTime? cutoff)
        {
            var cand_tables = BuildTablesFromDirectory(Inputs.Candidate_Folder);
            var don_tables = BuildTablesFromDirectory(Inputs.Donor_Folder);

            // combine tables and remove duplicates 
            var alltables = cand_tables.Concat(don_tables).GroupBy(x => x.Name).Select(y => y.First()).ToList();

            Events = ParseEvents(alltables, reqfields);
            // select events before cutoff if one is used
            if (cutoff != null)
            {
                Events = Events.Where(x => x.Event_datetime < cutoff).ToList();
            }
            Candidates = CreateCandidatesForSimulation(cand_tables, Events, reqfields);
        }

        /// <summary>
        /// Runs the simulation by going through all the events
        /// </summary>
        /// <param name="output_file">The output file to use for writing the null results</param>
        /// <param name="progress">The progress indicator to use</param>
        /// <returns>The task with the number of events parsed</returns>
        public async Task<int> RunSimulationAsync(string output_file, IProgress<int> progress)
        {
            var updateprogress = 0;
            if (progress != null) progress.Report(updateprogress);

            int processCount = await Task.Run(() =>
            {
                for (int i = 0; i < Events.Count; i++)
                {
                    var update = Events[i];
                    if (update is Don_Event)
                    {
                        var donor = (update as Don_Event).CreateDonor();
                        var allocations = Allocate(ReturnEligibleCandidates(Candidates, update.Event_datetime), donor);
                        // add to output
                        foreach (var allocation in allocations)
                        {
                            results.Add((update.Event_datetime, (Index + 1).ToString(), donor.Id, allocation.cand_id, allocation.organ));
                            // if any candidates couldn't be matched because of null values, output them to file
                            if (allocation.null_cand_ids.Count > 0)
                            {
                                var filename = Index + "_" + i + "_" + "null_candidates.csv";
                                var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), filename);
                                MRFunction.WriteNullCandidateIDsToFile(allocation.null_cand_ids.ToList(), donor.Id, null_cands_output_file);
                            }
                        }
                        if (progress != null)
                        {
                            updateprogress++;
                            progress.Report((updateprogress));
                        }
                    }
                    else if (update is Cand_Event && !(Candidates[update.Id].Transplanted))
                    {
                        (update as Cand_Event).UpdateCand(Candidates[update.Id]);
                    }
                }
                return Events.Count;
            });
            return processCount;
        }

        /// <summary>
        /// Runs the matchrun and placement model to allocate the organ
        /// </summary>
        /// <param name="candidates">The list of candidates to run</param>
        /// <param name="donor">The donor to run</param>
        /// <returns>The id of the candidate that was placed and a set of ids that could not be assigned</returns>
        public List<(string cand_id, string organ, HashSet<string> null_cand_ids)> Allocate(List<Candidate> candidates, Donor donor)
        {
            var results = new List<(string cand_id, string organ, HashSet<string> null_cand_ids)>();
            // clear the cache
            MRFunction.CandDonValues.Clear();
            // go through organ allocations
            foreach (var allocation in Metapolicy.OrganAllocations)
            {
                var doninfo = new { donid = donor.Id, filter = allocation.Name };
                // check if policyfilter matches
                if (allocation.PolicyFilter.Evaluate(donor, null, null, Fields, MRFunction.CandDonValues))
                {
                    Log.Information("Donor matches OrganAllocation {@doninfo}", doninfo);
                    // select cands that match the listing filter
                    var matching_cands = new List<Candidate>();
                    foreach (var cand in candidates.Where(x => !x.Transplanted))
                    {
                        var candinfo = new { candid = cand.Id, filter = allocation.Name };
                        if (allocation.ListingFilter.Evaluate(donor, cand, candidates, Fields, MRFunction.CandDonValues))
                        {
                            Log.Information("Candidate matches OrganAllocation {@candinfo}", candinfo);
                            matching_cands.Add(cand);
                        }
                        Log.Information("Candidate does not match OrganAllocation {@candinfo}", candinfo);
                    }
                    // run the matchrun based on the allocation policy
                    matching_cands = MRFunction.RunMRFunction(Metapolicy.PolicySystems[allocation.Policy], matching_cands, donor, Fields, CancelToken);
                    // filter down to potential recipients (offered result)
                    // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
                    var potential_recipients = matching_cands.Where(c => c.MatchRunResults[donor.Id] is PotentialRecipient).ToList();
                    var null_cand_ids = matching_cands.Where(x => x.MatchRunResults[donor.Id] is Null_Data).Select(x => x.Id).ToHashSet();
                    // filter the candidates based on the matchrunsegments
                    //int last_offer = 0;
                    foreach (var segment in allocation.MatchRunSegments)
                    {
                        // filter to candidates ranked after the previous offer
                        //var unoffered_recipients = potential_recipients.FindAll(x => (x.MatchRunResults[donor.Id] as PotentialRecipient).Rank > last_offer);
                        var unoffered_recipients = potential_recipients.FindAll(x => !(x.MatchRunResults[donor.Id] as PotentialRecipient).Offered);
                        var filtered_cands = new List<Candidate>();
                        //foreach (var cand in potential_recipients.Where(x => !x.Transplanted))
                        foreach (var cand in unoffered_recipients)
                        {
                            var candinfo = new { candid = cand.Id, segment = segment.Name };
                            if (segment.SegmentFilter.Evaluate(donor, cand, potential_recipients, Fields, MRFunction.CandDonValues))
                            {
                                Log.Information("Candidate matches SegmentFilter {@candinfo}", candinfo);
                                filtered_cands.Add(cand);
                            }
                            else Log.Information("Candidate does not match SegmentFilter {@candinfo}", candinfo);
                        }
                        // run the placement model
                        var selected_cand = Metapolicy.PlacementModels[segment.PlacementModel].PlaceOrgan(donor, filtered_cands, Fields, Random);
                        // OnSuccess
                        if (selected_cand != null)
                        {
                            // if a candidate was found, set them as transplanted
                            var candidate = filtered_cands.First(x => x.Id == selected_cand);
                            candidate.Transplanted = true;
                            //last_offer = (candidate.MatchRunResults[donor.Id] as PotentialRecipient).Rank;
                            // remove organ(s) from donor and record transplant to recipient
                            foreach (var remove in segment.OnSuccess.Remove)
                            {
                                var organ = remove.Evaluate(donor, candidate, filtered_cands, Fields, MRFunction.CandDonValues);
                                donor.Organs.Remove(organ);
                                results.Add((selected_cand, organ, null_cand_ids));
                                Log.Information("{@organ} removed from Donor {@donor} after placement with Candidate {@candidate}", organ, donor.Id, candidate.Id);
                                if (!donor.Organs.Any()) return results;
                            }
                            // check if we need to end the matchrun
                            if (segment.OnSuccess.EndMatchRun.Evaluate(donor, candidate, filtered_cands, Fields, MRFunction.CandDonValues))
                            {
                                break;
                            }
                        }
                        // OnFailure
                        else
                        {
                            // remove organs from donor
                            //last_offer = potential_recipients.Count();
                            foreach (var remove in segment.OnFailure.Remove)
                            {
                                var organ = remove.Evaluate(donor, null, null, Fields, MRFunction.CandDonValues);
                                donor.Organs.Remove(organ);
                                results.Add(("", organ, null_cand_ids));
                                Log.Information("{@organ} removed from Donor {@donor} after no placement", organ, donor.Id);
                                if (!donor.Organs.Any()) return results;
                            }
                            // check if we need to end the matchrun
                            if (segment.OnFailure.EndMatchRun.Evaluate(donor, null, null, Fields, MRFunction.CandDonValues))
                            {
                                break;
                            }
                        }
                    }
                }
                else
                {
                    Log.Information("Donor does not match OrganAllocation {@doninfo}", doninfo);
                }
            }
            if (donor.Organs.Any())
            {
                Log.Information("Donor {@donor} had remaining organs discarded: {@organs}", donor.Id, string.Join(",", donor.Organs));
            }

            return results;
        }
    }
}
