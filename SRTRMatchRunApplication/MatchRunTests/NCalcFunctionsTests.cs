using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using FluentAssertions;
using static MatchRunEngine.MRExpression;
using static MatchRunEngine.Candidate;
using static MatchRunEngine.Donor;
using System.Data;

namespace MatchRunTests
{
    public class NCalcFunctionsTests
    {
        private readonly ITestOutputHelper output;

        public NCalcFunctionsTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void inlistBasicTest()
        {
            MRBooleanExpression exp1 = new MRBooleanExpression("inlist(center, center_codes)");
            MRBooleanExpression exp2 = new MRBooleanExpression("inlist(center, center_codes)");
            MRBooleanExpression exp3 = new MRBooleanExpression("inlist('1122', center_codes)");

            DataTable datatable = new DataTable();
            datatable.Columns.Add("code");
            datatable.Columns.Add("region");
            DataRow row = datatable.NewRow();
            row["code"] = "1122";
            row["region"] = "A";
            datatable.Rows.Add(row);
            row = datatable.NewRow();
            row["code"] = "2233";
            row["region"] = "B";
            datatable.Rows.Add(row);

            LookupTable table = new LookupTable("table", datatable, false, null);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "center", new InputField("center", InputSource.candidate, DataType.categorical) }
                , { "center_codes", new LookupMultipleField("center_codes", "code", table, "region == 'A'") }
            };

            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "center", "1122" } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate1 = new Candidate("id1", organsNeeded, new ValueDictionary(null, null, cand_cat_dictionary, null, null));

            cand_cat_dictionary = new Dictionary<string, string> { { "center", "2233" } };
            Candidate Candidate2 = new Candidate("id2", organsNeeded, new ValueDictionary(null, null, cand_cat_dictionary, null, null));

            HashSet<string> cands_with_nulls = new HashSet<string>();

            bool bool1 = exp1.Evaluate(null, Candidate1, null, Fields, null);
            bool bool2 = exp2.Evaluate(null, Candidate2, null, Fields, null);
            bool bool3 = exp3.Evaluate(null, null, null, Fields, null);

            Assert.True(bool1 && !bool2);
        }

        [Fact]
        public void inlistIncorrectArgumentNumberTest()
        {
            Action initializing = () => new MRBooleanExpression("inlist(center, center_codes, center_locations)");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact]
        public void inlistIncorrectArgumentTypeTest()
        {
            Action initializing = () => new MRBooleanExpression("inlist(field1, 'a')");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact]
        public void inlistNullTest()
        {
            MRBooleanExpression expression = new MRBooleanExpression("inlist(center, center_codes)");

            DataTable datatable = new DataTable();
            datatable.Columns.Add("code");
            datatable.Columns.Add("region");
            DataRow row = datatable.NewRow();
            row["code"] = "1122";
            row["region"] = "A";
            datatable.Rows.Add(row);
            row = datatable.NewRow();
            row["code"] = "2233";
            row["region"] = "B";
            datatable.Rows.Add(row);

            LookupTable table = new LookupTable("table", datatable, false, null);

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "center", new InputField("center", InputSource.candidate, DataType.categorical) }
                , { "center_codes", new LookupMultipleField("center_codes", "code", table, "region == 'A'") }
            };

            Dictionary<string, string> cand_cat_dictionary = new Dictionary<string, string> { { "center", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate1 = new Candidate("id1", organsNeeded, new ValueDictionary(null, null, cand_cat_dictionary, null, null));

            HashSet<string> cands_with_nulls = new HashSet<string>();

            bool bool1 = expression.Evaluate(null, Candidate1, null, Fields, null);

            Assert.True(!bool1);
        }

        [Fact]
        public void datetimeBasicTest()
        {
            MRDatetimeExpression exp1 = new MRDatetimeExpression("datetime(field_name)");
            MRDatetimeExpression exp2 = new MRDatetimeExpression("datetime(2001, 1, 1)");
            MRDatetimeExpression exp3 = new MRDatetimeExpression("datetime(2002, 2, 2, 2, 2, 2)");

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "field_name", new InputField("field_name", InputSource.candidate, DataType.datetime) }
            };

            Dictionary<string, DateTime?> cand_dt_dictionary = new Dictionary<string, DateTime?> { { "field_name", new DateTime(2000, 12, 12) } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(null, cand_dt_dictionary, null, null, null));

            HashSet<string> cands_with_nulls = new HashSet<string>();

            bool bool1 = exp1.Evaluate(null, Candidate, null, Fields) == new DateTime(2000, 12, 12);
            bool bool2 = exp2.Evaluate(null, null, null, null) == new DateTime(2001, 1, 1);
            bool bool3 = exp3.Evaluate(null, null, null, null) == new DateTime(2002, 2, 2, 2, 2, 2);

            Assert.True(bool1 && bool2 && bool3);
        }

        [Fact]
        public void datetimeIncorrectArgumentNumberTest()
        {
            Action initializing = () => new MRDatetimeExpression("datetime(2010, 9, 8, 7)");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact]
        public void datetimeIncorrectArgumentTypeTest()
        {
            MRDatetimeExpression expression = new MRDatetimeExpression("datetime(2010, 9.5, 8)");

            HashSet<string> hashset = new HashSet<string>();

            Action evaluating = () => expression.Evaluate(null, null, null, null);
            Exception ex = Record.Exception(evaluating);

            Assert.NotNull(ex);
        }

        [Fact]
        public void datetimeNullTest()
        {
            MRDatetimeExpression exp1 = new MRDatetimeExpression("datetime(field_name)");

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "field_name", new InputField("field_name", InputSource.candidate, DataType.datetime) }
            };

            Dictionary<string, DateTime?> cand_dt_dictionary = new Dictionary<string, DateTime?> { { "field_name", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(null, cand_dt_dictionary, null, null, null));

            HashSet<string> cands_with_nulls = new HashSet<string>();

            bool bool1 = exp1.Evaluate(null, Candidate, null, Fields) == new DateTime();

            Assert.True(bool1);
        }

        [Fact]
        public void TimeSpanDaysBasicTest()
        {
            MRNumericExpression exp1 = new MRNumericExpression("TimeSpanDays(11.5)");
            MRNumericExpression exp2 = new MRNumericExpression("TimeSpanDays(datetime(2001, 1, 1, 10, 10, 10), datetime(2002, 1, 1, 16, 10, 10))");
            MRNumericExpression exp3 = new MRNumericExpression("TimeSpanDays(datetime(2002, 1, 1, 16, 10, 10), datetime(2001, 1, 1, 10, 10, 10))");
            MRNumericExpression exp4 = new MRNumericExpression("TimeSpanDays(datetime(field1), datetime(field2))");

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "field1", new InputField("field1", InputSource.candidate, DataType.datetime) }
                , {"field2", new InputField("field2", InputSource.candidate, DataType.datetime) }
            };

            Dictionary<string, DateTime?> cand_dt_dictionary = new Dictionary<string, DateTime?> { { "field1", new DateTime(2002, 1, 1, 16, 10, 10) }, { "field2", new DateTime(2001, 1, 1, 10, 10, 10) } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(null, cand_dt_dictionary, null, null, null));

            HashSet<string> cands_with_nulls = new HashSet<string>();

            double double1 = exp1.Evaluate(null, null, null, null);
            double double2 = exp2.Evaluate(null, null, null, null);
            double double3 = exp3.Evaluate(null, null, null, null);
            double double4 = exp4.Evaluate(null, Candidate, null, Fields);

            Assert.True(double1 == 11.5 && double2 == 365.25 && double2 == double3 && double3 == double4);
        }

        [Fact]
        public void TimeSpanDaysIncorrectArgumentNumberTest()
        {
            Action initializing = () => new MRNumericExpression("TimeSpanDays(1, 1, 1)");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact] 
        public void TimeSpanDaysIncorrectArgumentTypeTest()
        {
            MRNumericExpression expression = new MRNumericExpression("TimeSpanDays(1, 2)");

            HashSet<string> hashset = new HashSet<string>();

            Action evaluating = () => expression.Evaluate(null, null, null, null);
            Exception ex = Record.Exception(evaluating);

            Assert.NotNull(ex);
        }

        [Fact]
        public void TimeSpanDaysNullTest()
        {
            MRNumericExpression expression = new MRNumericExpression("TimeSpanDays(field_name)");

            HashSet<string> hashset = new HashSet<string>();

            Dictionary<string, IField> Fields = new Dictionary<string, IField>
            {
                { "field_name", new InputField("field_name", InputSource.candidate, DataType.numeric) }
            };

            Dictionary<string, double?> cand_num_dictionary = new Dictionary<string, double?> { { "field_name", null } };
            string[] organsNeeded = new[] { "organ1", "organ2" };
            Candidate Candidate = new Candidate("id", organsNeeded, new ValueDictionary(cand_num_dictionary, null, null, null, null));

            double result = expression.Evaluate(null, Candidate, null, Fields);

            Assert.True(double.IsNaN(result));
        }

        [Fact]
        public void AddTimeSpanBasicTest()
        {
            MRDatetimeExpression expression = new MRDatetimeExpression("AddTimeSpan(datetime(2001, 1, 1), TimeSpanDays(1.5))");

            HashSet<string> hashset = new HashSet<string>();

            DateTime result = expression.Evaluate(null, null, null, null);

            Assert.True(result == new DateTime(2001, 1, 2, 12, 0, 0));
        }

        [Fact]
        public void AddTimeSpanIncorrectArgumentNumberTest()
        {
            Action initializing = () => new MRDatetimeExpression("AddTimeSpan(datetime(2001, 1, 1))");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact]
        public void AddTimeSpanIncorrectArgumentTypeTest()
        {
            MRDatetimeExpression expression = new MRDatetimeExpression("AddTimeSpan(datetime(2001, 1, 1), datetime(2002, 1, 1))");

            HashSet<string> hashset = new HashSet<string>();

            Action evaluating = () => expression.Evaluate(null, null, null, null);
            Exception ex = Record.Exception(evaluating);

            Assert.NotNull(ex);
        }

        [Fact]
        public void SubtractTimeSpanBasicTest()
        {
            MRDatetimeExpression expression = new MRDatetimeExpression("SubtractTimeSpan(datetime(1996, 11, 15), TimeSpanDays(10.25))");

            HashSet<string> hashset = new HashSet<string>();

            DateTime result = expression.Evaluate(null, null, null, null);

            Assert.True(result == new DateTime(1996, 11, 4, 18, 0, 0));
        }

        [Fact]
        public void SubtractTimeSpanIncorrectArgumentNumberTest()
        {
            Action initializing = () => new MRDatetimeExpression("SubtractTimeSpan(datetime(2001, 1, 1), TimeSpanDays(1), TimeSpanDays(2.5))");

            Exception ex = Record.Exception(initializing);

            Assert.NotNull(ex);
        }

        [Fact] 
        public void SubstractTimeSpanIncorrectArgumentTypeTest()
        {
            MRDatetimeExpression expression = new MRDatetimeExpression("AddTimeSpan(datetime(2001, 1, 1), 99)");

            HashSet<string> hashset = new HashSet<string>();

            Action evaluating = () => expression.Evaluate(null, null, null, null);
            Exception ex = Record.Exception(evaluating);

            Assert.NotNull(ex);
        }
    }
}
