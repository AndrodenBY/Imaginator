using Imaginator.Graphics;
using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Renderers;

public class ColoredAsciiRenderer : IAsciiRenderer
{
    public int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination) => 
        AnsiColor.WriteRgb(destination, pixel.Red, pixel.Green, pixel.Blue);
}
