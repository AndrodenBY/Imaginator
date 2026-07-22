using Imaginator.Graphics;

namespace Imaginator.Interfaces;

public interface IAsciiRenderer
{
    int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination);
}
