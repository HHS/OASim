using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;

namespace MatchRunTests
{

    public class DataClassTests
    {

        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public DataClassTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void CategoricalFieldDuplicateLevelTest()
        {
            /*
            FieldClasses.DataSource_EnumValues Source = FieldClasses.DataSource_EnumValues.candidate;
            FieldClasses.CategoricalField cf = new FieldClasses.CategoricalField("Test CF"
                                                                                 ,Source
                                                                                 ,new string[] { "test1", "test1" });
            // once levels getter is implemented, test whether the duplicate was saved
            */
        }
    }
}
