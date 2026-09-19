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

        // The very first precompute of a large gif can still take a visible
        // moment even parallelized - unlike a mid-playback resize (handled by
        // the background recompute below), there's no previous frame on
        // screen yet to keep showing, so a status line stands in for "please
        // wait" instead of leaving the terminal blank while it works. The
        // PrepareCanvas write right after clears it before the first draw.
        Console.Write($"Rendering {loadedImage.Frames.Count} frame(s)...");
        var frames = AsciiMator.PreComputeFrames(loadedImage, width, height);
        var delays = loadedImage.Frames.Select(TimeHelper.GetDelay).ToList();

        // JIT-warms WriteDelta's exact code path (cursor-move/color formatting,
        // scratch-buffer rent) against a throwaway sink before the timed loop
        // below starts. .NET's tiered JIT runs a method's first several calls
        // on a quick, unoptimized tier before recompiling it to the fast one -
        // without this warm-up those calls land on the first real frames,
        // which (together with the catch-up logic further down reacting to
        // that one-time slowness) is what made playback visibly speed up
        // partway in instead of holding the file's actual frame rate from
        // the start.
        using (var warmupWriter = new FastTerminalWriter(Stream.Null, ownsStream: false))
        {
            warmupWriter.WriteDelta(frames[0], renderer);
        }

        Console.Write(AnsiConstants.PrepareCanvas);

        using var terminalWriter = new FastTerminalWriter();

        int startWidth = Console.WindowWidth;
        int startHeight = Console.WindowHeight;

        // Tracks the size we've *observed* on the last tick, separate from the
        // size we've actually rendered at (startWidth/startHeight). A resize is
        // only committed - re-cloning and re-rendering every frame - once the
        // console has stopped changing size for a short grace period. Without
        // this, dragging a window edge fires a full recompute on every single
        // tick for as long as the drag lasts, which is what caused the freeze.
        int pendingWidth = startWidth;
        int pendingHeight = startHeight;
        var resizeStopwatch = Stopwatch.StartNew();

        // A settled resize used to recompute frames inline, blocking this
        // whole loop - including the exit-key check - for as long as the
        // recompute took. Instead it's kicked off on a background task, and
        // the *old* frame set keeps playing at its old size until the new one
        // is ready, so a big gif never freezes playback or input while it's
        // being re-rendered.
        Task<List<AsciiFrame>>? pendingRecompute = null;
        int pendingRecomputeWidth = startWidth;
        int pendingRecomputeHeight = startHeight;

        // Reused (via Restart()) for every frame's WriteDelta timing instead
        // of Stopwatch.StartNew() allocating a fresh instance each time -
        // one less small per-frame allocation for the GC to collect over
        // what can be a very long-running loop.
        var stopWatch = new Stopwatch();

        while (!TimeHelper.IsExitRequested())
        {
            int iterator = 0;
            int totalFrames = frames.Count;

            while (iterator < totalFrames)
            {
                int currentWidth = Console.WindowWidth;
                int currentHeight = Console.WindowHeight;

                if (currentWidth != pendingWidth || currentHeight != pendingHeight)
                {
                    pendingWidth = currentWidth;
                    pendingHeight = currentHeight;
                    resizeStopwatch.Restart();
                }
                else if ((currentWidth != startWidth || currentHeight != startHeight)
                         && resizeStopwatch.ElapsedMilliseconds >= TerminalConstants.ResizeSettleMilliseconds
                         && pendingRecompute == null)
                {
                    pendingRecomputeWidth = currentWidth;
                    pendingRecomputeHeight = currentHeight;
                    var (targetWidth, targetHeight) = RenderSizing.GetRenderSize(loadedImage.Width, loadedImage.Height);
                    pendingRecompute = Task.Run(() => AsciiMator.PreComputeFrames(loadedImage, targetWidth, targetHeight));
                }

                if (pendingRecompute is { IsCompleted: true })
                {
                    frames = pendingRecompute.Result;
                    pendingRecompute = null;

                    Console.Clear();
                    startWidth = pendingRecomputeWidth;
                    startHeight = pendingRecomputeHeight;
                    terminalWriter.ClearCache();
                    break;
                }

                stopWatch.Restart();
                terminalWriter.WriteDelta(frames[iterator], renderer);
                stopWatch.Stop();

                int elapsedMilliseconds = (int)stopWatch.ElapsedMilliseconds;
                int targetDelayMillisecond = delays[iterator];

                if (elapsedMilliseconds < targetDelayMillisecond)
                {
                    await TimeHelper.WaitPreciselyAsync(targetDelayMillisecond - elapsedMilliseconds);
                    iterator++;
                }
                else
                {
                    int overdueMilliseconds = elapsedMilliseconds - targetDelayMillisecond;
                    iterator++;

                    int framesSkipped = 0;
                    while (iterator < totalFrames && overdueMilliseconds > 0
                           && framesSkipped < TerminalConstants.MaxCatchUpFramesPerTick)
                    {
                        int skippedFrameDelay = delays[iterator];
                        if (overdueMilliseconds >= skippedFrameDelay)
                        {
                            overdueMilliseconds -= skippedFrameDelay;
                            iterator++;
                            framesSkipped++;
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

            // Not written per loop-through: ShowCursor lives inside
            // ResetTerminal, and writing it every time the gif loops back to
            // frame 0 made the cursor reappear and visibly jump to wherever
            // WriteDelta was currently writing, on every loop after the
            // first. It belongs only here, once, when actually exiting.
        }

        Console.Write(AnsiConstants.ResetTerminal);
    }
}
