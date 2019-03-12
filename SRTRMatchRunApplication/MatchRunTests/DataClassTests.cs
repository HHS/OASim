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
            FieldClasses.CategoricalField cf = new FieldClasses.CategoricalField("Test CF"
                                                                                 ,"candidate"
                                                                                 ,new string[] { "test1", "test1" });
            // once levels getter is implemented, test whether the duplicate was saved

        }

        [Fact]
        public void CategoricalFieldInvalidSourceTest()
        {
            Exception ex = Assert.Throws<ArgumentException>(() =>
                new FieldClasses.CategoricalField("Test CF"
                                                   , "bad value"
                                                   , new string[] { })
            );

            output.WriteLine(ex.Message);
        }
    }
}
