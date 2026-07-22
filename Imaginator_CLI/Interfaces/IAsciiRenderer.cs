using System.Text;
using Imaginator.Graphics;
using Imaginator.Helpers;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Interfaces;

public interface IAsciiRenderer
{
    int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination);
    char GetSymbol(ref readonly AsciiPixel pixel);
}
