using BenchmarkDotNet.Running;

namespace Imaginator.Benchmark;

public static class Program
{
    // BenchmarkSwitcher exposes every [Config(typeof(BenchmarkConfig))] class in
    // this assembly. Run all of them with `dotnet run -c Release -- --filter *`,
    // or a single suite with e.g. `--filter *ResizeRecompute*`.
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
