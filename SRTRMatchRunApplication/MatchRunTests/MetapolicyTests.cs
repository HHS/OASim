using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;
using SimulationEngine;
using static SimulationEngine.Metapolicy;

namespace MatchRunTests
{
    public class MetapolicyTests
    {
        private readonly ITestOutputHelper output;

        public MetapolicyTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void MetapolicyDeserializationTest()
        {
            string FilePath = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\metapolicy\\metapolicy_kp_2a.yml";
            Metapolicy DeserializedMetapolicy = DeserializeMetapolicy(FilePath);
        }


    }
}
