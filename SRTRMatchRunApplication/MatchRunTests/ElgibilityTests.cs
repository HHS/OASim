using FluentAssertions;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.Candidate;

namespace MatchRunTests
{
    public class EligiblityTests
    {
        private readonly ITestOutputHelper output;

        public EligiblityTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        readonly string cand_folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\eligilbitytests";
        readonly Dictionary<string, RequiredField> requiredfields = new Dictionary<string, RequiredField>
            {
                { "cand_id", new RequiredField("cand_id", DataType.categorical,
                    new HashSet<string>{"1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16","17","18","19","20" }) },
                { "Age_At_Listing", new RequiredField("Age_At_Listing", DataType.numeric, null) },
                { "candidate_height", new RequiredField("candidate_height", DataType.numeric, null) },
                { "Disease_Classification", new RequiredField("Disease_Classification", DataType.categorical,
                    new HashSet<string>{"Status 1", "Status 2", "Status 3" }) },
                { "Waiting_Time", new RequiredField("Waiting_Time", DataType.numeric, null) },
                { "cand_event_datetime", new RequiredField("cand_event_datetime", DataType.datetime, null) }
            };

        [Fact]
        public void EligiblityTest()
        {
            var cand_tables = DataFile.BuildDataFilesFromDirectory(cand_folder);
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, requiredfields);

            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-29"));
            candinfo["5"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-31"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2020-01-02"));
        }

        [Fact]
        public void StaticEligibiltyTest()
        {
            var cand_tables = DataFile.BuildDataFilesFromDirectory(cand_folder);
            var don_event_only = new Queue<IEvent>();
            don_event_only.Enqueue(new Don_Event("1", DateTime.Parse("2019-07-07"), new List<string>(), new Dictionary<string, object>()));
            var candinfo = CreateCandidatesForSimulation(cand_tables, don_event_only, requiredfields);

            /*
            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
            candinfo["5"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
            */
            candinfo["1"].Eligibility_date.Should().Be(null);
            candinfo["5"].Eligibility_date.Should().Be(null);
            candinfo["14"].Eligibility_date.Should().Be(null);
        }

        [Fact]
        public void TimeVaryingEligibiltyTest()
        {
            var cand_tables = DataFile.BuildDataFilesFromDirectory(cand_folder);
            cand_tables = cand_tables.Where(x => x.Type is FileType.cand_timevarying).ToList();
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, requiredfields);

            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-29"));
            candinfo["13"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-31"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2020-01-02"));
        }

        [Fact]
        public void DuplicateEventTest()
        {
            var bad_cand_folder = "..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\badeligiblity";

            var cand_tables = DataFile.BuildDataFilesFromDirectory(bad_cand_folder);

            cand_tables = cand_tables.Where(x => x.Type is FileType.cand_timevarying).ToList();

            var ex = Assert.Throws<Exception>(() => DataHelper.ParseEvents(cand_tables, requiredfields));
            Assert.Contains("Error: duplicate field value { candid = 2, cand_event_datetime = 12/31/2019 12:00:00 AM, field = Waiting_Time }", ex.Message);
        }
    }
}
