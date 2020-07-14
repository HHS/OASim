using MatchRunEngine;
using System;

namespace SimulationEngine
{
    public class AllocationSystem
    {
        public PolicySystem policySystem { get; set; }

        public AllocationSystem(PolicySystem policysystem)
        {
            policySystem = policysystem;
        }
    }
}
