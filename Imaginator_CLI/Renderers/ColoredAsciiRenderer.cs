using Imaginator.Graphics;
using Imaginator.Interfaces;

namespace Imaginator.Renderers;

public class ColoredAsciiRenderer : IAsciiRenderer
{
    public int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination) => 0;

    public char GetSymbol(ref readonly AsciiPixel pixel) => pixel.Symbol;
}
