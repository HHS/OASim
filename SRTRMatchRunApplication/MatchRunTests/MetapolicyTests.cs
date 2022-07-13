using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;
using SimulationEngine;
using static SimulationEngine.MetapolicyDescriptor;

namespace MatchRunTests
{
    public class MetapolicyTests
    {
        private readonly ITestOutputHelper output;

        public MetapolicyTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Theory]
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\metapolicy\\metapolicy_kp_2a.yml")]
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\metapolicy\\metapolicy_kp_2b.yml")]
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\metapolicy\\metapolicy_li_only.yml")]
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b.yml")]
        public void MetapolicyDeserializationTest(string FilePath)
        {
            MetapolicyDescriptor DeserializedMetapolicy = DeserializeMetapolicy(FilePath);
        }


    }
}
