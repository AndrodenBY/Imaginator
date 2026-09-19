namespace Imaginator.Constants;

public static class RenderSettings
{
    private const int SymbolLength = 1;
    public const int MaxByteValue = 255;
    public const int MaxAsciiWidth = 100;
    public const double RedWeight = 0.299;
    public const int LineOverhead = 4 + 2;
    public const double BlueWeight = 0.114;
    public const double GreenWeight = 0.587;
    public const double FontAspectRatio = 2.1;
    public const int BufferServicePadding = 64;
    public const int PlainPixelStringLength = 1;
    public const int ColorPixelStringLength = 20;
    public const string AsciiSymbols = " .:-=+*#%@";
    private const int MaxAnsiColorCodeLength = 7 + 11 + 1;   // "\x1b[38;2;" + "rrr;ggg;bbb" + "m"
    private const int MaxCursorMoveLength = 2 + 5 + 1 + 5 + 1; // "\x1b[" + row(<=5 digits) + ";" + col(<=5 digits) + "H"

    // Worst case per changed cell: FastTerminalWriter.WriteDelta only emits a
    // cursor move when the previous cell wasn't adjacent, but an adversarial
    // diff (e.g. every other cell changed) can still need one before nearly
    // every pixel, so the buffer it rents has to budget for that, not just
    // the color code + glyph.
    public const int MaxCharsPerPixel = MaxCursorMoveLength + MaxAnsiColorCodeLength + SymbolLength;
}
//public const string AsciiSymbols = " .:-=+*#%@$&WM8";
//public const string AsciiSymbols = " .,:;i1tfLCOG08@#";
