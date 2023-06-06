using System;

namespace SimulationEngine
{
    public record Offer
    {
        public DateTime date { get; set; }
        public int iteration { get; set; }
        public string don_id { get; set; }
        public string cand_id { get; set; }
        public string rank { get; set; }
        public bool accepted { get; set; }
        public string segment { get; set; }

        public double probability { get; set; }

        public Offer(DateTime dt, int iter, string don, string cand, string rnk, bool accpt, string sgmnt, double prob)
        {
            date = dt;
            iteration = iter;
            don_id = don;
            cand_id = cand;
            rank = rnk;
            accepted = accpt;
            segment = sgmnt;
            probability = prob;
        }
    }
}
