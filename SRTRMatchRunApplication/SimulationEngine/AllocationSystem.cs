using MatchRunEngine;
using System;
using System.Collections.Generic;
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
            policySystem.mrFunction.CandDonValues.Clear();
            var (parsed_candidates, null_cand_ids) = policySystem.RunMatchRun(candidates, donor, Fields, token);
            var selected_cand = placementModel.PlaceOrgan(donor, parsed_candidates, Fields);
            return ValueTuple.Create(selected_cand, null_cand_ids);
        }
    }
}
