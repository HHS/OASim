using System.Collections.Generic;
using static MatchRunEngine.DataClasses;
using System.IO;
using YamlDotNet.Serialization;
using MatchRunEngine;
using System.Diagnostics.CodeAnalysis;
using System;

namespace SimulationEngine
{
    /// <summary>
    /// interface for all placement models
    /// </summary>
    public interface IPlacementModel
    {
        public enum model_type { fixed_offer, poisson, logistic_regression }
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
        public string PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields);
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

        public string PlaceOrgan(Donor donor, List<Candidate> candidates, Dictionary<string, IField> fields)
        {
            if (Index == null || Index >= candidates.Count) return null;
            return candidates[Index.GetValueOrDefault()].id;
        }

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
}
