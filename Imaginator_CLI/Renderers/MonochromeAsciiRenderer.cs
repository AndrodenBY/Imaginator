using Imaginator.ColorPresets;
using Imaginator.Graphics;
using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Renderers;

public class MonochromeAsciiRenderer : IAsciiRenderer
{
    private readonly (byte R, byte G, byte B)[] _tintCache = new (byte, byte, byte)[256];

    public MonochromeAsciiRenderer(ColorPreset preset)
    {
        for (int i = 0; i < 256; i++)
        {
            double factor = i / 255.0;
            _tintCache[i] = (
                (byte)(preset.R * factor),
                (byte)(preset.G * factor),
                (byte)(preset.B * factor)
            );
        }
    }

    public int WriteColor(ref readonly AsciiPixel pixel, Span<byte> destination)
    {
        var (r, g, b) = _tintCache[pixel.Brightness];
        return AnsiColor.WriteRgb(destination, r, g, b);
    }

    public char GetSymbol(ref readonly AsciiPixel pixel) => pixel.Symbol;
}
