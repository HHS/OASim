using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunConsole;
using System.IO;

namespace MatchRunTests
{
    public class ArgumentParsingTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public ArgumentParsingTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void InvalidNumberOfArgumentsTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);
                Program.ParseArguments(new string[] { "one", "two", "three", "four"});
                string expected = "Invalid number of arguments" 
                                  + System.Environment.NewLine + 
                                  "Format: program.exe policy_file candidate_file donor_file output_path" 
                                  + System.Environment.NewLine;
                Assert.Equal(expected, sw.ToString());
            }

        }
    }
}
