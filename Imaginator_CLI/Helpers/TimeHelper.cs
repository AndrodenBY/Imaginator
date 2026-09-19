using System.Diagnostics;
using Imaginator.Constants;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Helpers;

public static class TimeHelper
{
    // How much of the tail end of the wait to spin instead of sleep. Task.Delay
    // rides the OS timer, which can overshoot by several milliseconds (most
    // visibly Windows' ~15ms default timer resolution) - fine for a one-off
    // wait, but enough to make a fast-framerate gif visibly stutter frame to
    // frame. Sleeping for the bulk of the budget and spin-waiting the last
    // couple of milliseconds against a Stopwatch lands much closer to the
    // actual target than leaving the whole wait to the OS timer.
    private const int PrecisionSpinThresholdMilliseconds = 3;

    // Reused across calls instead of Stopwatch.StartNew() allocating a new
    // instance every frame - WaitPreciselyAsync runs once per frame for the
    // life of the animation, so that's otherwise a small object allocated
    // (and later collected) on every single frame, for no reason: Restart()
    // resets the same instance in place. Not thread-safe, but this is only
    // ever called sequentially from the single playback loop.
    private static readonly Stopwatch WaitStopwatch = new();

    public static int GetDelay(ImageFrame<Rgba32> frame)
    {
        var metadata = frame.Metadata.GetGifMetadata();
        return metadata.FrameDelay > 0
            ? metadata.FrameDelay * MediaSettings.GifTickToMilliseconds
            : MediaSettings.DefaultFrameDelay;
    }

    public static bool IsExitRequested()
    {
        if (!Console.KeyAvailable)
            return false;

        var key = Console.ReadKey(intercept: true).Key;
        return key is ConsoleKey.Escape or ConsoleKey.Enter;
    }

    public static async Task WaitPreciselyAsync(int targetDelayMilliseconds)
    {
        if (targetDelayMilliseconds <= 0)
        {
            return;
        }

        WaitStopwatch.Restart();

        int coarseWaitMilliseconds = targetDelayMilliseconds - PrecisionSpinThresholdMilliseconds;
        if (coarseWaitMilliseconds > 0)
        {
            await Task.Delay(coarseWaitMilliseconds);
        }

        while (WaitStopwatch.ElapsedMilliseconds < targetDelayMilliseconds)
        {
            Thread.SpinWait(200);
        }
    }
}
