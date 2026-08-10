using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using Imaginator.Graphics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Benchmark
{
    [MemoryDiagnoser]
    public class RendererBenchmarks
    {
        private Image<Rgba32> _image = null!;

        [Params(100, 200, 400)]
        public int ImageSize { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _image = new Image<Rgba32>(ImageSize, ImageSize, Color.AliceBlue);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            _image?.Dispose();
        }

        [Benchmark]
        public List<AsciiPixel[,]> PreComputeFrames()
        {
            return AsciiMator.PreComputeFrames(_image, ImageSize, ImageSize);
        }
    }
}
