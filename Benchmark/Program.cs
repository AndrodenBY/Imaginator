using System;
using System.IO;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;

namespace Imaginator.Benchmark
{
    public class Program
    {
        public static void Main()
        {
            var config = CreateConfig();
            
            BenchmarkRunner.Run<RendererBenchmarks>(config);
            BenchmarkRunner.Run<TerminalCinemaBenchmarks>(config);

            Console.WriteLine($"Benchmarks completed. JSON reports saved to: {config.ArtifactsPath}");
        }

        private static ManualConfig CreateConfig()
        {
            var config = ManualConfig.CreateEmpty();
            
            config.AddLogger(ConsoleLogger.Default);
            config.AddColumnProvider(DefaultColumnProviders.Instance);
            
            config.AddJob(Job.Default
                .WithWarmupCount(1)
                .WithIterationCount(5)
                .WithId("FastRun"));
            
            config.AddDiagnoser(MemoryDiagnoser.Default);
            config.AddExporter(JsonExporter.Full);
            
            config.WithOptions(ConfigOptions.JoinSummary);
            config.ArtifactsPath = Path.Combine(Directory.GetCurrentDirectory(), "Results");

            return config;
        }
    }
}
