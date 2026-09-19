using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Imaginator.Graphics;
using Imaginator.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Benchmarks;

/// <summary>
/// Covers <see cref="FastTerminalWriter.WriteDelta"/>, the per-frame swap that
/// redraws only the terminal cells that changed. This is the piece that must
/// keep working exactly as before - it's what makes playback update frames
/// in place instead of scrolling each one out as a fresh block of text.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class FastTerminalWriterBenchmarks
{
    private FastTerminalWriter _writer = null!;
    private IAsciiRenderer _renderer = null!;
    private AsciiFrame _frameA;
    private AsciiFrame _frameB;

    [Params(90, 200)]
    public int Width { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        const int height = 40;

        // Target Stream.Null instead of the real console: WriteDelta's own
        // job is generating escape codes, and a real console/pty adds its own
        // write+flush latency on top that has nothing to do with that cost.
        _writer = new FastTerminalWriter(Stream.Null, ownsStream: false);
        _renderer = new MockAsciiRenderer();

        using var imageA = new Image<Rgba32>(Width, height, Color.CornflowerBlue);
        using var imageB = new Image<Rgba32>(Width, height, Color.IndianRed);

        _frameA = AsciiMator.PreComputeFrames(imageA, Width, height)[0];
        _frameB = AsciiMator.PreComputeFrames(imageB, Width, height)[0];
    }

    [GlobalCleanup]
    public void Cleanup() => _writer.Dispose();

    [Benchmark(Description = "WriteDelta: every pixel differs from the last frame")]
    public void WriteDelta_FullFrameChanged()
    {
        _writer.ClearCache();
        _writer.WriteDelta(_frameA, _renderer);
    }

    [Benchmark(Description = "WriteDelta: identical frame redrawn (best case, target < 1ms)")]
    public void WriteDelta_NoChange()
    {
        _writer.WriteDelta(_frameA, _renderer);
        _writer.WriteDelta(_frameA, _renderer);
    }

    [Benchmark(Description = "WriteDelta: alternating between two frames (typical animation)")]
    public void WriteDelta_Alternating()
    {
        _writer.WriteDelta(_frameA, _renderer);
        _writer.WriteDelta(_frameB, _renderer);
    }
}

// Dummy renderer implementation for isolated testing - writes a fixed-size
// ANSI reset sequence instead of a real color escape, so the benchmark
// measures the writer's own overhead rather than color formatting.
internal class MockAsciiRenderer : IAsciiRenderer
{
    public int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination)
    {
        destination[0] = (byte)'\x1b';
        destination[1] = (byte)'[';
        destination[2] = (byte)'0';
        destination[3] = (byte)'m';
        return 4;
    }
}
