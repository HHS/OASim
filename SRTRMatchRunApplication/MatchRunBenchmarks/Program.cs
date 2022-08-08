using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Running;
namespace MatchRunBenchmarks
{
    class Program
    {
        // To run from the command-line, use
        // dotnet run --project .\MatchRunBenchmarks\MatchRunBenchmarks.csproj -c Release --filter *YourBenchmarkClass*
        static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

        // switch to the below invocation in order to debug a benchmark
        // this may break relative path references
        //static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, new DebugInProcessConfig());
    }
}
