using System;

namespace SimulationEngine
{
    /// <summary>
    /// The preplacement saved by the iteration
    /// </summary>
    public record Preplacement
    {
        /// <summary>
        /// The date of the preplacement event
        /// </summary>
        public DateTime date { get; set; }
        /// <summary>
        /// The iteration the preplacement happened in
        /// </summary>
        public int iteration { get; set; }
        /// <summary>
        /// The id of the placed donor if it's placed or null
        /// </summary>
        public string don_id { get; set; }
        /// <summary>
        /// The id of the placed candidate if it's placed or null
        /// </summary>
        public string cand_id { get; set; }
        /// <summary>
        /// The name of the preplacement model
        /// </summary>
        public string model_name { get; set; }
        /// <summary>
        /// The outcome of the preplacement
        /// </summary>
        public string outcome { get; set; }
        /// <summary>
        /// The probability of the preplacement
        /// </summary>
        public double probability { get; set; }

        /// <summary>
        /// Preplacement record constructor
        /// </summary>
        /// <param name="dt">date</param>
        /// <param name="iter">iteration</param>
        /// <param name="don">donor</param>
        /// <param name="cand">candidate</param>
        /// <param name="modelname">model</param>
        /// <param name="res">outcome</param>
        /// <param name="prob">probability</param>
        public Preplacement(DateTime dt, int iter, string don, string cand, string modelname, string res, double prob)
        {
            date = dt;
            iteration = iter;
            don_id = don;
            cand_id = cand;
            model_name = modelname;
            outcome = res;
            probability = prob;
        }
    }
}