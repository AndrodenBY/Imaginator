namespace Imaginator.Constants;

public static class TerminalConstants
{
    public const int Padding = 1;
    public const int DefaultWidth = 80;
    public const int DefaultHeight = 40;
    public const int DefaultBufferSize = 4096;
    public const int ResizeSettleMilliseconds = 150;

    // Caps how many frames a single catch-up event is allowed to skip. A rare
    // one-time hiccup (a GC pause, a scheduling blip, terminal I/O jitter -
    // the kind of thing every long-running process sees occasionally) makes
    // one frame look "overdue" by however long the hiccup lasted. Skipping
    // *all* of that overdue time in one shot can jump many frames of an
    // animation at once, which reads as a visible stutter/jump rather than
    // smooth playback. Capping it means a hiccup costs at most a few frames
    // of skip, absorbed gradually instead of all at once.
    public const int MaxCatchUpFramesPerTick = 2;
}
