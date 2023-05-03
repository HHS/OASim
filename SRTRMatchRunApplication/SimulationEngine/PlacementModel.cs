using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;
using MatchRunEngine;
using System;
using Serilog;

namespace SimulationEngine
{
    /// <summary>
    /// The types of placement models allowed
    /// </summary>
    public enum Model_Type { fixed_offer, offer_only, offer_acceptance }

    /// <summary>
    /// interface for all placement models
    /// </summary>
    public interface IPlacementModel
    {
        /// <summary>
        /// Name of the model, found in the yaml config file
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Returns the id of the candidate who received the organ and returns null if the organ was discarded
        /// </summary>
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <returns>The ID of the candidate that recieved the organ and the IDs of the candidates that declined it</returns>
        public (string accepted, List<string> declined) PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random);

        /// <summary>
        /// Adds the fields required by this placement model to the given collection of required fields.
        /// Implementing classes which don't require any fields can use an empty method.
        /// </summary>
        /// <param name="required_fields">A dictionary of required fields for adding to.</param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields);
    }

    /// <summary>
    /// The Fixed Offer placement model which gives the offer to a specific index 
    /// </summary>
    public class FixedOfferModel : IPlacementModel
    {
        /// <summary>
        /// The name of the model
        /// </summary>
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
        /// <param name="file_path">The path of the file to deserialize</param>
        public FixedOfferModel(string file_path)
        {
            FixedOfferModel model = DeserializeFile(file_path);
            Name = model.Name;
            Index = model.Index;
        }

        /// <summary>
        /// Function to place the organ by using the Index
        /// </summary>
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <returns>The ID of the candidate that recieved the organ and the IDs of the candidates that declined it</returns>
        public (string accepted, List<string> declined) PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random)
        {
            var declined = new List<string>();
            if (Index == null || Index >= candidates.Count) return (null, declined);
            (candidates[Index.GetValueOrDefault()].MatchRunResult as PotentialRecipient).Offered = true;
            return (candidates[Index.GetValueOrDefault()].Id, declined);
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
        /// <returns>The created Fixed Offer model</returns>
        protected FixedOfferModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            var model = deserializer.Deserialize<FixedOfferModel>(input);
            input.Close();

            return model;
        }
    }

    /// <summary>
    /// The Offer Acceptance placement model uses a cutoff and acceptance probabilty
    /// </summary>
    public class OfferAcceptanceModel : IPlacementModel
    {
        /// <summary>
        /// The name of the model
        /// </summary>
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
        /// <param name="file_path">The path of the file to deserialize</param>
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
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <returns>The ID of the candidate that recieved the organ and the IDs of the candidates that declined it</returns>
        public (string accepted, List<string> declined) PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random)
        {
            Log.Information("Placing donor {@donor} using model {@Name}",donor.Id,Name);
            string selected_id = null;
            var declined = new List<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (i > Cutoff)
                {
                    Log.Information("Reached offer cutoff of {@Cutoff}",Cutoff);
                    break;
                }
                (candidates[i].MatchRunResult as PotentialRecipient).Offered = true;
                var result = Terms.Evaluate(donor, candidates[i], candidates, fields);
                var acceptance_probability = Math.Exp(result) / (1 + Math.Exp(result));
                var draw = random.NextDouble();
                if (draw <= acceptance_probability)
                {
                    Log.Information("Offer {@i} accepted by {@candidate}: probability {@acceptance_probability}, draw {@draw}",i,candidates[i].Id,acceptance_probability,draw);
                    selected_id = candidates[i].Id;
                    break;
                }
                else
                {
                    Log.Debug("Offer {@i} rejected by {@candidate}: probability {@acceptance_probability}, draw {@draw}",i,candidates[i].Id,acceptance_probability,draw);
                    declined.Add(candidates[i].Id);
                }
            }
            if (selected_id is null) Log.Debug("Discarding organ from {@donor}",donor.Id);
            return (selected_id, declined);
        }

        /// <summary>
        /// Adds the fields required by the <c>Terms</c> expression to the given set.
        /// </summary>
        /// <param name="required_fields">The dictionary of required fields to add to</param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields)
        {
            var helper = new RequiredFieldHelper(required_fields);
            helper.AddExpressionFields(Terms);
        }

        /// <summary>
        /// deserializes yaml config file
        /// </summary>
        /// <param name="file_path"></param>
        /// <returns>The created Offer Acceptance model</returns>
        protected OfferAcceptanceModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            OfferAcceptanceModel model;
            try
            {
                model = deserializer.Deserialize<OfferAcceptanceModel>(input);
            }
            catch (Exception e)
            {
                throw new Exception(e + "\n\nError found in acceptance model file " + file_path);
            }
            input.Close();

            return model;
        }
    }
    
    /// <summary>
    /// Uses a Poisson distribution to select recipient based on historical offer number at acceptance
    /// </summary>
    public class OfferOnlyModel : IPlacementModel
    {
        /// <summary>
        /// The name of the model
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The field used for the offer
        /// </summary>
        public string OfferField { get; set; }

        /// <summary>
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public OfferOnlyModel() { }

        /// <summary>
        /// deserializes the placement model config file and creates an offer acceptance model
        /// </summary>
        /// <param name="file_path">The path of the file to deserialize</param>
        public OfferOnlyModel(string file_path)
        {
            OfferOnlyModel model = DeserializeFile(file_path);
            Name = model.Name;
            OfferField = model.OfferField;
        }

        /// <summary>
        /// Place the organ using this acceptance model
        /// </summary>
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <returns>The ID of the candidate that recieved the organ and the IDs of the candidates that declined it</returns>
        public (string accepted, List<string> declined) PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random)
        {
            Log.Information("Placing donor {@donor} using model {@Name}",donor.Id,Name);
            int historical_offer_number = (int)donor.Values[OfferField];
            // rpois(1,X-1) + 1 (where X is the historical offer number at acceptance)
            // the Math.Net Poisson implementation requires lambda > 0
            int new_offer_number = 
                (historical_offer_number == 1) ?
                1 :
                MathNet.Numerics.Distributions.Poisson.Sample(random, historical_offer_number - 1) + 1;
            Log.Debug("Selected offer number {@offer_number}", new_offer_number);
            // if selected offer number is past the end of the current match run, discard the organ; otherwise, place it
            string selected_id = (new_offer_number <= candidates.Count) ? candidates[new_offer_number-1].Id : null;
            if (selected_id is null)
                Log.Debug("Discarding organ from {@donor}", donor.Id);
            else
            {
                Log.Debug("Allocating to candidate {@cand_id}", selected_id);
                (candidates[new_offer_number - 1].MatchRunResult as PotentialRecipient).Offered = true;
            }
            return (selected_id, new List<string>());
        }

        /// <summary>
        /// Adds the historical offer number field to the given set.
        /// </summary>
        /// <param name="required_fields">The dictionary of required fields to add to</param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields)
        {
            var helper = new RequiredFieldHelper(required_fields);
            helper.AddRequiredFields(OfferField, DataType.numeric, (false,null));
        }

        /// <summary>
        /// deserializes yaml config file
        /// </summary>
        /// <param name="file_path">The path of the file to deserialize</param>
        /// <returns>The created Offer Only model</returns>
        protected OfferOnlyModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            var model = deserializer.Deserialize<OfferOnlyModel>(input);
            input.Close();

            return model;
        }
    }
}
