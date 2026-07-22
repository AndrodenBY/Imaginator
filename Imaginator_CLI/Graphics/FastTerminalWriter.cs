using System.Buffers;
using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Graphics;

public class FastTerminalWriter : IDisposable
{
    private readonly Stream _stdout;
    private readonly BufferedStream _fastStream;
    private AsciiPixel[,]? _lastFrame;

    public FastTerminalWriter()
    {
        _stdout = Console.OpenStandardOutput();
        _fastStream = new BufferedStream(_stdout, 1024 * 64);
    }
        
    public void WriteDelta(AsciiPixel[,] currentFrame, IAsciiRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(currentFrame);
        ArgumentNullException.ThrowIfNull(renderer);
        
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
                    
                    bytesWritten += AnsiColor.WriteCursorMove(rentBuffer, x, y);
                    bytesWritten += renderer.WriteColor(in currentPixel, rentBuffer.AsSpan(bytesWritten));
                        
                    rentBuffer[bytesWritten++] = (byte)currentPixel.Symbol;
                }
            }
            if (bytesWritten > 0)
            {
                _fastStream.Write(rentBuffer, 0, bytesWritten);
                _fastStream.Flush();
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rentBuffer);
        }
        
        _lastFrame = currentFrame;
    }

    public void ClearCache() => _lastFrame = null;
    
    public void Dispose()
    {
        _fastStream.Dispose();
        _stdout.Dispose();
        
        GC.SuppressFinalize(this);
    }
}
