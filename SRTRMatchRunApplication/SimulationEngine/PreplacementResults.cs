namespace SimulationEngine
{
    /// <summary>
    /// The types of preplacement outcomes allowed
    /// </summary>
    public enum PreplacementOutcome { assigned, non_utilized, delegated }

    /// <summary>
    /// The result returned by the Preplacement model
    /// </summary>
    public record PreplacementResult
    {
        /// <summary>
        /// The name of the model
        /// </summary>
        public string ModelName { get; set; }
        /// <summary>
        /// The outcome of the preplacement
        /// </summary>
        public PreplacementOutcome Outcome { get; set; }
        /// <summary>
        /// The id of the candidate if it's placed or null
        /// </summary>
        public string? PlacedCandId { get; set; }
        /// <summary>
        /// The probability of the preplacement
        /// </summary>
        public double PreplacedProb { get; set; }

        /// <summary>
        /// Preplacement result constructor 
        /// </summary>
        /// <param name="modelname">model</param>
        /// <param name="outcome">outcome</param>
        /// <param name="placedcandid">candidate</param>
        /// <param name="preplacedprob">probability</param>
        public PreplacementResult(string modelname, PreplacementOutcome outcome, string placedcandid, double preplacedprob)
        {
            ModelName = modelname;
            Outcome = outcome;
            PlacedCandId = placedcandid;
            PreplacedProb = preplacedprob;
        }
    }
}