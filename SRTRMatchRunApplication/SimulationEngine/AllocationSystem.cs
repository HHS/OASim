using MatchRunEngine;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using static MatchRunEngine.DataFile;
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
        /// The Queue of Events to parse to update/create candidates or allocate organs
        /// </summary>
        public Queue<IEvent> Events { get; set; }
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
        public MRFunction MRFunction { get; set; }
        /// <summary>
        /// The results of the allocations
        /// </summary>
        public List<Placement> Placements = new();
        /// <summary>
        /// The results of offers saved if flag is on
        /// </summary>
        public List<Offer> Offers = new();
        /// <summary>
        /// The results of preplacements saved if flag is on
        /// </summary>
        public List<Preplacement> Preplacements = new();
        /// <summary>
        /// Flag for logging
        /// </summary>
        public bool LogInfo { get; set; }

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

            MRFunction = new MRFunction(CancelToken);
            LogInfo = Log.IsEnabled(Serilog.Events.LogEventLevel.Information);
        }

        /// <summary>
        /// Creates the candidates and events for the allocationsystem
        /// </summary>
        /// <param name="reqfields">The dictionary of requiredfields for the system</param>
        /// <param name="cutoff">The nullable cutoff date to parse events by</param>
        public void CreateData(Dictionary<string, RequiredField> reqfields, DateTime? cutoff)
        {
            var cand_files = BuildDataFilesFromDirectory(Inputs.Candidate_Folder);
            var don_files = BuildDataFilesFromDirectory(Inputs.Donor_Folder);

            // combine files and remove duplicates 
            var all_files = cand_files.Concat(don_files).GroupBy(x => x.Name).Select(y => y.First()).ToList();

            Events = ParseEvents(all_files, reqfields);
            // select events before cutoff if one is used
            if (cutoff != null)
            {
                Events = new Queue<IEvent>(Events.Where(x => x.Event_datetime < cutoff));
            }
            CancelToken.ThrowIfCancellationRequested();
            Candidates = CreateCandidatesForSimulation(cand_files, Events, reqfields);
        }

        /// <summary>
        /// Runs the simulation by going through all the events
        /// </summary>
        /// <param name="output_file">The output file to use for writing the null results</param>
        /// <param name="save_offers">If true, the system will save all offers made</param>
        /// <param name="progress">The progress indicator to use</param>
        public async Task RunSimulationAsync(string output_file, bool save_offers, IProgress<int> progress)
        {
            var updateprogress = 0;
            if (progress != null) progress.Report(updateprogress);

            var allocstarted = false;

            await Task.Run(() =>
            {
                while (Events.Count > 0)
                {
                    var update = Events.Dequeue();
                    if (update is Don_Event)
                    {
                        if (!allocstarted)
                        {
                            Events.TrimExcess();
                            GC.Collect();
                            allocstarted = true;
                        }
                        CancelToken.ThrowIfCancellationRequested();
                        var donor = (update as Don_Event).CreateDonor();
                        var eligible_cands = ReturnEligibleCandidates(Candidates, update.Event_datetime);
                        Allocate(eligible_cands, donor, update.Event_datetime, save_offers, output_file);
                        // clear matchrunresults after allocation
                        foreach (var cand in eligible_cands)
                        {
                            cand.MatchRunResult = null;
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
            });
        }

        /// <summary>
        /// Runs the matchrun and placement model to allocate the organ
        /// </summary>
        /// <param name="candidates">The list of candidates to run</param>
        /// <param name="donor">The donor to run</param>
        /// <param name="update_datetime">The datetime of the allocation</param>
        /// <param name="save_offers">If true, save all offers</param>
        /// <param name="output_file">The location of the output (used to write null cand data)</param>
        public void Allocate(List<Candidate> candidates, Donor donor, DateTime update_datetime, bool save_offers, string output_file)
        {
            // clear the cache for each allocation
            //MRFunction.CandDonValues.Clear();
            // go through organ allocations
            foreach (var allocation in Metapolicy.OrganAllocations)
            {
                // check if policyfilter matches
                if (allocation.PolicyFilter.Evaluate(donor, null, null, Fields, null))
                {
                    if (LogInfo) Log.Information("Donor matches OrganAllocation {@doninfo}", new { donid = donor.Id, filter = allocation.Name });
                    // select cands that match the listing filter
                    var matching_cands = new List<Candidate>();
                    foreach (var cand in candidates.Where(x => !x.Transplanted))
                    {
                        if (allocation.ListingFilter.Evaluate(donor, cand, candidates, Fields, null))
                        {
                            if (LogInfo) Log.Information("Candidate matches OrganAllocation {@candinfo}", new { candid = cand.Id, filter = allocation.Name });
                            matching_cands.Add(cand);
                        }
                        else if (LogInfo) Log.Information("Candidate does not match OrganAllocation {@candinfo}", new { candid = cand.Id, filter = allocation.Name });
                    }
                    // run the matchrun based on the allocation policy
                    matching_cands = MRFunction.RunMRFunction(Metapolicy.PolicySystems[allocation.Policy], matching_cands, donor, Fields);
                    // filter down to potential recipients (offered result)
                    // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
                    var potential_recipients = matching_cands.Where(c => c.MatchRunResult is PotentialRecipient).ToList();
                    var null_cand_ids = matching_cands.Where(x => x.MatchRunResult is Null_Data).Select(x => x.Id).ToHashSet();
                    // if any candidates couldn't be matched because of null values, output them to file
                    if (null_cand_ids.Count > 0)
                    {
                        var filename = Index + "_" + donor.Id + "_" + "null_candidates.csv";
                        var null_cands_output_file = Path.Combine(Path.GetDirectoryName(output_file), filename);
                        MRFunction.WriteNullCandidateIDsToFile(null_cand_ids.ToList(), donor.Id, null_cands_output_file);
                    }
                    // filter the candidates based on the matchrunsegments
                    foreach (var segment in allocation.MatchRunSegments)
                    {
                        // filter to candidates ranked after the previous offer
                        var filtered_cands = new List<Candidate>();
                        foreach (var cand in potential_recipients.Where(x => !x.Transplanted && !(x.MatchRunResult as PotentialRecipient).Offered))
                        {
                            if (segment.SegmentFilter.Evaluate(donor, cand, potential_recipients, Fields, null))
                            {
                                if (LogInfo) Log.Information("Candidate matches SegmentFilter {@candinfo}", new { candid = cand.Id, segment = segment.Name });
                                filtered_cands.Add(cand);
                            }
                            else if (LogInfo) Log.Information("Candidate does not match SegmentFilter {@candinfo}", new { candid = cand.Id, segment = segment.Name });
                        }
                        // run the preplacement model
                        if (segment.PreplacementModel != null)
                        {
                            var preplacementResult = Metapolicy.PreplacementModels[segment.PreplacementModel].PreplaceOrgan(donor, filtered_cands, Fields, Random, potential_recipients);
                            if (preplacementResult.Outcome == PreplacementOutcome.non_utilized)
                            {
                                // remove organs from donor
                                foreach (var remove in segment.OnFailure.Remove)
                                {
                                    var organ = remove.Evaluate(donor, null, null, Fields, null);
                                    if (donor.Organs.Remove(organ))
                                    {
                                        Placements.Add(new Placement(update_datetime, Index + 1, donor.Id, "", "", organ, preplacementResult.ModelName));
                                        if (save_offers) Preplacements.Add(new Preplacement(update_datetime, Index + 1, donor.Id, "", preplacementResult.ModelName, preplacementResult.Outcome.ToString(), preplacementResult.PreplacedProb));
                                        if (LogInfo) Log.Information("{@organ} removed from Donor {@donor} after non-utilization decision", organ, donor.Id);
                                    }
                                    if (!donor.Organs.Any()) return;
                                }
                                // check if we need to end the matchrun
                                if (segment.OnFailure.EndMatchRun.Evaluate(donor, null, null, Fields, null))
                                {
                                    break;
                                }
                                else continue;
                            }
                            else if (preplacementResult.Outcome == PreplacementOutcome.assigned)
                            {
                                // if a candidate was found, set them as transplanted
                                var candidate = filtered_cands.First(x => x.Id == preplacementResult.PlacedCandId);
                                candidate.Transplanted = true;
                                var rank = (candidate.MatchRunResult as PotentialRecipient).Rank.ToString();
                                // remove organ(s) from donor and record transplant to recipient
                                foreach (var remove in segment.OnSuccess.Remove)
                                {
                                    var organ = remove.Evaluate(donor, candidate, filtered_cands, Fields, null);
                                    if (donor.Organs.Remove(organ))
                                    {
                                        Placements.Add(new Placement(update_datetime, Index + 1, donor.Id, preplacementResult.PlacedCandId, rank, organ, preplacementResult.ModelName));
                                        if (save_offers) Preplacements.Add(new Preplacement(update_datetime, Index + 1, donor.Id, preplacementResult.PlacedCandId, preplacementResult.ModelName, preplacementResult.Outcome.ToString(), preplacementResult.PreplacedProb));
                                        if (LogInfo) Log.Information("{@organ} removed from Donor {@donor} after assigned placement with Candidate {@candidate}", organ, donor.Id, candidate.Id);
                                    }
                                    if (!donor.Organs.Any()) return;
                                }
                                // check if we need to end the matchrun
                                if (segment.OnSuccess.EndMatchRun.Evaluate(donor, candidate, filtered_cands, Fields, null))
                                {
                                    break;
                                }
                                else continue;
                            }
                            else if (preplacementResult.Outcome == PreplacementOutcome.delegated)
                            {
                                if (save_offers) Preplacements.Add(new Preplacement(update_datetime, Index + 1, donor.Id, preplacementResult.PlacedCandId, preplacementResult.ModelName, preplacementResult.Outcome.ToString(), preplacementResult.PreplacedProb));
                                if (LogInfo) Log.Information("Donor {@donor} has been delegated to be placed", donor.Id);
                            }
                        }
                        // run the placement model
                        var placementResult = Metapolicy.PlacementModels[segment.PlacementModel].PlaceOrgan(donor, filtered_cands, Fields, Random, potential_recipients);
                        // OnSuccess
                        if (placementResult.Outcome)
                        {
                            // if a candidate was found, set them as transplanted
                            var candidate = filtered_cands.First(x => x.Id == placementResult.PlacedCandId);
                            candidate.Transplanted = true;
                            var rank = (candidate.MatchRunResult as PotentialRecipient).Rank.ToString();
                            // record offers if flag is set
                            if (save_offers)
                            {
                                var segment_name = "\"" + segment.Name + "\"";
                                foreach (var decline in placementResult.Declines)
                                {
                                    var declined_rank = (Candidates[decline.id].MatchRunResult as PotentialRecipient).Rank.ToString();
                                    Offers.Add(new Offer(update_datetime, Index + 1, donor.Id, decline.id, declined_rank, false, segment_name, decline.probability));
                                }
                                Offers.Add(new Offer(update_datetime, Index + 1, donor.Id, placementResult.PlacedCandId, rank, true, segment_name, placementResult.PlacedProb));
                            }
                            // remove organ(s) from donor and record transplant to recipient
                            foreach (var remove in segment.OnSuccess.Remove)
                            {
                                var organ = remove.Evaluate(donor, candidate, filtered_cands, Fields, null);
                                if (donor.Organs.Remove(organ))
                                {
                                    Placements.Add(new Placement(update_datetime, Index + 1, donor.Id, placementResult.PlacedCandId, rank, organ, placementResult.ModelName));
                                    if (LogInfo) Log.Information("{@organ} removed from Donor {@donor} after placement with Candidate {@candidate}", organ, donor.Id, candidate.Id);
                                }
                                if (!donor.Organs.Any()) return;
                            }
                            // check if we need to end the matchrun
                            if (segment.OnSuccess.EndMatchRun.Evaluate(donor, candidate, filtered_cands, Fields, null))
                            {
                                break;
                            }
                        }
                        // OnFailure
                        else
                        {
                            // record offers if flag is set
                            if (save_offers)
                            {
                                var segment_name = "\"" + segment.Name + "\"";
                                foreach (var decline in placementResult.Declines)
                                {
                                    var declined_cand = Candidates[decline.id];
                                    var declined_rank = (declined_cand.MatchRunResult as PotentialRecipient).Rank.ToString();
                                    Offers.Add(new Offer(update_datetime, Index + 1, donor.Id, decline.id, declined_rank, false, segment_name, decline.probability));
                                }
                                Offers.Add(new Offer(update_datetime, Index + 1, donor.Id, "", "", false, segment_name, 0));
                            }
                            // remove organs from donor
                            foreach (var remove in segment.OnFailure.Remove)
                            {
                                var organ = remove.Evaluate(donor, null, null, Fields, null);
                                if (donor.Organs.Remove(organ))
                                {
                                    Placements.Add(new Placement(update_datetime, Index + 1, donor.Id, "", "", organ, placementResult.ModelName));
                                    if (LogInfo) Log.Information("{@organ} removed from Donor {@donor} after no placement", organ, donor.Id);
                                }
                                if (!donor.Organs.Any()) return;
                            }
                            // check if we need to end the matchrun
                            if (segment.OnFailure.EndMatchRun.Evaluate(donor, null, null, Fields, null))
                            {
                                break;
                            }
                        }
                    }
                }
                else if (LogInfo)
                {
                    Log.Information("Donor does not match OrganAllocation {@doninfo}", new { donid = donor.Id, filter = allocation.Name });
                }
            }
            if (LogInfo && donor.Organs.Any())
            {
                Log.Information("Donor {@donor} had remaining organs discarded: {@organs}", donor.Id, string.Join(",", donor.Organs));
            }
        }
    }
}
