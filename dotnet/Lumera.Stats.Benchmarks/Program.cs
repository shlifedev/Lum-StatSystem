#nullable enable
using System;
using BenchmarkDotNet.Running;

namespace Lumera.Stats.Benchmarks;

internal static class Program
{
    private static void Main(string[] args)
    {
        // Verify that both implementations produce identical stat values before measuring.
        new StatSystemBenchmarks<int>().VerifyParity();

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
