using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using Imaginator.Graphics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Benchmarks;

/// <summary>
/// Covers <see cref="AsciiMator.PreComputeFrames"/>, the hot path that turns a
/// loaded image (static or animated) into the grid of <see cref="AsciiPixel"/>
/// the terminal writer renders.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class AsciiMatorBenchmarks
{
    private Image<Rgba32> _image = null!;

    /// <summary>Source image resolution, before it gets downscaled to terminal size.</summary>
    [Params(200, 500)]
    public int SourceSize { get; set; }

    /// <summary>Number of frames in the loaded image (1 = static image, >1 = animated gif).</summary>
    [Params(1, 20)]
    public int FrameCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image<Rgba32>(SourceSize, SourceSize, Color.CornflowerBlue);
        for (var i = 1; i < FrameCount; i++)
        {
            using var frame = new Image<Rgba32>(SourceSize, SourceSize, Color.AliceBlue);
            _image.Frames.AddFrame(frame.Frames.RootFrame);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _image.Dispose();

    [Benchmark(Description = "PreComputeFrames: downscale to typical terminal size (90x40)")]
    public List<AsciiFrame> PreComputeFrames() => AsciiMator.PreComputeFrames(_image, 90, 40);
}

/// <summary>
/// Reproduces what happens while a user drags a terminal window's edge while
/// an animated gif is playing: <see cref="AsciiMator.PreComputeFrames"/> gets
/// called again for every settled resize, against the *original* full-size,
/// full-frame-count image. This is the scenario that used to freeze the
/// program - the old implementation cloned every frame of the source image
/// at full resolution on every single one of these calls.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class ResizeRecomputeBenchmarks
{
    private const int ResizeEvents = 5;

    private Image<Rgba32> _animatedImage = null!;

    [Params(20, 60)]
    public int FrameCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _animatedImage = new Image<Rgba32>(500, 500, Color.CornflowerBlue);
        for (var i = 1; i < FrameCount; i++)
        {
            using var frame = new Image<Rgba32>(500, 500, Color.AliceBlue);
            _animatedImage.Frames.AddFrame(frame.Frames.RootFrame);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _animatedImage.Dispose();

    [Benchmark(Description = "Simulated window resize: recompute frames 5x in a row")]
    public void RepeatedResize()
    {
        for (var i = 0; i < ResizeEvents; i++)
        {
            // Alternate target size like a window edge being dragged back and forth.
            var width = i % 2 == 0 ? 90 : 110;
            AsciiMator.PreComputeFrames(_animatedImage, width, 40);
        }
    }
}
