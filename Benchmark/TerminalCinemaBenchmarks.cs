using System;
using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Imaginator.Enums;
using Imaginator.Graphics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Benchmark
{
    [SimpleJob(RunStrategy.ColdStart, launchCount: 1, warmupCount: 1, iterationCount: 3, invocationCount: 1)]
    [MemoryDiagnoser]
    public class TerminalCinemaBenchmarks
    {
        private Image<Rgba32> _staticImage = null!;
        private Image<Rgba32> _animatedImage = null!;
        private string _imagePath = string.Empty;

        [Params(RenderMode.Plain, RenderMode.Colored)]
        public RenderMode Mode { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            Console.SetOut(StreamWriter.Null);
            Console.SetError(StreamWriter.Null);

            _staticImage = new Image<Rgba32>(200, 200, Color.AliceBlue);

            _animatedImage = new Image<Rgba32>(200, 200, Color.AliceBlue);
            for (int i = 0; i < 9; i++)
            {
                using var tempFrame = new Image<Rgba32>(200, 200, Color.CornflowerBlue);
                _animatedImage.Frames.AddFrame(tempFrame.Frames.RootFrame);
            }

            var dir = Path.Combine("Images");
            Directory.CreateDirectory(dir);
            _imagePath = Path.Combine(dir, "cinema_image.png");
            _staticImage.Save(_imagePath);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            _staticImage?.Dispose();
            _animatedImage?.Dispose();

            if (File.Exists(_imagePath))
            {
                File.Delete(_imagePath);
            }
        }

        [Benchmark]
        public void ShowStaticImage()
        {
            TerminalCinema.ShowStaticImageInAscii(_staticImage, Mode);
        }

        [Benchmark]
        public async Task ShowAnimatedImage()
        {
            await TerminalCinema.ShowAnimatedImageInAscii(_animatedImage, Mode);
        }
    }
}
