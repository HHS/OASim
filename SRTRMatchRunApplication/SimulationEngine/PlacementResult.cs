using System.Collections.Generic;

namespace SimulationEngine
{
    /// <summary>
    /// The result returned by the Placement model
    /// </summary>
    public record PlacementResult
    {
        /// <summary>
        /// The name of the model
        /// </summary>
        public string ModelName { get; set; }
        /// <summary>
        /// The outcome of the placement which is true if organ was placed 
        /// </summary>
        public bool Outcome { get; set; }
        /// <summary>
        /// The id of the candidate that was placed
        /// </summary>
        public string PlacedCandId { get; set; }
        /// <summary>
        /// The probability of the placement
        /// </summary>
        public double PlacedProb { get; set; }
        /// <summary>
        /// The list of declined placements
        /// </summary>
        public List<(string id, double probability)> Declines { get; set; }

        /// <summary>
        /// Placement result contructor 
        /// </summary>
        /// <param name="modelname">model</param>
        /// <param name="outcome">outcome</param>
        /// <param name="placedcandid">candidate</param>
        /// <param name="placedprob">probability</param>
        /// <param name="declines">declines</param>
        public PlacementResult(string modelname, bool outcome, string placedcandid, double placedprob, List<(string, double)> declines)
        {
            ModelName = modelname;
            Outcome = outcome;
            PlacedCandId = placedcandid;
            PlacedProb = placedprob;
            Declines = declines;
        }
    }
}