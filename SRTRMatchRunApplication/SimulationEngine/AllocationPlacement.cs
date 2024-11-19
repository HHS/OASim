using System;

namespace SimulationEngine
{
    /// <summary>
    /// The placement saved by the iteration
    /// </summary>
    public record Placement
    {
        /// <summary>
        /// The date of the placement event
        /// </summary>
        public DateTime date { get; set; }
        /// <summary>
        /// The iteration the placement happened in
        /// </summary>
        public int iteration { get; set; }
        /// <summary>
        /// The id of the placed donor
        /// </summary>
        public string don_id { get; set; }
        /// <summary>
        /// The id of the placed candidate
        /// </summary>
        public string cand_id { get; set; }
        /// <summary>
        /// The candidate's rank on the waitlist
        /// </summary>
        public string rank { get; set; }
        /// <summary>
        /// The organ that was placed
        /// </summary>
        public string organ { get; set; }
        /// <summary>
        /// The name of the model used to place the organ 
        /// </summary>
        public string model_name { get; set; }

        /// <summary>
        /// Placement record constructor
        /// </summary>
        /// <param name="dt">date</param>
        /// <param name="iter">iteration</param>
        /// <param name="don">donor</param>
        /// <param name="cand">candidate</param>
        /// <param name="rnk">rank</param>
        /// <param name="org">organ</param>
        /// <param name="model">model</param>
        public Placement(DateTime dt, int iter, string don, string cand, string rnk, string org, string model)
        {
            date = dt;
            iteration = iter;
            don_id = don;
            cand_id = cand;
            rank = rnk;
            organ = org;
            model_name = model;
        }
    }
}
