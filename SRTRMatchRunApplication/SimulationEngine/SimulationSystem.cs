using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace SimulationEngine
{
    public class SimulationSystem
    {
        public SimulationInputs Inputs { get; set; }

        public OutputType OutputType { get; set; }

        private readonly CancellationToken _cancellationToken;

        public int RandomSeed { get; set; }

        public DateTime? CutoffDateTime { get; set; }

        public List<IFieldDescriptor> FieldDescriptors { get; set; }
        public List<ITableDescriptor> TableDescriptors { get; set; }
        public Dictionary<string, RequiredField> RequiredFields { get; set; }
        public Dictionary<string, IField> Fields { get; set; }

        public PolicySystem PolicySystem { get; set; }
        public IPlacementModel PlacementModel { get; set; }

        // add set of Iteration systems (AllocationSystem?) here

        public SimulationSystem()
        {

        }

        public SimulationSystem(SimulationInputs inputs, OutputType outputType, int? randomSeed, CancellationToken token = default)
        {
            Inputs = inputs;
            OutputType = outputType;
            RandomSeed = randomSeed is null ? Environment.TickCount : (int)randomSeed;
            _cancellationToken = token;

            PolicySystem = new PolicySystem(Inputs.Policy_File, Inputs.Screened_File);

            IPlacementModel placement_model = Inputs.Model_Type switch
            {
                Model_Type.fixed_offer => new FixedOfferModel(Inputs.Model_File),
                Model_Type.offer_acceptance => new OfferAcceptanceModel(Inputs.Model_File),
                Model_Type.offer_only => new OfferOnlyModel(Inputs.Model_File),
                _ => throw new NotImplementedException(),
            };
            PlacementModel = placement_model;

        }

    }
}
