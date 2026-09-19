using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;

namespace Imaginator.Benchmarks;

/// <summary>
/// Shared BenchmarkDotNet configuration: memory diagnostics on, plus a column
/// set that makes allocation regressions (the thing that bit us with resizing
/// a gif mid-playback) obvious at a glance.
/// </summary>
public class BenchmarkConfig : ManualConfig
{
    public BenchmarkConfig()
    {
        AddDiagnoser(MemoryDiagnoser.Default);
        AddColumn(
            TargetMethodColumn.Method,
            StatisticColumn.Mean,
            StatisticColumn.Error,
            StatisticColumn.StdDev,
            StatisticColumn.Min,
            StatisticColumn.Max,
            RankColumn.Arabic
        );
    }
}
