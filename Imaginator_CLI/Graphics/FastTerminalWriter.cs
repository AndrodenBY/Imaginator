using System.Buffers;
using System.Buffers.Text;

namespace Imaginator.Graphics;

public static class FastTerminalWriter
{
    private static readonly Stream Stdout = Console.OpenStandardOutput();
    private static readonly BufferedStream FastStream = new(Stdout, 1024 * 64);
    private static AsciiPixel[,]? _lastFrame;
    private static readonly byte[] AnsiPrefix = "\x1b["u8.ToArray();
    private static readonly byte[] AnsiSemicolon = ";"u8.ToArray();
    private static readonly byte[] AnsiCursorSuffix = "H"u8.ToArray();
    private static readonly byte[] AnsiRgbPrefix = "\x1b[38;2;"u8.ToArray();
    private static readonly byte[] AnsiRgbSuffix = "m"u8.ToArray();
        
    public static void WriteDelta(AsciiPixel[,] currentFrame)
    {
        ArgumentNullException.ThrowIfNull(currentFrame);
        
        int width = currentFrame.GetLength(0);
        int height = currentFrame.GetLength(1);
        
        int maxEstimatedBytes = width * height * 45;
        byte[] rentBuffer = ArrayPool<byte>.Shared.Rent(maxEstimatedBytes);
        
        int bytesWritten = 0;
        
        try
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    ref readonly var currentPixel = ref currentFrame[x, y];
                    
                    bool frameDimensionsMatch = _lastFrame != null
                        && _lastFrame.GetLength(0) == width
                        && _lastFrame.GetLength(1) == height;

                    if (frameDimensionsMatch)
                    {
                        ref readonly var oldPixel = ref _lastFrame![x, y];
                        
                        if (currentPixel.Symbol == oldPixel.Symbol && currentPixel.ColorsMatch(in oldPixel))
                        {
                            continue;
                        }
                    }
                    
                    bytesWritten += WriteCursorMove(rentBuffer, x, y);
                    bytesWritten += WriteRgb(rentBuffer.AsSpan(bytesWritten), currentPixel.Red, currentPixel.Green, currentPixel.Blue);
                        
                    rentBuffer[bytesWritten++] = (byte)currentPixel.Symbol;
                }
            }
            if (bytesWritten > 0)
            {
                FastStream.Write(rentBuffer, 0, bytesWritten);
                FastStream.Flush();
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rentBuffer);
        }
        
        _lastFrame = currentFrame;
    }

    public static void ClearCache() => _lastFrame = null;

    private static int WriteBytes(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        source.CopyTo(destination);
        return source.Length;
    }

    private static int WriteInt32Utf8(Span<byte> destination, int value)
    {
        return Utf8Formatter.TryFormat(value, destination, out int bytesWritten)
            ? bytesWritten
            : 0;
    }

    private static int WriteCursorMove(Span<byte> buffer, int x, int y)
    {
        var written = 0;
        
        written += WriteBytes(buffer[written..], AnsiPrefix);
        written += WriteInt32Utf8(buffer[written..], y + 1);
        written += WriteBytes(buffer[written..], AnsiSemicolon);
        written += WriteInt32Utf8(buffer[written..], x + 1);
        written += WriteBytes(buffer[written..], AnsiCursorSuffix);

        return written;
    }

    private static int WriteRgb(Span<byte> buffer, byte r, byte g, byte b)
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
