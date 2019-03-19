using System;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;
using MatchRunConsole;
using System.IO;
using System.Collections.Generic;
using FluentAssertions;

namespace MatchRunTests
{
    public class RequiredFieldsTests
    {
        // An Xunit-specific way of getting output to the console when tests are run
        private readonly ITestOutputHelper output;

        public RequiredFieldsTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void RequiredFieldsTest()
        {
            using (StringWriter sw = new StringWriter())
            {
                Console.SetOut(sw);

                List<FieldClasses.Field> comparelist = new List<FieldClasses.Field>();
                comparelist.Add(new FieldClasses.NumericField("numeric_field_2", FieldClasses.DataSource_EnumValues.candidate));
                comparelist.Add(new FieldClasses.NumericField("numeric_field_3", FieldClasses.DataSource_EnumValues.candidate));

                PolicyClass testpolicy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<FieldClasses.Field> testfields = PolicyClass.GetRequiredFields(testpolicy);

                comparelist.Should().BeEquivalentTo(testfields);
            }

        }
    }
}
