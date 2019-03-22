using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using MatchRunEngine;

namespace MatchRunTests
{
    public class MRExpressionTests
    {
        private readonly ITestOutputHelper output;

        public MRExpressionTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Fact]
        public void ShouldBeTrueTests()
        {
            //MRExpression Expression = new MRExpression("1 == 1");
            //DataClasses.DonorClass Donor = new DataClasses.DonorClass("C801","heart",)
            //Assert.True(Expression.Evaluate());

        }
    }
}
