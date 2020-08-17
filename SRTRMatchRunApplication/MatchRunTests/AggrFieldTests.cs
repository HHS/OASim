using FluentAssertions;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;

namespace MatchRunTests
{
    public class AggrFieldTests
    {
        private readonly ITestOutputHelper output;

        public AggrFieldTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        static HashSet<string> null_cand_ids = new HashSet<string>();
        static DataClasses.Donor donor = new DataClasses.Donor("don1", "organ", null, null, null, null, null);
        static DataClasses.Candidate cand1 = new DataClasses.Candidate("cand1", new[] { "organ" }, new Dictionary<string, double?>() { { "test_input", 5.12345 } }, null, null, null, null);
        static DataClasses.Candidate cand2 = new DataClasses.Candidate("cand2", new[] { "organ" }, new Dictionary<string, double?>() { { "test_input", -10 } }, null, null, null, null);
        static DataClasses.Candidate cand3 = new DataClasses.Candidate("cand3", new[] { "organ" }, new Dictionary<string, double?>() { { "test_input", 50 } }, null, null, null, null);
        static DataClasses.Candidate cand4 = new DataClasses.Candidate("cand4", new[] { "organ" }, new Dictionary<string, double?>() { { "test_input", 17.5 } }, null, null, null, null);
        static DataClasses.Candidate cand5 = new DataClasses.Candidate("cand5", new[] { "organ" }, new Dictionary<string, double?>() { { "test_input", 17.5 } }, null, null, null, null);
        List<DataClasses.Candidate> candlist = new List<DataClasses.Candidate> { cand1, cand2, cand3, cand4, cand5 };

        static Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "test_input", new InputField("test_input", InputSource.candidate, DataType.numeric) }
            };

        [Fact]
        public void AggrSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrFieldDescriptor.AggrType.sum, "test_input");
            var sum_derived_field = new ExpressionField("test_sum_field", "sum_field",DataType.numeric);
            Fields.Add("sum_field", sum_aggr);
            Fields.Add("test_sum_field", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, Fields, candlist, ref null_cand_ids);
            var rounded_result = Math.Round((double)result, 5);
            rounded_result.Should().Be(80.12345);

        }

        [Fact]
        public void AggrMaxTest()
        {
            var max_aggr = new AggrField("max", AggrFieldDescriptor.AggrType.max, "test_input");
            var max_derived_field = new ExpressionField("test_max_field", "max_field",DataType.numeric);
            Fields.Add("max_field", max_aggr);
            Fields.Add("test_max_field", max_derived_field);

            var result = (max_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, Fields, candlist, ref null_cand_ids);
            result.Should().Be(50);
        }

        [Fact]
        public void AggrMinTest()
        {
            var min_aggr = new AggrField("min", AggrFieldDescriptor.AggrType.min, "test_input");
            var min_derived_field = new ExpressionField("test_min_field", "min_field",DataType.numeric);
            Fields.Add("min_field", min_aggr);
            Fields.Add("test_min_field", min_derived_field);

            var result = (min_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, Fields, candlist, ref null_cand_ids);
            result.Should().Be(-10);
        }

        [Fact]
        public void AggrMeanTest()
        {
            var mean_aggr = new AggrField("mean", AggrFieldDescriptor.AggrType.mean, "test_input");
            var mean_derived_field = new ExpressionField("test_mean_field", "mean_field",DataType.numeric);
            Fields.Add("mean_field", mean_aggr);
            Fields.Add("test_mean_field", mean_derived_field);

            var result = (mean_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, Fields, candlist, ref null_cand_ids);
            result.Should().Be(16.02469);
        }

        [Fact]
        public void AggrMedianTest()
        {
            var median_aggr = new AggrField("median", AggrFieldDescriptor.AggrType.median, "test_input");
            var median_derived_field = new ExpressionField("test_median_field", "median_field",DataType.numeric);
            Fields.Add("median_field", median_aggr);
            Fields.Add("test_median_field", median_derived_field);

            var result = (median_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, Fields, candlist, ref null_cand_ids);
            result.Should().Be(17.5);
        }
    }
}
