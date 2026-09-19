using System.Buffers;
using Imaginator.Constants;
using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Graphics;

public class FastTerminalWriter : IDisposable
{
    private readonly Stream _stdout;
    private readonly BufferedStream _fastStream;
    private readonly bool _ownsStdout;
    private AsciiFrame? _lastFrame;

    // Rented once and reused across frames instead of rent+return on every
    // WriteDelta call: dimensions almost never change mid-playback, so after
    // the first frame this is just a field read with no ArrayPool bookkeeping
    // on the per-frame hot path. Only grows (rent bigger, return the old one)
    // when a larger frame actually needs it - e.g. after a resize.
    private byte[]? _scratchBuffer;

    public FastTerminalWriter() : this(Console.OpenStandardOutput(), ownsStream: true)
    {
    }

    // Lets callers - including tests/benchmarks - target an arbitrary stream
    // instead of the real console, so the escape-code generation cost can be
    // measured in isolation from console/pty write+flush syscalls.
    public FastTerminalWriter(Stream stdout, bool ownsStream)
    {
        _stdout = stdout;
        _ownsStdout = ownsStream;
        _fastStream = new BufferedStream(_stdout, 1024 * 64);
    }

    public void WriteDelta(AsciiFrame currentFrame, IAsciiRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);

        int width = currentFrame.Width;
        int height = currentFrame.Height;

        int maxEstimatedBytes = width * height * RenderSettings.MaxCharsPerPixel;

        if (_scratchBuffer == null || _scratchBuffer.Length < maxEstimatedBytes)
        {
            if (_scratchBuffer != null)
            {
                ArrayPool<byte>.Shared.Return(_scratchBuffer);
            }

            _scratchBuffer = ArrayPool<byte>.Shared.Rent(maxEstimatedBytes);
        }

        byte[] rentBuffer = _scratchBuffer;
        int bytesWritten = 0;

        bool frameDimensionsMatch = _lastFrame.HasValue
            && _lastFrame.Value.Width == width
            && _lastFrame.Value.Height == height;

        // Unwrapped once outside the loop: repeatedly dereferencing the
        // Nullable<AsciiFrame> per-pixel would copy the struct every time.
        var lastFrame = frameDimensionsMatch ? _lastFrame!.Value : default;

        for (int y = 0; y < height; y++)
        {
            // Only issue a fresh cursor-move when we're about to write a pixel
            // that isn't immediately right after the last one we wrote: a run
            // of consecutive changed cells shares one cursor move, because the
            // terminal already advances the cursor by itself after each
            // printed character. Without this, a full-frame redraw sends one
            // absolute cursor move PER CELL - for a typical terminal-sized
            // frame that's thousands of extra escape sequences for the
            // terminal to parse, which is what was making playback crawl.
            bool cursorNeedsMove = true;

            for (int x = 0; x < width; x++)
            {
                ref readonly var currentPixel = ref currentFrame[x, y];

                if (frameDimensionsMatch)
                {
                    ref readonly var oldPixel = ref lastFrame[x, y];

                    if (currentPixel.Symbol == oldPixel.Symbol && currentPixel.ColorsMatch(in oldPixel))
                    {
                        cursorNeedsMove = true;
                        continue;
                    }
                }

                if (cursorNeedsMove)
                {
                    bytesWritten += AnsiColor.WriteCursorMove(rentBuffer.AsSpan(bytesWritten), x, y);
                    cursorNeedsMove = false;
                }

                bytesWritten += renderer.WriteColor(in currentPixel, rentBuffer.AsSpan(bytesWritten));

                rentBuffer[bytesWritten++] = (byte)currentPixel.Symbol;
            }
        }

        if (bytesWritten > 0)
        {
            _fastStream.Write(rentBuffer, 0, bytesWritten);
            _fastStream.Flush();
        }

        _lastFrame = currentFrame;
    }

    public void ClearCache() => _lastFrame = null;

    public void Dispose()
    {
        _fastStream.Dispose();
        if (_ownsStdout)
        {
            _stdout.Dispose();
        }

        if (_scratchBuffer != null)
        {
            ArrayPool<byte>.Shared.Return(_scratchBuffer);
            _scratchBuffer = null;
        }

        GC.SuppressFinalize(this);
    }
}
