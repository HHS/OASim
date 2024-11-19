using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;
using SimulationEngine;
using static SimulationEngine.MetapolicyDescriptor;
using static System.Net.Mime.MediaTypeNames;
using MatchRunEngine;

namespace MatchRunTests
{
    public class PreplacementTests
    {
        private readonly ITestOutputHelper output;

        public PreplacementTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void NonUtilizationModelTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\NonUtilizationPreplacement.yml";
            var model = new NonUtilizationModel(file);
            model.Name.Should().Be("Non-Utilization test");
        }

        [Fact]
        public void FixedPreplacementAssignedTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\FixedPreplacementAssigned.yml";
            var model = new FixedResultModel(file);
            model.Name.Should().Be("Fixed Preplacement Assignment Test");
            model.FixedOutcome.Should().Be(PreplacementOutcome.assigned);
            model.Index.Should().Be(3);
        }

        [Fact]
        public void FixedPreplacementNonUtilizedTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\FixedPreplacementNonUtilized.yml";
            var model = new FixedResultModel(file);
            model.Name.Should().Be("Fixed Preplacement Non-Utilized Test");
            model.FixedOutcome.Should().Be(PreplacementOutcome.non_utilized);
            model.Index.Should().Be(null);
        }

        readonly Donor testdonor = new Donor("1", new List<string>(), new Dictionary<string, object>());
        readonly Dictionary<string, IField> fields = new();
        readonly List<Candidate> candidates = new();

        [Fact]
        public void NonUtilizationModelPreplaceTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\NonUtilizationPreplacement.yml";
            var model = new NonUtilizationModel(file);
            var result = model.PreplaceOrgan(testdonor, candidates, fields, new Random(), candidates);
            result.ModelName.Should().Be("Non-Utilization test");
            result.PlacedCandId.Should().Be(null);
            result.PreplacedProb.Should().Be(1);
            result.Outcome.Should().Be(PreplacementOutcome.delegated);
        }

        [Fact]
        public void FixedPreplacementAssignedPreplaceTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\FixedPreplacementAssigned.yml";
            var model = new FixedResultModel(file);

            candidates.Add(new Candidate("a", new string[0], new Dictionary<string, object>()));
            candidates.Add(new Candidate("b", new string[0], new Dictionary<string, object>()));
            candidates.Add(new Candidate("c", new string[0], new Dictionary<string, object>()));
            candidates.Add(new Candidate("d", new string[0], new Dictionary<string, object>()));

            var result = model.PreplaceOrgan(testdonor, candidates, fields, new Random(), candidates);
            result.ModelName.Should().Be("Fixed Preplacement Assignment Test");
            result.PlacedCandId.Should().Be("d");
            result.PreplacedProb.Should().Be(1);
            result.Outcome.Should().Be(PreplacementOutcome.assigned);
        }

        [Fact]
        public void FixedPreplacementNonUtilizedPreplaceTest()
        {
            var file = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\FixedPreplacementNonUtilized.yml";
            var model = new FixedResultModel(file);
            var result = model.PreplaceOrgan(testdonor, candidates, fields, new Random(), candidates);
            result.ModelName.Should().Be("Fixed Preplacement Non-Utilized Test");
            result.PlacedCandId.Should().Be(null);
            result.PreplacedProb.Should().Be(1);
            result.Outcome.Should().Be(PreplacementOutcome.non_utilized);
        }
    }
}
