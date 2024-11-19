using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using static MatchRunEngine.FieldHelper;
using static MatchRunEngine.TableDescriptor;
using static MatchRunEngine.DataHelper;

namespace SimulationEngine
{
    public class Metapolicy
    {
        /// <summary>
        /// The dictionary of Policy Systems used to validate the policy and create required fields
        /// </summary>
        public Dictionary<string, PolicySystem> PolicySystems { get; set; }
        /// <summary>
        /// The dictionary of placement models to use to place the allocated organs
        /// </summary>
        public Dictionary<string, IPlacementModel> PlacementModels { get; set; }
        /// <summary>
        /// The dictionary of preplacement models to use to decide what to do with the organs
        /// </summary>
        public Dictionary<string, IPreplacementModel> PreplacementModels { get; set; }
        /// <summary>
        /// List of derived field descriptors created from combining the derived field files
        /// </summary>
        public List<IFieldDescriptor> DerivedFieldDescriptors { get; set; }
        /// <summary>
        /// The list of lookup table descriptors created from combining the lookup table files
        /// </summary>
        public List<ITableDescriptor> LookUpTableDescriptors { get; set; }
        /// <summary>
        /// The list of organ allocations to use when running the metapolicy
        /// </summary>
        public List<OrganAllocation> OrganAllocations { get; set; }

        /// <summary>
        /// Constructor for the Metapolicy from the given file
        /// </summary>
        /// <param name="descriptor_file">The MetapolicyDescriptor file</param>
        public Metapolicy(string descriptor_file)
        {
            var descriptor = MetapolicyDescriptor.DeserializeMetapolicy(descriptor_file);
            OrganAllocations = descriptor.OrganAllocations;

            // create dictionary of policy systems
            PolicySystems = new Dictionary<string, PolicySystem>();
            foreach (var policy in descriptor.Policies)
            {
                PolicySystems.Add(policy.Name, new PolicySystem(policy.Allocation, policy.Screened));
            }

            // create dictionary of placement models
            PlacementModels = new Dictionary<string, IPlacementModel>();
            foreach (var model in descriptor.PlacementModels)
            {
                IPlacementModel placement_model = model.Type switch
                {
                    Model_Type.fixed_offer => new FixedOfferModel(model.Location),
                    Model_Type.offer_acceptance => new OfferAcceptanceModel(model.Location),
                    Model_Type.offer_only => new OfferOnlyModel(model.Location),
                    _ => throw new NotImplementedException(),
                };
                PlacementModels.Add(model.Name, placement_model);
            }

            // create dictionary of preplacement models
            PreplacementModels = new Dictionary<string, IPreplacementModel>();
            foreach (var model in descriptor.PreplacementModels)
            {
                IPreplacementModel preplacement_model = model.Type switch
                {
                    Preplacement_Type.non_utilization => new NonUtilizationModel(model.Location),
                    Preplacement_Type.fixed_result => new FixedResultModel(model.Location),
                    _ => throw new NotImplementedException(),
                };
                PreplacementModels.Add(model.Name, preplacement_model);
            }
            
            // merge the derived and lookup descriptors
            MergeDescriptors(descriptor);
        }

        /// <summary>
        /// Merges the descriptor files together and checks if they have any duplicates
        /// </summary>
        /// <param name="descriptor">The metapolicydescriptor to use</param>
        private void MergeDescriptors(MetapolicyDescriptor descriptor)
        {
            // combine all the derived files
            DerivedFieldDescriptors = new List<IFieldDescriptor>();
            foreach (var derivedfile in descriptor.Configuration.Derived)
            {
                if (!string.IsNullOrWhiteSpace(derivedfile))
                {
                    DerivedFieldDescriptors.AddRange(DeseralizeDerivedInput(derivedfile));
                }
            }
            // check that theyre all unique
            var derived_repeats = DerivedFieldDescriptors.GroupBy(x => x.Name).Where(g => g.Count() > 1);
            if (derived_repeats.Any())
            {
                throw new Exception($"Error: Derived Fields must be unique. The following fields are repeated: " + Environment.NewLine + string.Join(',', derived_repeats.Select(x => x.Key)));
            }

            // combine all the lookup files
            LookUpTableDescriptors = new List<ITableDescriptor>();
            foreach (var lookupfile in descriptor.Configuration.Tables)
            {
                if (!string.IsNullOrWhiteSpace(lookupfile))
                {
                    LookUpTableDescriptors.AddRange(DeseralizeTableInput(lookupfile));
                }
            }
            // check that theyre all unique
            var lookup_repeats = LookUpTableDescriptors.GroupBy(x => x.Name).Where(g => g.Count() > 1);
            if (lookup_repeats.Any())
            {
                throw new Exception($"Error: Lookup Tables must be unique. The following tables are repeated: " + Environment.NewLine + string.Join(',', lookup_repeats.Select(x => x.Key)));
            }
        }

        /// <summary>
        /// Gets all the fields required to run the metapolicy
        /// </summary>
        /// <param name="token">A cancellationtoken to cancel the parsing early</param>
        /// <returns></returns>
        public Dictionary<string, RequiredField> GetRequiredFields(CancellationToken token = default)
        {
            // set required fields for each policy system and placement model
            var RequiredFields = new Dictionary<string, RequiredField>();
            var helper = new RequiredFieldHelper(RequiredFields, token);

            foreach (var system in PolicySystems)
            {
                helper.AddPolicyRequiredFields(system.Value.Policy);
                helper.AddScreenedRequiredFields(system.Value.Screens);
            }
            foreach (var model in PlacementModels.Values)
            {
                model.AddRequiredFields(RequiredFields);
            }
            foreach (var model in PreplacementModels.Values)
            {
                model.AddRequiredFields(RequiredFields);
            }
            // set required fields for metapolicy segments
            foreach (var alloc in OrganAllocations)
            {
                helper.AddExpressionFields(alloc.PolicyFilter);
                helper.AddExpressionFields(alloc.ListingFilter);

                foreach (var segments in alloc.MatchRunSegments)
                {
                    helper.AddExpressionFields(segments.SegmentFilter);

                    helper.AddExpressionFields(segments.OnSuccess.EndMatchRun);
                    foreach (var expression in segments.OnSuccess.Remove)
                    {
                        helper.AddExpressionFields(expression);
                    }

                    helper.AddExpressionFields(segments.OnFailure.EndMatchRun);
                    foreach (var expression in segments.OnFailure.Remove)
                    {
                        helper.AddExpressionFields(expression);
                    }
                }
            }

            // add all derived fields found in the expressions above
            helper.AddDerivedFields(DerivedFieldDescriptors, LookUpTableDescriptors);

            // if candid or donid are required fields, don't check their levels so all ids arent required
            if (RequiredFields.ContainsKey(candid)) RequiredFields[candid].CheckLevels = false;
            if (RequiredFields.ContainsKey(donid)) RequiredFields[donid].CheckLevels = false;

            return RequiredFields;
        }

    }
}
