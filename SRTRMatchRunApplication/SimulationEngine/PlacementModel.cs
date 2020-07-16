using System;
using System.Collections.Generic;
using System.Text;
using static MatchRunEngine.DataClasses;

namespace SimulationEngine
{
    public abstract class PlacementModel
    {
        protected string place_organ(List<Candidate> candidates, int index)
        {
            return candidates[index].id;
        }
    }

    public class FirstOfferModel : PlacementModel
    {
        public FirstOfferModel(string file_path)
        {
            // Once config file design is decided upon, this will take in the file path 
            // and create the model based on the info in the file
            // FirstOfferModel may also be switched to a more generic ExpressionModel
        }

        public string PlaceOrgan(Donor donor, List<Candidate> candidates)
        {
            return place_organ(candidates, 0);
        }
    }
}
