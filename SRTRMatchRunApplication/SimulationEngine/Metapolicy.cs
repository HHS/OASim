using System;
using System.Collections.Generic;
using System.Text;
using MatchRunEngine;
using System.IO;
using YamlDotNet.Serialization;
using static MatchRunEngine.TableDescriptor;

namespace SimulationEngine
{
    public class PolicyDescriptor
    {
        public string Name { get; set; }
        /// <summary>
        /// The location of the yaml file used to create the Policy for the PolicySystem
        /// </summary>
        public string Allocation { get; set; }
        /// <summary>
        /// The location of the yaml file that defines derived field descriptors
        /// </summary>
        public string Derived { get; set; }
        /// <summary>
        /// The location of the yaml file used to create Screens for the PolicySystem
        /// </summary>
        public string Screened { get; set; }
        /// <summary>
        /// The location of the yaml file that defines table descriptors 
        /// </summary>
        public string Tables { get; set; }
        public PolicyDescriptor() { }
    }

    public class PlacementModelDescriptor
    {
        public string Name { get; set; }
        public string Location { get; set; }
        public Model_Type Type { get; set; }
        public PlacementModelDescriptor() { }
    }

    public class MatchRunSegmentEndpoint
    {
        public List<MRCategoricalExpression> Remove { get; set; }
        public MRBooleanExpression EndMatchRun { get; set; }
        public MatchRunSegmentEndpoint() { }
    }

    public class MatchRunSegment
    {
        public string Name { get; set; }
        public MRBooleanExpression SegmentFilter { get; set; }
        public string PlacementModel { get; set; }
        public MatchRunSegmentEndpoint OnSuccess { get; set; }
        public MatchRunSegmentEndpoint OnFailure { get; set; }
        public MatchRunSegment() { }
        
    }

    public class OrganAllocation
    {
        public string Name { get; set; }
        public MRBooleanExpression PolicyFilter { get; set; }
        public MRBooleanExpression ListingFilter { get; set; }
        public string Policy { get; set; }
        public List<MatchRunSegment> MatchRunSegments { get; set; }
        public OrganAllocation() { }

    }

    public class Metapolicy
    {
        /// <summary>
        /// The name of the metapolicy
        /// </summary>
        public string Name { get; set; }
        public List<PolicyDescriptor> Policies { get; set; }
        public List<PlacementModelDescriptor> PlacementModels { get; set; }
        public List<OrganAllocation> OrganAllocations { get; set; }
        public Metapolicy() { }
        public static Metapolicy DeserializeMetapolicy(string metapolicy_path)
        {
            var input = new StreamReader(metapolicy_path);
            var deserializer = new Deserializer();
            var Metapolicy = deserializer.Deserialize<Metapolicy>(input);
            input.Close();

            // create full paths relative to the metapolicy path
            foreach (var policy in Metapolicy.Policies)
            {
                policy.Allocation = !string.IsNullOrWhiteSpace(policy.Allocation) ? ReturnFullPath(policy.Allocation, metapolicy_path) : null;
                policy.Derived = !string.IsNullOrWhiteSpace(policy.Derived) ? ReturnFullPath(policy.Derived, metapolicy_path) : null;
                policy.Screened = !string.IsNullOrWhiteSpace(policy.Screened) ? ReturnFullPath(policy.Screened, metapolicy_path) : null;
                policy.Tables = !string.IsNullOrWhiteSpace(policy.Tables) ? ReturnFullPath(policy.Tables, metapolicy_path) : null;
            }
            foreach (var model in Metapolicy.PlacementModels)
            {
                model.Location = !string.IsNullOrWhiteSpace(model.Location) ? ReturnFullPath(model.Location, metapolicy_path) : null;
            }

            return Metapolicy;
        }

        public void AddRequiredFields(Dictionary<string, RequiredField> reqfields)
        {
            var helper = new RequiredFieldHelper(reqfields);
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
        }
    }

}
