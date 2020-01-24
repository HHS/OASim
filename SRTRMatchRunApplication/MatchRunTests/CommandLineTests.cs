using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunGUI;
using System.IO;
using CommandLine;
using static MatchRunGUI.CommandLine;
using static MatchRunEngine.MRFunction;
using static MatchRunEngine.FieldReader;
using static MatchRunEngine.DescriptorClass;
using static MatchRunEngine.Table;
using FluentAssertions;
using System.Linq;

namespace MatchRunTests
{
    public class CommandLineTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;
        string correctstring = "--allocation ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\LungAllocationPolicy_grouping.yml " +
            "--derived ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\derivedfields.yml " +
            "--screened ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\screenedfields.yml " +
            "--tables ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\tables.yml " +
            "--candidate ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\cand_file_query.sql ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\gamgee1903.dsn " +
            "--donor ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\mr_don_data_screenings.csv " +
            "--output ..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Output_Files\\cmdtest.csv";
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
                var cand_desc = CreateDescriptorFromArgs("candidate", options.candidate.ToArray());
                var don_desc = CreateDescriptorFromArgs("donor", options.donor.ToArray());
                (cand_desc as MatchRunEngine.DbTableDescriptor).QueryPath.Should().Contain("\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\cand_file_query.sql");
                (don_desc as MatchRunEngine.FileTableDescriptor).Path.Should().Contain("\\Scratch_And_Prototypes\\Test_Input_Files\\HLAInput\\mr_don_data_screenings.csv");
            }
        }     
    }
}
