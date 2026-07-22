using System.Buffers.Text;
using System.Text;
using Imaginator.ColorPresets;
using Imaginator.Constants;
using Imaginator.Enums;
using Imaginator.Interfaces;
using Imaginator.Renderers;

namespace Imaginator.Helpers;

public static class AnsiColor
{
    private static readonly byte[] AnsiPrefix = "\x1b["u8.ToArray();
    private static readonly byte[] AnsiSemicolon = ";"u8.ToArray();
    private static readonly byte[] AnsiCursorSuffix = "H"u8.ToArray();
    private static readonly byte[] AnsiRgbPrefix = "\x1b[38;2;"u8.ToArray();
    private static readonly byte[] AnsiRgbSuffix = "m"u8.ToArray();

    public static IAsciiRenderer GetRenderer(RenderMode mode) => mode switch
    {
        RenderMode.Colored => new ColoredAsciiRenderer(),
        RenderMode.RedOnly => new MonochromeAsciiRenderer(MonochromePresets.RedOnly),
        RenderMode.GreenOnly => new MonochromeAsciiRenderer(MonochromePresets.FalloutGreen),
        RenderMode.BlueOnly => new MonochromeAsciiRenderer(MonochromePresets.BlueOnly),
        _ => new PlainAsciiRenderer()
    };
    
    
    public static int WriteBytes(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        source.CopyTo(destination);
        return source.Length;
    }

    public static int WriteInt32Utf8(Span<byte> destination, int value)
    {
        return Utf8Formatter.TryFormat(value, destination, out int bytesWritten)
            ? bytesWritten
            : 0;
    }

    public static int WriteCursorMove(Span<byte> buffer, int x, int y)
    {
        var written = 0;
        
        written += WriteBytes(buffer[written..], AnsiPrefix);
        written += WriteInt32Utf8(buffer[written..], y + 1);
        written += WriteBytes(buffer[written..], AnsiSemicolon);
        written += WriteInt32Utf8(buffer[written..], x + 1);
        written += WriteBytes(buffer[written..], AnsiCursorSuffix);

        return written;
    }

    public static int WriteRgb(Span<byte> buffer, byte r, byte g, byte b)
    {
        var written = 0;

        written += WriteBytes(buffer[written..], AnsiRgbPrefix);
        written += WriteInt32Utf8(buffer[written..], r);
        written += WriteBytes(buffer[written..], AnsiSemicolon);
        written += WriteInt32Utf8(buffer[written..], g);
        written += WriteBytes(buffer[written..], AnsiSemicolon);
        written += WriteInt32Utf8(buffer[written..], b);
        written += WriteBytes(buffer[written..], AnsiRgbSuffix);

        return written;
    }
}
