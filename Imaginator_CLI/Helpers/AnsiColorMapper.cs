using System.Numerics;
using Imaginator.Constants;
using Imaginator.Graphics;
using SixLabors.ImageSharp.PixelFormats;

namespace Imaginator.Helpers;

public static class AnsiColorMapper
{
    private static readonly char[] SymbolFromBrightness = new char[256];

    // Fixed-point (Q10, i.e. scaled by 1024) versions of the standard
    // ITU-R BT.601 luma weights (0.299 R + 0.587 G + 0.114 B). Integer math
    // instead of a per-pixel double multiply/convert, and - being integers -
    // it's what MapAsciiRow below can run through Vector<int> lanes.
    private const int RedWeightQ10 = 306;   // 0.299 * 1024, rounded
    private const int GreenWeightQ10 = 601; // 0.587 * 1024, rounded
    private const int BlueWeightQ10 = 117;  // 0.114 * 1024, rounded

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

    /// <summary>
    /// Maps a whole row of source pixels straight into the corresponding row
    /// of an <see cref="AsciiFrame"/> in one pass. Runs the brightness
    /// weighted-sum through <see cref="Vector{T}"/> lanes when the hardware
    /// supports it (falls back to the plain scalar loop otherwise), instead
    /// of one scalar multiply-add-clamp per pixel.
    /// </summary>
    public static void MapAsciiRow(ReadOnlySpan<Rgba32> sourceRow, Span<AsciiPixel> destinationRow)
    {
        int length = sourceRow.Length;
        int lanes = Vector<int>.Count;

        if (!Vector.IsHardwareAccelerated || length < lanes)
        {
            for (int x = 0; x < length; x++)
            {
                MapSinglePixel(in sourceRow[x], out destinationRow[x]);
            }
            return;
        }

        Span<int> redLane = stackalloc int[lanes];
        Span<int> greenLane = stackalloc int[lanes];
        Span<int> blueLane = stackalloc int[lanes];

        var redWeight = new Vector<int>(RedWeightQ10);
        var greenWeight = new Vector<int>(GreenWeightQ10);
        var blueWeight = new Vector<int>(BlueWeightQ10);

        int x2 = 0;
        for (; x2 + lanes <= length; x2 += lanes)
        {
            for (int i = 0; i < lanes; i++)
            {
                ref readonly var pixel = ref sourceRow[x2 + i];
                redLane[i] = pixel.R;
                greenLane[i] = pixel.G;
                blueLane[i] = pixel.B;
            }

            var brightnessVector = (new Vector<int>(redLane) * redWeight
                                   + new Vector<int>(greenLane) * greenWeight
                                   + new Vector<int>(blueLane) * blueWeight) >> 10;

            for (int i = 0; i < lanes; i++)
            {
                ref readonly var pixel = ref sourceRow[x2 + i];
                var brightness = (byte)Math.Clamp(brightnessVector[i], 0, RenderSettings.MaxByteValue);
                destinationRow[x2 + i] = new AsciiPixel(pixel.R, pixel.G, pixel.B, brightness, SymbolFromBrightness[brightness]);
            }
        }

        for (; x2 < length; x2++)
        {
            MapSinglePixel(in sourceRow[x2], out destinationRow[x2]);
        }
    }

    private static void MapSinglePixel(in Rgba32 pixel, out AsciiPixel result)
    {
        var brightness = GetBrightness(pixel);
        result = new AsciiPixel(pixel.R, pixel.G, pixel.B, brightness, SymbolFromBrightness[brightness]);
    }

    private static byte GetBrightness(Rgba32 pixel)
    {
        var brightness = (pixel.R * RedWeightQ10 + pixel.G * GreenWeightQ10 + pixel.B * BlueWeightQ10) >> 10;

        return (byte)Math.Clamp(brightness, 0, RenderSettings.MaxByteValue);
    }
}
