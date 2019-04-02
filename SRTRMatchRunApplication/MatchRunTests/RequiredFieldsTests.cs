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

                List<(string, HashSet<string>)> comparelist = new List<(string, HashSet<string>)>();
                comparelist.Add(("numeric_field_2", new HashSet<string>()));
                comparelist.Add(("numeric_field_3", new HashSet<string>()));
                comparelist.Add(("donor_numeric_1", new HashSet<string>()));
                comparelist.Add(("category_field_1", new HashSet<string> { "A", "B" }));
                comparelist.Add(("numeric_field_1", new HashSet<string>()));


                PolicyClass testpolicy = FileReader.ReadYamlFile("..\\..\\..\\..\\..\\..\\Scratch_And_Prototypes\\Test_Input_Files\\yamlfile.yml");
                List<(string, HashSet<string>)> testfields = PolicyClass.GetRequiredFields(testpolicy);

                comparelist.Should().BeEquivalentTo(testfields);
            }

        }
    }
}
