using System.Collections.Generic;
using static MatchRunEngine.DataClasses;
using System.IO;
using YamlDotNet.Serialization;
using MatchRunEngine;
using System.Diagnostics.CodeAnalysis;
using System;
using Serilog;

namespace SimulationEngine
{
    /// <summary>
    /// interface for all placement models
    /// </summary>
    public interface IPlacementModel
    {
        public enum model_type { fixed_offer, poisson, offer_acceptance }
        /// <summary>
        /// Name of the model, found in the yaml config file
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// returns the id of the candidate who received the organ
        /// and returns null if the organ was discarded
        /// </summary>
        /// <param name="donor"></param>
        /// <param name="candidates"></param>
        /// <returns></returns>
        public string PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random);

        /// <summary>
        /// Adds the fields required by this placement model to the given collection of required fields.
        /// Implementing classes which don't require any fields can use an empty method.
        /// </summary>
        /// <param name="required_fields">A dictionary of required fields for adding to.</param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields);
    }

    public class FixedOfferModel : IPlacementModel
    {
        public string Name { get; set; }
        /// <summary>
        /// Index of the candidate in the sorted candidate list who will receive the organ
        /// </summary>
        public int? Index { get; protected set; }

        /// <summary>
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public FixedOfferModel() { }

        /// <summary>
        /// deserializes the placement model config file and creates a fixed offer model
        /// </summary>
        /// <param name="file_path"></param>
        public FixedOfferModel(string file_path)
        {
            FixedOfferModel model = DeserializeFile(file_path);
            Name = model.Name;
            Index = model.Index;
        }

        public string PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random)
        {
            if (Index == null || Index >= candidates.Count) return null;
            return candidates[Index.GetValueOrDefault()].id;
        }

        /// <summary>
        /// Adds the fields required by the <c>FixedOfferModel</c> to the given set of required fields.
        /// Implemented as an empty method because the fixed-offer model doesn't use any fields.
        /// </summary>
        /// <param name="required_fields"></param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields) { }

        /// <summary>
        /// deserializes yaml config file
        /// </summary>
        /// <param name="file_path"></param>
        /// <returns></returns>
        protected FixedOfferModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            var model = deserializer.Deserialize<FixedOfferModel>(input);
            input.Close();

            return model;
        }
    }
    public class OfferAcceptanceModel : IPlacementModel
    {
        public string Name { get; set; }

        /// <summary>
        /// Linear combination of model terms
        /// </summary>
        public MRNumericExpression Terms { get; protected set; }

        /// <summary>
        /// Number of offers to make before cutting off the offer process and discarding the organ
        /// </summary>
        public int Cutoff { get; protected set; }

        /// <summary>
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public OfferAcceptanceModel() { }

        /// <summary>
        /// deserializes the placement model config file and creates an offer acceptance model
        /// </summary>
        /// <param name="file_path"></param>
        public OfferAcceptanceModel(string file_path)
        {
            OfferAcceptanceModel model = DeserializeFile(file_path);
            Name = model.Name;
            Terms = model.Terms;
            Cutoff = model.Cutoff;
        }

        /// <summary>
        /// Place the given organ using this offer acceptance model.
        /// </summary>
        /// <param name="donor"></param>
        /// <param name="candidates"></param>
        /// <param name="fields"></param>
        /// <returns></returns>
        public string PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random)
        {
            Log.Information("Placing donor {@donor} using model {@Name}",donor.id,Name);
            string selected_id = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (i > Cutoff)
                {
                    Log.Information("Reached offer cutoff of {@Cutoff}",Cutoff);
                    break;
                }
                HashSet<string> CandsWithNulls = new HashSet<string>();
                var result = Terms.Evaluate(donor, candidates[i], fields, null, ref CandsWithNulls);
                var acceptance_probability = Math.Exp(result) / (1 + Math.Exp(result));
                var draw = random.NextDouble();
                if (draw <= acceptance_probability)
                {
                    Log.Information("Offer {@i} accepted by {@candidate}: probability {@acceptance_probability}, draw {@draw}",i,candidates[i].id,acceptance_probability,draw);
                    selected_id = candidates[i].id;
                    break;
                }
                else
                {
                    Log.Debug("Offer {@i} rejected by {@candidate}: probability {@acceptance_probability}, draw {@draw}",i,candidates[i].id,acceptance_probability,draw);
                }
            }
            if (selected_id is null) Log.Debug("Discarding organ from {@donor}",donor.id);
            return selected_id;
        }

        /// <summary>
        /// Adds the fields required by the <c>Terms</c> expression to the given set.
        /// </summary>
        /// <param name="required_fields"></param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields)
        {
            RequiredField.AddExpressionFields(Terms,required_fields);
        }

        /// <summary>
        /// deserializes yaml config file
        /// </summary>
        /// <param name="file_path"></param>
        /// <returns></returns>
        protected  OfferAcceptanceModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            var model = deserializer.Deserialize<OfferAcceptanceModel>(input);
            input.Close();

            return model;
        }
    }
}
