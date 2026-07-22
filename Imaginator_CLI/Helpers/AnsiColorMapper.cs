using Imaginator.Constants;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Helpers;

public static class AnsiColorMapper
{
    private static readonly char[] SymbolFromBrightness = new char[256];

    static AnsiColorMapper()
    {
        var maxIndex= RenderSettings.AsciiSymbols.Length - MediaSettings.IndexOffset;

        for (int i = 0; i < 256; i++)
        {
            var index = i * maxIndex / RenderSettings.MaxByteValue;
            index = Math.Clamp(index, 0, maxIndex);
            SymbolFromBrightness[i] = RenderSettings.AsciiSymbols[index];
        }
    }

    public static AsciiData MapAscii(Rgba32 pixel)
    {
        var brightness = GetBrightness(pixel);
    
        return new AsciiData(SymbolFromBrightness[brightness], brightness);
    }
    
    private static byte GetBrightness(Rgba32 pixel)
    {
        var brightness = pixel.R * RenderSettings.RedWeight + 
                         pixel.G * RenderSettings.GreenWeight + 
                         pixel.B * RenderSettings.BlueWeight;

        return (byte)Math.Clamp(brightness, 0, RenderSettings.MaxByteValue);
    }
}
