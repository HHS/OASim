using System;

namespace SimulationEngine
{
    public record Placement
    {
        public DateTime date { get; set; }
        public int iteration { get; set; }
        public string don_id { get; set; }
        public string cand_id { get; set; }
        public string rank { get; set; }
        public string organ { get; set; }

        public Placement(DateTime dt, int iter, string don, string cand, string rnk, string org)
        {
            date = dt;
            iteration = iter;
            don_id = don;
            cand_id = cand;
            rank = rnk;
            organ = org;
        }
    }
}
