using System;
using System.Collections.Generic;
using MatchRunEngine;
using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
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
        /// The locations of the yaml files used to create Screens for the PolicySystem
        /// </summary>
        public string[] Screened { get; set; }
        public PolicyDescriptor() { }
    }

    public class ConfigurationDescriptor
    {
        /// <summary>
        /// The locations of the yaml files that define derived field descriptors
        /// </summary>
        public string[] Derived { get; set; }
        /// <summary>
        /// The locations of the yaml files that define table descriptors 
        /// </summary>
        public string[] Tables { get; set; }
        public ConfigurationDescriptor() { }
    }

    public class PlacementModelDescriptor
    {
        public string Name { get; set; }
        public string Location { get; set; }
        public Model_Type Type { get; set; }
        public PlacementModelDescriptor() { }
    }

    public class PreplacementModelDescriptor
    {
        public string Name { get; set; }
        public string Location { get; set; }
        public Preplacement_Type Type { get; set; }
        public PreplacementModelDescriptor() { }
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
        public string PreplacementModel { get; set; }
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

    public class MetapolicyDescriptor
    {
        /// <summary>
        /// The name of the metapolicy
        /// </summary>
        public string Name { get; set; }
        public List<PolicyDescriptor> Policies { get; set; }
        public ConfigurationDescriptor Configuration { get; set; }
        public List<PlacementModelDescriptor> PlacementModels { get; set; }
        public List<PreplacementModelDescriptor> PreplacementModels { get; set; }
        public List<OrganAllocation> OrganAllocations { get; set; }
        public MetapolicyDescriptor() { }
        public static MetapolicyDescriptor DeserializeMetapolicy(string metapolicy_path)
        {
            var input = new StreamReader(metapolicy_path);
            var deserializer = new DeserializerBuilder()
            .WithTypeConverter(new IncludeQuotes())
            .Build();
            MetapolicyDescriptor Metapolicy;
            try
            {
                Metapolicy = deserializer.Deserialize<MetapolicyDescriptor>(input);
            }
            catch (Exception e)
            {
                throw new Exception(e + "\n\nError found in metapolicy file " + metapolicy_path);
            }
            input.Close();

            // create full paths relative to the metapolicy path
            foreach (var policy in Metapolicy.Policies)
            {
                policy.Allocation = !string.IsNullOrWhiteSpace(policy.Allocation) ? ReturnFullPath(policy.Allocation, metapolicy_path) : null;

                policy.Screened ??= Array.Empty<string>();
                for (int i = 0; i < policy.Screened.Length; i++)
                    policy.Screened[i] = !string.IsNullOrWhiteSpace(policy.Screened[i]) ? ReturnFullPath(policy.Screened[i], metapolicy_path) : null;
            }

            Metapolicy.Configuration.Derived ??= Array.Empty<string>();
            for (int i = 0; i < Metapolicy.Configuration.Derived.Length; i++)
                Metapolicy.Configuration.Derived[i] = !string.IsNullOrWhiteSpace(Metapolicy.Configuration.Derived[i]) ? ReturnFullPath(Metapolicy.Configuration.Derived[i], metapolicy_path) : null;

            Metapolicy.Configuration.Tables ??= Array.Empty<string>();
            for (int i = 0; i < Metapolicy.Configuration.Tables.Length; i++)
                Metapolicy.Configuration.Tables[i] = !string.IsNullOrWhiteSpace(Metapolicy.Configuration.Tables[i]) ? ReturnFullPath(Metapolicy.Configuration.Tables[i], metapolicy_path) : null;
            
            foreach (var model in Metapolicy.PlacementModels)
            {
                model.Location = !string.IsNullOrWhiteSpace(model.Location) ? ReturnFullPath(model.Location, metapolicy_path) : null;
            }

            Metapolicy.PreplacementModels ??= new List<PreplacementModelDescriptor>();
            foreach (var model in Metapolicy.PreplacementModels)
            {
                model.Location = !string.IsNullOrWhiteSpace(model.Location) ? ReturnFullPath(model.Location, metapolicy_path) : null;
            }

            // create empty lists if Remove blocks are empty
            foreach (var alloc in Metapolicy.OrganAllocations)
            {
                foreach (var segments in alloc.MatchRunSegments)
                {
                    if (segments.OnSuccess.Remove == null) segments.OnSuccess.Remove = new List<MRCategoricalExpression>();
                    if (segments.OnFailure.Remove == null) segments.OnFailure.Remove = new List<MRCategoricalExpression>();
                }
            }

            return Metapolicy;
        }

        // alter the deserializer to read in quotation marks for MRCategoricalExpressions
        // (this works because the only MRCategoricalExpressions in the metapolicy are the 
        // Remove expressions and because those expressions are scalars and do not have identifiers)
        public class IncludeQuotes : IYamlTypeConverter
        {
            public bool Accepts(Type type)
            {
                return type == typeof(MRCategoricalExpression);
            }

            public object ReadYaml(IParser parser, Type type, ObjectDeserializer objectDeserializer)
            {
                object value;
                Scalar scalar = (Scalar)parser.Current;

                if (scalar.Style == ScalarStyle.DoubleQuoted)
                {
                    value = "\"" + scalar.Value + "\"";
                }
                else if (scalar.Style == ScalarStyle.SingleQuoted)
                {
                    value = "'" + scalar.Value + "'";
                }
                else
                {
                    value = scalar.Value;
                }

                parser.MoveNext();
                return value;
            }

            public void WriteYaml(IEmitter emitter, object value, Type type, ObjectSerializer objectSerializer)
            {
            }
        }
    }

}
