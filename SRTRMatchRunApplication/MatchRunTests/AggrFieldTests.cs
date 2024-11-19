using FluentAssertions;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using static MatchRunEngine.MRFunction;
using System.Data;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;

namespace MatchRunTests
{
    public class AggrFieldTests
    {
        private readonly ITestOutputHelper output;

        public AggrFieldTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        static Donor donor = new Donor("don1", new List<string> { "organ" }, new Dictionary<string, object>());
        static PotentialRecipient mrresult = new PotentialRecipient(1, "rulename1", "tiername1");
        static Screened screened = new Screened("fieldname", "expression");
        static Candidate cand1 = new Candidate("cand1", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 5.12345 } }) {MatchRunResult = null };
        static Candidate cand2 = new Candidate("cand2", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", -10 } }) { MatchRunResult = mrresult };
        static Candidate cand3 = new Candidate("cand3", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 50 } }) { MatchRunResult = mrresult };
        static Candidate cand4 = new Candidate("cand4", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 17.5 } }) { MatchRunResult = mrresult };
        static Candidate cand5 = new Candidate("cand5", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 17.5 } }) { MatchRunResult = mrresult };
        static Candidate cand6 = new Candidate("cand6", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 28 } }) { MatchRunResult = screened };
        static Candidate cand7 = new Candidate("cand7", new[] { "organ" }, new Dictionary<string, object>() { { "test_input", 2 } }) { MatchRunResult = null, Transplanted = true };
        List<Candidate> candlist = new List<Candidate> { cand1, cand2, cand3, cand4, cand5, cand6, cand7 };

        

        static Dictionary<string, IField> Fields = new Dictionary<string, IField>
        {
            { "test_input", new InputField("test_input", InputSource.candidate, DataType.numeric) }
        };

        // tests general sum functionality using match candidates
        [Fact]
        public void AggrSumTest()
        {
            var sum_aggr = new AggrField("sum", AggrType.sum, FromType.match_candidates, "true", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field", "sum_field",DataType.numeric);
            Fields.Add("sum_field", sum_aggr);
            Fields.Add("test_sum_field", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            var rounded_result = Math.Round((double)result, 5);
            rounded_result.Should().Be(75);

        }

        // tests general max functionality using match candidates
        [Fact]
        public void AggrMaxTest()
        {
            var max_aggr = new AggrField("max", AggrType.max, FromType.match_candidates, "true", "from_dataset(test_input)");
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
            var min_aggr = new AggrField("min", AggrType.min, FromType.match_candidates, "true", "from_dataset(test_input)");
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
            var mean_aggr = new AggrField("mean", AggrType.mean, FromType.match_candidates, "true", "from_dataset(test_input)");
            var mean_derived_field = new ExpressionField("test_mean_field", "mean_field",DataType.numeric);
            Fields.Add("mean_field", mean_aggr);
            Fields.Add("test_mean_field", mean_derived_field);

            var result = (mean_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand2, candlist, Fields);
            result.Should().Be(18.75);
        }

        // tests general median functionality using match candidates
        [Fact]
        public void AggrMedianTest()
        {
            var median_aggr = new AggrField("median", AggrType.median, FromType.match_candidates, "true", "from_dataset(test_input)");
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
            var sum_aggr = new AggrField("sum", AggrType.sum, FromType.tier_candidates, "true", "from_dataset(test_input)");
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
            var sum_aggr = new AggrField("sum", AggrType.sum, FromType.transplanted_candidates, "true", "from_dataset(test_input)");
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
            var sum_aggr = new AggrField("sum", AggrType.sum, FromType.match_candidates, "from_dataset(test_input) <= test_input", "from_dataset(test_input)");
            var sum_derived_field = new ExpressionField("test_sum_field_external", "sum_field_external", DataType.numeric);
            Fields.Add("sum_field_external", sum_aggr);
            Fields.Add("test_sum_field_external", sum_derived_field);

            var result = (sum_derived_field.Expression as MRNumericExpression).Evaluate(donor, cand4, candlist, Fields);
            result.Should().Be(25);
        }

        // tests that MRexpression correctly evaluates a value based on offered_candidates
        [Fact]
        public void OfferedCandValueTest()
        {
            var donor = new Donor("don1", new List<string> { "organ" }, new Dictionary<string, object>());
            var cand1 = new Candidate("cand1", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "HIUW" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand2 = new Candidate("cand2", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand3 = new Candidate("cand3", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "HIUW" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand4 = new Candidate("cand4", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand5 = new Candidate("cand5", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand6 = new Candidate("cand6", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "CAOP" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand7 = new Candidate("cand7", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "ALOB" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };

            var candlist = new List<Candidate> { cand1, cand2, cand3, cand4, cand5, cand6, cand7};
           
            var center_rank = new AggrField("center_rank", AggrType.sum, FromType.offered_candidates, "from_dataset(cand_center) == cand_center", "1");
            var center_rank_expr = new ExpressionField("center_rank_expr", "center_rank", DataType.numeric);
            var cand_center = new InputField("cand_center", InputSource.candidate, DataType.categorical);
            var fields = new Dictionary<string, IField>() 
            { 
                { "center_rank", center_rank }, 
                { "center_rank_expr", center_rank_expr },
                { "cand_center", cand_center }
            };

            (cand1.MatchRunResult as PotentialRecipient).Offered = true;
            var result1 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand1, candlist, fields);
            result1.Should().Be(1);

            (cand2.MatchRunResult as PotentialRecipient).Offered = true;
            (cand3.MatchRunResult as PotentialRecipient).Offered = true;
            var result2 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand3, candlist, fields);
            result2.Should().Be(2);

            (cand4.MatchRunResult as PotentialRecipient).Offered = true;
            (cand5.MatchRunResult as PotentialRecipient).Offered = true;
            var result3 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand5, candlist, fields);
            result3.Should().Be(3);

            (cand6.MatchRunResult as PotentialRecipient).Offered = true;
            (cand7.MatchRunResult as PotentialRecipient).Offered = true;
            var result4 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand6, candlist, fields);
            result4.Should().Be(1);
        }

        // tests that it correctly aggregates non-double values 
        [Fact]
        public void StringAggrTest()
        {
            var donor = new Donor("don1", new List<string> { "organ" }, new Dictionary<string, object>());
            var cand1 = new Candidate("cand1", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "HIUW" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand2 = new Candidate("cand2", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand3 = new Candidate("cand3", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "HIUW" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand4 = new Candidate("cand4", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand5 = new Candidate("cand5", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "MNCT" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand6 = new Candidate("cand6", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "CAOP" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };
            var cand7 = new Candidate("cand7", new[] { "organ" }, new Dictionary<string, object>() { { "cand_center", "ALOB" } }) { MatchRunResult = new PotentialRecipient(1, "rulename1", "tiername1") };

            var candlist = new List<Candidate> { cand1, cand2, cand3, cand4, cand5, cand6, cand7};
           
            var center_rank = new AggrField("distinct_center_count", AggrType.distinct, FromType.offered_candidates, "true", "from_dataset(cand_center)");
            var center_rank_expr = new ExpressionField("center_count_expr", "distinct_center_count", DataType.numeric);
            var cand_center = new InputField("cand_center", InputSource.candidate, DataType.categorical);
            var fields = new Dictionary<string, IField>() 
            { 
                { "distinct_center_count", center_rank }, 
                { "center_count_expr", center_rank_expr },
                { "cand_center", cand_center }
            };

            (cand1.MatchRunResult as PotentialRecipient).Offered = true;
            var result1 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand1, candlist, fields);
            result1.Should().Be(1);

            (cand2.MatchRunResult as PotentialRecipient).Offered = true;
            (cand3.MatchRunResult as PotentialRecipient).Offered = true;
            var result2 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand3, candlist, fields);
            result2.Should().Be(2);

            (cand4.MatchRunResult as PotentialRecipient).Offered = true;
            (cand5.MatchRunResult as PotentialRecipient).Offered = true;
            var result3 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand5, candlist, fields);
            result3.Should().Be(2);

            (cand6.MatchRunResult as PotentialRecipient).Offered = true;
            (cand7.MatchRunResult as PotentialRecipient).Offered = true;
            var result4 = (center_rank_expr.Expression as MRNumericExpression).Evaluate(donor, cand6, candlist, fields);
            result4.Should().Be(4);
        }

        // check that multiple from_dataset functions in one expression are parsed correctly
        [Fact]
        public void MultipleFromDataSetTest()
        {
            var newexpr = new MRBooleanExpression("(from_dataset(t1) > 5) || (t2 == from_dataset(t2)) || from_dataset(t3)");
            newexpr.FieldRefs["t1"].Should().Be(DataType.numeric);
            newexpr.FieldRefs["t2"].Should().Be(DataType.categorical);
            newexpr.FieldRefs["t3"].Should().Be(DataType.boolean);
        }

        // check that from_dataset and regular fields are parsed correctly
        [Fact]
        public void FromDataSetAndRegularTest()
        {
            var newexpr = new MRNumericExpression("n1 * from_dataset(n2) + (if (from_dataset(s1) == 'test', 1, 0))");
            newexpr.FieldRefs["n1"].Should().Be(DataType.numeric);
            newexpr.FieldRefs["n2"].Should().Be(DataType.numeric);
            newexpr.FieldRefs["s1"].Should().Be(DataType.categorical);
        }
    }
}
