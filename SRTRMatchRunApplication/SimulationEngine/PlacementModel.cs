using System.Collections.Generic;
using static MatchRunEngine.DataClasses;
using System.IO;
using YamlDotNet.Serialization;

namespace SimulationEngine
{
    interface IPlacementModel
    {
        string PlaceOrgan(Donor donor, List<Candidate> candidates);
    }

    public class FixedOfferModel : IPlacementModel
    {
        public string Name { get; protected set; }
        public int Index { get; protected set; }

        /// <summary>
        /// parameterless constructor for yaml deserialization
        /// </summary>
        public FixedOfferModel() { }

        public FixedOfferModel(string file_path)
        {
            FixedOfferModel model = DeserializeFile(file_path);
            Name = model.Name;
            Index = model.Index;
        }

        public string PlaceOrgan(Donor donor, List<Candidate> candidates)
        {
            return candidates[Index].id;
        }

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
