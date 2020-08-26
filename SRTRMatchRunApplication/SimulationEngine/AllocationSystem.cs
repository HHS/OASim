using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SimulationEngine
{
    public class AllocationSystem
    {
        public PolicySystem policySystem { get; set; }

        public IPlacementModel placementModel { get; set; }

        public AllocationSystem(PolicySystem policysystem, IPlacementModel placementmodel)
        {
            policySystem = policysystem;
            placementModel = placementmodel;
        }

        public (string cand_id, HashSet<string> null_cand_ids) Allocate(List<DataClasses.Candidate> candidates, DataClasses.Donor donor, Dictionary<string, IField> Fields, CancellationToken token = default)
        {
            // clear the cache
            policySystem.mrFunction.CandDonValues.Clear();
            // run the match run
            var (parsed_candidates, null_cand_ids) = policySystem.RunMatchRun(candidates, donor, Fields, token);
            // filter down to potential recipients (screened candidates have tier -2, null candidates have tier -3)
            // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
            var potential_recipients = parsed_candidates.Where(c => c.MatchRunResult.tier >= 0).ToList();
            // place the organ
            var selected_cand = placementModel.PlaceOrgan(donor, potential_recipients, Fields);
            return ValueTuple.Create(selected_cand, null_cand_ids);
        }
    }
}
