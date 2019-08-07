using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunGUI;
using System.IO;
using CommandLine;
using static MatchRunGUI.CommandLine;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;
using static MatchRunEngine.DescriptorClass;
using FluentAssertions;

namespace MatchRunTests
{
    public class CommandLineTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;
        string correctstring = "-p ..\\..\\..\\..\\..\\..\\Scratch_And_Protoatypes\\Test_Input_Files\\LungAllocationPolicy.yml -f ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\derivedfields.yml -s ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\screenedfields.yml -t ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\tables.yml -c ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv --donor ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\don_table_filtered.csv -o ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Output_Files\\matchrun.csv -l 0";
        string badstring = "testing -f test";
        Options options;

        public CommandLineTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void InvalidArgumentsTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                var args = new[] { badstring };
                var inputs = Parser.Default.ParseArguments<Options>(args);
                inputs.Tag.Should().Be(ParserResultType.NotParsed);
            }
        }

        [Fact]
        public void ValidArgumentsTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                var args = correctstring.Split(' ');
                var inputs = Parser.Default.ParseArguments<Options>(args);
                inputs.WithParsed(o => options = o);
                inputs.Tag.Should().Be(ParserResultType.Parsed);
                options.candidate_file.Should().Be("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\Test_Data\\cand_table.csv");
            }
        }     
    }
}
