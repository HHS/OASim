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
        public async void MetapolicyResultsTest()
        {
            var real_results = new List<Placement>
            {
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_19718", "1", "LK"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "KI_don_1", "KI_ID_27423", "2","RK"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "PK_ID_1638", "5", "PA"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_997", "2", "LK"),
                new Placement(DateTime.Parse("1/2/2022 12:00:00 AM"), 1, "PK_don_1", "KI_ID_5381", "4", "RK"),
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
        public async void MetapolicyCorrectFieldType()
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
