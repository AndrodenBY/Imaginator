using System.Diagnostics;
using Imaginator.Constants;
using Imaginator.Enums;
using Imaginator.Factories;
using Imaginator.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Imaginator.Graphics;

public static class TerminalCinema
{
    public static void ShowStaticImageInAscii(Image<Rgba32> loadedImage, RenderMode mode)
    {
        Console.Write(AnsiConstants.PrepareCanvas);
    
        var renderer = RendererFactory.RenderAscii(mode);
        var frame = AsciiMator.BuildFrame(loadedImage, renderer);
    
        Console.Write(frame);
        Console.Write(AnsiConstants.ResetTerminal + "\n");
    }
    
    public static async Task ShowAnimatedImageInAscii(Image<Rgba32> loadedImage, RenderMode mode)
    {
        int lastWidth = Console.WindowWidth;
        int lastHeight = Console.WindowHeight;

        // 1. Initial Pre-compute
        var frames = AsciiMator.PreComputeFrames(loadedImage, mode);
    
        while (!TimeHelper.IsExitRequested())
        {
            // 2. Play frames, but pass the current dimensions to watch for changes
            bool resized = await PlayAnimationWithResizeDetection(frames, loadedImage, mode);

            // 3. If a resize was detected, re-compute based on NEW terminal size
            if (resized)
            {
                Console.Clear();
                frames = AsciiMator.PreComputeFrames(loadedImage, mode);
                FastTerminalWriter.ClearCache();
            }
        }
    }

    // Ensure the parameters match: (List of grids, then the Image)
    private static async Task<bool> PlayAnimationWithResizeDetection(
        List<AsciiPixel[,]> frames, 
        Image<Rgba32> originalImage, 
        RenderMode mode)
    {
        var delays = originalImage.Frames.Select(f => TimeHelper.GetDelay(f)).ToList();
        int startWidth = Console.WindowWidth;
        int startHeight = Console.WindowHeight;

        for (int i = 0; i < frames.Count; i++)
        {
            // DETECTION: If dimensions changed, exit loop to trigger re-compute
            if (Console.WindowWidth != startWidth || Console.WindowHeight != startHeight)
            {
                return true; 
            }

            var sw = Stopwatch.StartNew();
            FastTerminalWriter.WriteDelta(frames[i]);

            int waitTime = delays[i] - (int)sw.ElapsedMilliseconds;
            if (waitTime > 0) await Task.Delay(waitTime);
        
            if (TimeHelper.IsExitRequested()) break;
        }
        return false;
    }
}


// public static async Task ShowAnimatedImageInAscii(Image<Rgba32> loadedImage, RenderMode mode)
// {
//     var cachedFrames = new List<(string Content, int Delay)>();
//     var renderer = RendererFactory.RenderAscii(mode);
//
//     // Move to (0,0) once at the start
//     Console.Clear();
//     Console.CursorVisible = false;
//
//     while (!TimeHelper.IsExitRequested())
//     {
//         for (int i = 0; i < loadedImage.Frames.Count; i++)
//         {
//             string content;
//             int delay;
//
//             if (i < cachedFrames.Count)
//             {
//                 (content, delay) = cachedFrames[i];
//             }
//             else
//             {
//                 // First loop: Process and store
//                 using var frame = loadedImage.Frames.CloneFrame(i);
//                 content = AsciiMator.BuildFrame(frame, renderer);
//                 delay = TimeHelper.GetDelay(loadedImage.Frames[i]);
//                 cachedFrames.Add((content, delay));
//             }
//
//             var sw = Stopwatch.StartNew();
//         
//             // Fast reset to top
//             Console.SetCursorPosition(0, 0);
//             Console.Write(content);
//
//             // High-precision wait
//             int waitTime = delay - (int)sw.ElapsedMilliseconds;
//             if (waitTime > 0) await Task.Delay(waitTime);
//         
//             if (TimeHelper.IsExitRequested()) return;
//         }
//     }
// }
