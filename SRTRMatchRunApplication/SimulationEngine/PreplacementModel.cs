using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;
using MatchRunEngine;
using System;
using Serilog;
using System.Linq;

namespace SimulationEngine
{
    /// <summary>
    /// The type of preplacement models used
    /// </summary>
    public enum Preplacement_Type { fixed_result, non_utilization }

    /// <summary>
    /// interface for all preplacement models
    /// </summary>
    public interface IPreplacementModel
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
        /// <param name="aggr_candidates">list of candidates to use for aggregation</param>
        /// <returns>The ID of the candidate that recieved the organ and the IDs of the candidates that declined it</returns>
        public PreplacementResult PreplaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random, List<Candidate> aggr_candidates);

        /// <summary>
        /// Adds the fields required by this preplacement model to the given collection of required fields.
        /// Implementing classes which don't require any fields can use an empty method.
        /// </summary>
        /// <param name="required_fields">A dictionary of required fields for adding to.</param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields);
    }

    /// <summary>
    /// The Fixed Result preplacement model which gives the offer to a specific index 
    /// </summary>
    public class FixedResultModel : IPreplacementModel
    {
        /// <summary>
        /// The name of the model
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The outcome assigned to this model
        /// </summary>
        public PreplacementOutcome FixedOutcome { get; set; }
        /// <summary>
        /// Index of the candidate in the sorted candidate list who will receive the organ
        /// </summary>
        public int? Index { get; protected set; }

        /// <summary>
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public FixedResultModel() { }

        /// <summary>
        /// deserializes the preplacement model config file and creates a fixed offer model
        /// </summary>
        /// <param name="file_path">The path of the file to deserialize</param>
        public FixedResultModel(string file_path)
        {
            FixedResultModel model = DeserializeFile(file_path);
            Name = model.Name;
            FixedOutcome = model.FixedOutcome;
            Index = model.Index;

        }

        /// <summary>
        /// Function to place the organ by using the Index
        /// </summary>
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <param name="aggr_candidates">list of candidates to use for aggregation</param>
        /// <returns>the preplacement result</returns>
        public PreplacementResult PreplaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random, List<Candidate> aggr_candidates)
        {
            if (FixedOutcome == PreplacementOutcome.assigned)
            {
                if (Index == null || Index >= candidates.Count) return (new PreplacementResult(Name, PreplacementOutcome.non_utilized, null, 0));
                return new PreplacementResult(Name, PreplacementOutcome.assigned, candidates[Index.GetValueOrDefault()].Id, 1);
            }
            else if (FixedOutcome == PreplacementOutcome.delegated)
            {
                return new PreplacementResult(Name, PreplacementOutcome.delegated, null, 1);
            }
            else if (FixedOutcome == PreplacementOutcome.non_utilized)
            {
                return new PreplacementResult(Name, PreplacementOutcome.non_utilized, null, 1);
            }
            else
            {
                throw new Exception($"FixedOutcome {FixedOutcome} is not supported");
            }
        }

        /// <summary>
        /// Adds the fields required by the <c>FixedResultModel</c> to the given set of required fields.
        /// Implemented as an empty method because the fixed-offer model doesn't use any fields.
        /// </summary>
        /// <param name="required_fields"></param>
        public void AddRequiredFields(Dictionary<string, RequiredField> required_fields) { }

        /// <summary>
        /// deserializes yaml config file
        /// </summary>
        /// <param name="file_path"></param>
        /// <returns>The created Fixed Result model</returns>
        protected FixedResultModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            var model = deserializer.Deserialize<FixedResultModel>(input);
            input.Close();

            return model;
        }
    }

    /// <summary>
    /// The Non-Utilization  preplacement model uses a numeric value
    /// </summary>
    public class NonUtilizationModel : IPreplacementModel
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
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public NonUtilizationModel() { }

        /// <summary>
        /// deserializes the preplacement model config file and creates a non-utilization model
        /// </summary>
        /// <param name="file_path">The path of the file to deserialize</param>
        public NonUtilizationModel(string file_path)
        {
            NonUtilizationModel model = DeserializeFile(file_path);
            Name = model.Name;
            Terms = model.Terms;
        }

        /// <summary>
        /// Preplace the given organ using this non-utilization model.
        /// </summary>
        /// <param name="donor">the donor to place</param>
        /// <param name="candidates">the candidates to recieve the organ</param>
        /// <param name="fields">the dictionary of fields</param>
        /// <param name="random">the random number generator</param>
        /// <param name="aggr_candidates">list of candidates to use for aggregation</param>
        /// <returns>the preplacement result</returns>
        public PreplacementResult PreplaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields, Random random, List<Candidate> aggr_candidates)
        {
            // set up candidate to use for aggregation
            Candidate dummy_cand;
            if (aggr_candidates.Any())
            {
                dummy_cand = aggr_candidates.First();
            }
            else
            {
                dummy_cand = new Candidate("_dummy_candidate_", Array.Empty<string>(), new Dictionary<string, object>())
                {
                    MatchRunResult = new PotentialRecipient(0, "", null),
                };
                (dummy_cand.MatchRunResult as PotentialRecipient).Rank = 0;
            }

            var result = Terms.Evaluate(donor, dummy_cand, aggr_candidates, fields, new FieldCache());
            var probability = Math.Exp(result) / (1 + Math.Exp(result));
            var draw = random.NextDouble();
            if (draw <= probability)
            {
                return new PreplacementResult(Name, PreplacementOutcome.delegated, null, probability);
            }
            else
            {
                return new PreplacementResult(Name, PreplacementOutcome.non_utilized, null, probability);
            }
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
        protected NonUtilizationModel DeserializeFile(string file_path)
        {
            var input = new StreamReader(file_path);
            var deserializer = new Deserializer();
            NonUtilizationModel model;
            try
            {
                model = deserializer.Deserialize<NonUtilizationModel>(input);
            }
            catch (Exception e)
            {
                throw new Exception(e + "\n\nError found in non-utilization model file " + file_path);
            }
            input.Close();

            return model;
        }
    }
}
