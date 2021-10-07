using FluentAssertions;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.MRFunction;
using System.Data;
using static MatchRunEngine.Data.ValueDictionary;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using MatchRunEngine.Data;

namespace MatchRunTests
{
    public class AggrFieldTests
    {
        private readonly ITestOutputHelper output;

        public AggrFieldTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        static Donor donor = new Donor("don1", "organ", new MatchRunEngine.Data.ValueDictionary());
        static IMRResult.Offered mrresult = new IMRResult.Offered(1, "rulename1", "tiername1");
        static IMRResult.Screened screened = new IMRResult.Screened("fieldname", "expression");
        static Candidate cand1 = new Candidate("cand1", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 5.12345 } }, null, null, null, null)) { MatchRunResults = { { donor.id, null } } };
        static Candidate cand2 = new Candidate("cand2", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", -10 } }, null, null, null, null)) { MatchRunResults = { { donor.id, mrresult } } };
        static Candidate cand3 = new Candidate("cand3", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 50 } }, null, null, null, null)) { MatchRunResults = { { donor.id, mrresult } } };
        static Candidate cand4 = new Candidate("cand4", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 17.5 } }, null, null, null, null)) { MatchRunResults = { { donor.id, mrresult } } };
        static Candidate cand5 = new Candidate("cand5", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 17.5 } }, null, null, null, null)) { MatchRunResults = { { donor.id, mrresult } } };
        static Candidate cand6 = new Candidate("cand6", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 28 } }, null, null, null, null)) { MatchRunResults = { { donor.id, screened } } };
        static Candidate cand7 = new Candidate("cand7", new[] { "organ" }, new ValueDictionary(new Dictionary<string, double?>() { { "test_input", 2 } }, null, null, null, null)) { MatchRunResults = { { donor.id, null } }, transplanted = true };
        List<Candidate> candlist = new List<Candidate> { cand1, cand2, cand3, cand4, cand5, cand6, cand7 };

        

        static Dictionary<string, IField> Fields = new Dictionary<string, IField>
        {
            { "test_input", new InputField("test_input", InputSource.candidate, DataType.numeric) }
        };

        // tests general sum functionality using match candidates
        [Fact]
        public void AggrSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrFieldDescriptor.AggrType.sum, AggrFieldDescriptor.FromType.match_candidates, "true", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field", "sum_field",DataType.numeric);
            Fields.Add("sum_field", sum_aggr);
            Fields.Add("test_sum_field", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            var rounded_result = Math.Round((double)result, 5);
            rounded_result.Should().Be(80.12345);

        }

        // tests general max functionality using match candidates
        [Fact]
        public void AggrMaxTest()
        {
            var max_aggr = new AggrField("max", AggrFieldDescriptor.AggrType.max, AggrFieldDescriptor.FromType.match_candidates, "true", "from_dataset(test_input)");
            var max_derived_field = new ExpressionField("test_max_field", "max_field",DataType.numeric);
            Fields.Add("max_field", max_aggr);
            Fields.Add("test_max_field", max_derived_field);

            var result = (max_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(50);
        }

        // tests general min functionality using match candidates
        [Fact]
        public void AggrMinTest()
        {
            var min_aggr = new AggrField("min", AggrFieldDescriptor.AggrType.min, AggrFieldDescriptor.FromType.match_candidates, "true", "from_dataset(test_input)");
            var min_derived_field = new ExpressionField("test_min_field", "min_field",DataType.numeric);
            Fields.Add("min_field", min_aggr);
            Fields.Add("test_min_field", min_derived_field);

            var result = (min_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(-10);
        }

        // tests general mean functionality using match candidates
        [Fact]
        public void AggrMeanTest()
        {
            var mean_aggr = new AggrField("mean", AggrFieldDescriptor.AggrType.mean, AggrFieldDescriptor.FromType.match_candidates, "true", "from_dataset(test_input)");
            var mean_derived_field = new ExpressionField("test_mean_field", "mean_field",DataType.numeric);
            Fields.Add("mean_field", mean_aggr);
            Fields.Add("test_mean_field", mean_derived_field);

            var result = (mean_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(16.02469);
        }

        // tests general median functionality using match candidates
        [Fact]
        public void AggrMedianTest()
        {
            var median_aggr = new AggrField("median", AggrFieldDescriptor.AggrType.median, AggrFieldDescriptor.FromType.match_candidates, "true", "from_dataset(test_input)");
            var median_derived_field = new ExpressionField("test_median_field", "median_field",DataType.numeric);
            Fields.Add("median_field", median_aggr);
            Fields.Add("test_median_field", median_derived_field);

            var result = (median_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(17.5);
        }

        // tests that MRExpression correctly selects tier cands using sum calculation
        [Fact]
        public void TierCandsSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrFieldDescriptor.AggrType.sum, AggrFieldDescriptor.FromType.tier_candidates, "true", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field_tier", "sum_field_tier", DataType.numeric);
            Fields.Add("sum_field_tier", sum_aggr);
            Fields.Add("test_sum_field_tier", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(75);
        }

        // tests that MRExpression correctly selects transplanted cands using sum calculation
        [Fact]
        public void TransplantedCandsSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrFieldDescriptor.AggrType.sum, AggrFieldDescriptor.FromType.transplanted_candidates, "true", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field_transplanted", "sum_field_transplanted", DataType.numeric);
            Fields.Add("sum_field_transplanted", sum_aggr);
            Fields.Add("test_sum_field_transplanted", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(2);
        }

        // tests that MRExpression evaluates the expression correctly when referening both internal and external candidates using match candidates
        [Fact]
        public void ExternalCandSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrFieldDescriptor.AggrType.sum, AggrFieldDescriptor.FromType.match_candidates, "from_dataset(test_input) <= test_input", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field_external", "sum_field_external", DataType.numeric);
            Fields.Add("sum_field_external", sum_aggr);
            Fields.Add("test_sum_field_external", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand4, candlist, Fields);
            result.Should().Be(30.12345);
        }
    }
}
