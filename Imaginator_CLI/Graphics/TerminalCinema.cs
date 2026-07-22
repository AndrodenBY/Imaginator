using System.Diagnostics;
using Imaginator.Constants;
using Imaginator.Enums;
using Imaginator.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Graphics;

public static class TerminalCinema
{
    public static void ShowStaticImageInAscii(Image<Rgba32> loadedImage, RenderMode mode)
    {
        var renderer = AnsiColor.GetRenderer(mode);
        var (width, height) = RenderSizing.GetRenderSize(loadedImage.Width, loadedImage.Height);
        var frame = AsciiMator.PreComputeFrames(loadedImage, width, height)[0];

        Console.Write(AnsiConstants.PrepareCanvas);
        using var terminalWriter = new FastTerminalWriter();
        terminalWriter.WriteDelta(frame, renderer);
        Console.Write(AnsiConstants.ResetTerminal + "\n");
    }

    public static async Task ShowAnimatedImageInAscii(Image<Rgba32> loadedImage, RenderMode mode)
    {
        var renderer = AnsiColor.GetRenderer(mode);
        var (width, height) = RenderSizing.GetRenderSize(loadedImage.Width, loadedImage.Height);
        var frames = AsciiMator.PreComputeFrames(loadedImage, width, height);
        var delays = loadedImage.Frames.Select(TimeHelper.GetDelay).ToList();

        Console.Write(AnsiConstants.PrepareCanvas);
        
        using var terminalWriter = new FastTerminalWriter();
        
        int startWidth = Console.WindowWidth;
        int startHeight = Console.WindowHeight;

        while (!TimeHelper.IsExitRequested())
        {
            int iterator = 0;
            int totalFrames = frames.Count;

            while (iterator < totalFrames)
            {
                if (Console.WindowWidth != startWidth || Console.WindowHeight != startHeight)
                {
                    Console.Clear();
                    startWidth = Console.WindowWidth;
                    startHeight = Console.WindowHeight;
                    (width, height) = RenderSizing.GetRenderSize(loadedImage.Width, loadedImage.Height);
                    frames = AsciiMator.PreComputeFrames(loadedImage, width, height);
                    
                    terminalWriter.ClearCache();
                    break;
                }

                var stopWatch = Stopwatch.StartNew();
                terminalWriter.WriteDelta(frames[iterator], renderer);
                stopWatch.Stop();

                int elapsedMilliseconds = (int)stopWatch.ElapsedMilliseconds;
                int targetDelayMillisecond = delays[iterator];

                if (elapsedMilliseconds < targetDelayMillisecond)
                {
                    await Task.Delay(targetDelayMillisecond - elapsedMilliseconds);
                    iterator++;
                }
                else
                {
                    int overdueMilliseconds = elapsedMilliseconds - targetDelayMillisecond;
                    iterator++;

                    while (iterator < totalFrames && overdueMilliseconds > 0)
                    {
                        int skippedFrameDelay = delays[iterator];
                        if (overdueMilliseconds >= skippedFrameDelay)
                        {
                            overdueMilliseconds -= skippedFrameDelay;
                            iterator++;
                        }
                        else
                        {
                            break;
                        }
                    }
                }

                if (TimeHelper.IsExitRequested())
                {
                    break;
                }
            }

            Console.Write(AnsiConstants.ResetTerminal);
        }
    }
}
