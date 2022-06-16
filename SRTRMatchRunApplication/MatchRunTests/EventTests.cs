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
    public class EventTests
    {
        private readonly ITestOutputHelper output;

        public EventTests(ITestOutputHelper output)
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
        public void UpdateCandTest()
        {
            var cand_tables = DataSourceTable.BuildTablesFromDirectory(cand_folder);
            var all_events = DataHelper.ParseEvents(cand_tables, requiredfields);
            var candinfo = CreateCandidatesForSimulation(cand_tables, all_events, requiredfields);
            var dictionary = new ValueDictionary();
            dictionary.NumericValues.Add("Age_At_Listing", 50.5);
            dictionary.CategoricalValues.Add("Disease_Classification", "test_status");
            dictionary.DatetimeValues.Add("new_date", DateTime.Parse("2015-01-01"));

            var cand_update = new Cand_Event("1", DateTime.Parse("2019-12-29"), dictionary);
            cand_update.UpdateCand(candinfo["1"]);

            candinfo["1"].Dictionaries.NumericValues["Age_At_Listing"].Should().Be(50.5);
            candinfo["1"].Dictionaries.CategoricalValues["Disease_Classification"].Should().Be("test_status");
            candinfo["1"].Dictionaries.DatetimeValues["new_date"].Should().Be(DateTime.Parse("2015-01-01"));
        }

        [Fact]
        public void GetDonorTest()
        {
            var dictionary = new ValueDictionary();
            dictionary.NumericValues.Add("Age_At_Listing", 50.5);
            dictionary.CategoricalValues.Add("Disease_Classification", "test_status");
            dictionary.DatetimeValues.Add("new_date", DateTime.Parse("2015-01-01"));

            var donor_update = new Don_Event("1", DateTime.Parse("2020-01-01"), new List<string> { "organ" }, dictionary);
            var donor = donor_update.CreateDonor();

            donor.Dictionaries.NumericValues["Age_At_Listing"].Should().Be(50.5);
            donor.Dictionaries.CategoricalValues["Disease_Classification"].Should().Be("test_status");
            donor.Dictionaries.DatetimeValues["new_date"].Should().Be(DateTime.Parse("2015-01-01"));
        }

    }
}
