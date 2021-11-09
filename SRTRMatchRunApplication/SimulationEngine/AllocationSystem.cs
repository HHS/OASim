using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SimulationEngine
{
    /// <summary>
    /// The AllocationSystem runs the matchrun and then places the organ
    /// </summary>
    public class AllocationSystem
    {
        /// <summary>
        /// The policy system used by this allocation system.
        /// </summary>
        public MatchRunSystem MatchRunSystem { get; set; }

        /// <summary>
        /// The placement model used by this allocation system.
        /// </summary>
        public IPlacementModel PlacementModel { get; set; }

        /// <summary>
        /// The fields required by this allocation system. This includes the
        /// required fields from the policy system, plus any additional
        /// requirements from the placement model.
        /// </summary>
        public Dictionary<string, RequiredField> RequiredFields { get; set; }

        /// <summary>
        /// Constructor for the Allocation System
        /// </summary>
        /// <param name="policysystem">The PolicySystem to use</param>
        /// <param name="placement_file">The location of the placement file</param>
        /// <param name="placement_type">The type of placement</param>
        public AllocationSystem(PolicySystem policysystem, string placement_file, Model_Type placement_type)
        {
            MatchRunSystem = new MatchRunSystem
            {
                PolicySystem = policysystem
            };

            IPlacementModel placement_model = placement_type switch
            {
                Model_Type.fixed_offer => new FixedOfferModel(placement_file),
                Model_Type.offer_acceptance => new OfferAcceptanceModel(placement_file),
                Model_Type.offer_only => new OfferOnlyModel(placement_file),
                _ => throw new NotImplementedException(),
            };
            PlacementModel = placement_model;
        }

        /// <summary>
        /// Determine the required fields for the allocation system and store
        /// them in the <c>RequiredFields</c> property.
        /// </summary>
        /// <param name="derivedfile_list">List of descriptors from the derived fields file.</param>
        /// <param name="tablesfile_list">List of descriptors from the tables file.</param>
        /// <param name="output_type">Selected output type for the run.</param>
        /// <param name="token">Cancellation token from the calling environment.</param>
        public void SetRequiredFields(List<IFieldDescriptor> derivedfile_list, List<ITableDescriptor> tablesfile_list, OutputType output_type, CancellationToken token = default)
        {
            // temp fix to make allocation system work with new matchrunsystem and no reqfields in policysystem
            MatchRunSystem.DerivedFieldDescriptors = derivedfile_list;
            MatchRunSystem.TableDescriptors = tablesfile_list;
            MatchRunSystem.OutputType = output_type;
            MatchRunSystem.ParseTablesAndSetRequiredFields();
            // this is a bit of a hack - it points the allocation system requiredFields and policy system requiredfields references at the same object
            // the fields added to the allocation system's requiredFields will also be added to the policy system's requiredfields
            // this should be OK as long as we are not actually using the policy system required fields for anything
            // we could replace it with a deep clone if we needed to keep the two dictionaries separate in the future,
            // or create a separate dictionary and merge them together
            RequiredFields = MatchRunSystem.RequiredFields;
            PlacementModel.AddRequiredFields(RequiredFields);
        }

        /// <summary>
        /// Allocate an organ using this allocation system.
        /// </summary>
        /// <param name="candidates">A list of candidates eligible to be included in the match run.</param>
        /// <param name="donor">The donor to allocate from.</param>
        /// <param name="Fields">The current candidate and donor field values.</param>
        /// <param name="token">A cancellation token from the calling environment.</param>
        /// <returns>The recipient's id (or null if the organ should be discarded) and a hash set of candidates with null values in critical fields.</returns>
        public (string cand_id, HashSet<string> null_cand_ids) Allocate(List<Candidate> candidates, Donor donor, Dictionary<string, IField> Fields, Random random, CancellationToken token = default)
        {
            // clear the cache
            MatchRunSystem.MRFunction.CandDonValues.Clear();
            //set system fields (temp)
            MatchRunSystem.Candidates = candidates;
            MatchRunSystem.Donors = new List<Donor>
            {
                donor
            };
            MatchRunSystem.Fields = Fields;
            // run the match run
            candidates = MatchRunSystem.RunMatchRun();
            // filter down to potential recipients (offered result)
            // Where() should preserve the relative ordering of the original list https://stackoverflow.com/a/6146742
            var potential_recipients = candidates.Where(c => c.MatchRunResults[donor.Id] is Offered).ToList();
            var null_cand_ids = candidates.Where(x => x.MatchRunResults[donor.Id] is Null_Data).Select(x => x.Id).ToHashSet();
            // place the organ
            var selected_cand = PlacementModel.PlaceOrgan(donor, potential_recipients, Fields, random);
            return ValueTuple.Create(selected_cand, null_cand_ids);
        }
    }
}
