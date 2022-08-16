using BenchmarkDotNet.Running;

// See https://aka.ms/new-console-template for more information
// To run from the command-line, use
// dotnet run --project .\MatchRunBenchmarks\MatchRunBenchmarks.csproj -c Release --filter *YourBenchmarkClass*
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

// switch to the below invocation in order to debug a benchmark
// this may break relative path references
//BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, new DebugInProcessConfig());
