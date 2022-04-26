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
            var cand_tables = DataSourceTable.BuildTablesFromDirectory(cand_folder);
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, requiredfields);

            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-29"));
            candinfo["5"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-31"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2020-01-02"));
        }

        [Fact]
        public void StaticEligibiltyTest()
        {
            var cand_tables = DataSourceTable.BuildTablesFromDirectory(cand_folder);
            var don_event_only = new List<IEvent>
            {
                new Don_Event("1", DateTime.Parse("2019-07-07"), new ValueDictionary())
            };
            var candinfo = CreateCandidatesForSimulation(cand_tables, don_event_only, requiredfields);

            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
            candinfo["5"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2019-07-07"));
        }

        [Fact]
        public void TimeVaryingEligibiltyTest()
        {
            var cand_tables = DataSourceTable.BuildTablesFromDirectory(cand_folder);
            cand_tables = cand_tables.Where(x => x.Type is TableType.timevarying).ToList();
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, requiredfields);

            candinfo["1"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-29"));
            candinfo["13"].Eligibility_date.Should().Be(DateTime.Parse("2019-12-31"));
            candinfo["14"].Eligibility_date.Should().Be(DateTime.Parse("2020-01-02"));
        }

        [Fact]
        public void DuplicateEventTest()
        {
            var cand_tables = DataSourceTable.BuildTablesFromDirectory(cand_folder);
            cand_tables = cand_tables.Where(x => x.Type is TableType.timevarying).ToList();
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var repeatevent = all_events[0];
            all_events.Add(repeatevent);

            var ex = Assert.Throws<Exception>(() => CreateCandidatesForSimulation(cand_tables, all_events, requiredfields));
            Assert.Contains("duplicate field values with the same event_datetime 12/29/2019 12:00:00 AM", ex.Message);
        }


    }
}
