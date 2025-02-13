using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;
using SimulationEngine;
using static SimulationEngine.MetapolicyDescriptor;
using System.Threading.Tasks;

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
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\multiple_input_files\\metapolicy_kp_2b_scenario_1.yml")]
        [InlineData( "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\multiple_input_files\\metapolicy_kp_2b_scenario_2.yml")]
        public void MetapolicyDeserializationTest(string FilePath)
        {
            MetapolicyDescriptor DeserializedMetapolicy = DeserializeMetapolicy(FilePath);
        }

        [Fact]
        public void MetapolicyDuplicateScreenTest()
        {
            var duplicate_screen_metapolicy = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_duplicate_screen.yml";

            var ex = Assert.Throws<Exception>(() => new Metapolicy(duplicate_screen_metapolicy));
            Assert.Contains("Error: Screened Fields must be unique. The following fields are repeated: " + Environment.NewLine + "abo_incompat,high_kpdi_young_cand,cand_inactive", ex.Message);
        }

        [Fact]
        public void MetapolicyDuplicateTablesTest()
        {
            var duplicate_table_metapolicy = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_duplicate_table.yml";

            var ex = Assert.Throws<Exception>(() => new Metapolicy(duplicate_table_metapolicy));
            Assert.Contains("Error: Lookup Tables must be unique. The following tables are repeated: " + Environment.NewLine + "match_equiv_tbl_pk,cand_hla_tbl_pk,don_hla_tbl_pk", ex.Message);
        }

        [Fact]
        public void MetapolicyDuplicateDerivedFieldsTest()
        {
            var duplicate_fields_metapolicy = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_duplicate_derived.yml";

            var ex = Assert.Throws<Exception>(() => new Metapolicy(duplicate_fields_metapolicy));
            Assert.Contains("Error: Derived Fields must be unique. The following fields are repeated: " + Environment.NewLine + "abo_compat,one_or_both_kidneys", ex.Message);
        }

        [Fact]
        public void MetapolicyPreplacementDeserializeTest()
        {
            var preplacement_metapolicy = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\preplacement\\metapolicy_preplacement.yml";
            var new_metapolicy_file = DeserializeMetapolicy(preplacement_metapolicy);

            new_metapolicy_file.PreplacementModels.Count.Should().Be(2);

            new_metapolicy_file.PreplacementModels[0].Name.Should().Be("FixedPreplacement");
            new_metapolicy_file.PreplacementModels[0].Type.Should().Be(Preplacement_Type.fixed_result);

            new_metapolicy_file.PreplacementModels[1].Name.Should().Be("NonUtilPreplacement");
            new_metapolicy_file.PreplacementModels[1].Type.Should().Be(Preplacement_Type.non_utilization);

        }

        [Fact]
        public void MetapolicyPreplacementTest()
        {
            var preplacement_metapolicy = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_preplacement.yml";
            var new_metapolicy = new Metapolicy(preplacement_metapolicy);
            new_metapolicy.PreplacementModels.Count.Should().Be(3);
            new_metapolicy.OrganAllocations[0].MatchRunSegments[0].PreplacementModel.Should().Be("FixedPreplacementAssigned");
            new_metapolicy.OrganAllocations[1].MatchRunSegments[1].PreplacementModel.Should().Be("NonUtilizationPreplacement");
            new_metapolicy.OrganAllocations[2].MatchRunSegments[0].PreplacementModel.Should().Be(null);
        }

        [Fact]
        public async Task MetapolicyResultsTest()
        {
            var real_results = new List<Placement>
            {
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_19718", "1", "LK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_27423", "2","RK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "PK_ID_1638", "5", "PA", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_997", "2", "LK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_5381", "4", "RK", "Example offer-acceptance model"),
            };

            var inputs = new SimulationInputs
            {
                Iterations = new List<IterationInputs>
                {
                    new IterationInputs()
                    {
                        Candidate_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\cand",
                        Donor_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\don"
                    }
                },
                Metapolicy_File = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b.yml",
                Random_Seed = 12345
            };
            var system = new SimulationSystem(inputs);
            system.SetRequiredFields();
            system.SetUpSystem();
            system.Iterations[0].CreateData(system.RequiredFields, null);

            await system.Iterations[0].RunSimulationAsync("", false, null);

            system.Iterations[0].Placements.Should().BeEquivalentTo(real_results);
        }

        [Fact]
        public async Task MetapolicyPreplacementResultsTest()
        {
            var real_results = new List<Placement>
            {
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_19718", "1", "LK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_16228", "5","RK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "", "", "PA", "Fixed Preplacement Non-Utilized Test"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_19434", "1", "LK", "Example offer-acceptance model"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_997", "2", "RK", "Example offer-acceptance model"),
            };

            var inputs = new SimulationInputs
            {
                Iterations = new List<IterationInputs>
                {
                    new IterationInputs()
                    {
                        Candidate_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\cand",
                        Donor_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\don"
                    }
                },
                Metapolicy_File = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_preplacement.yml",
                Random_Seed = 12345
            };
            var system = new SimulationSystem(inputs);
            system.SetRequiredFields();
            system.SetUpSystem();
            system.Iterations[0].CreateData(system.RequiredFields, null);

            await system.Iterations[0].RunSimulationAsync("", false, null);

            system.Iterations[0].Placements.Should().BeEquivalentTo(real_results);
        }

        [Fact]
        public async Task MetapolicyCorrectFieldType()
        {
            var inputs = new SimulationInputs
            {
                Iterations = new List<IterationInputs>
                {
                    new IterationInputs()
                    {
                        Candidate_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\cand_center_rank",
                        Donor_Folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\data_multi\\don"
                    }
                },
                Metapolicy_File = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\multiorgan\\metapolicy_kp_2b_center_rank.yml",
                Random_Seed = 12345
            };
            var system = new SimulationSystem(inputs);
            system.SetRequiredFields();
            system.SetUpSystem();
            system.Iterations[0].CreateData(system.RequiredFields, null);

            await system.Iterations[0].RunSimulationAsync("", false, null);

            system.RequiredFields["cand_center"].Type.Should().Be(MatchRunEngine.DataType.categorical);
        }
    }
}
