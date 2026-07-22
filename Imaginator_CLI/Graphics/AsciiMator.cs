using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Imaginator.Helpers;

namespace Imaginator.Graphics;

public static class AsciiMator
{
    public static List<AsciiPixel[,]> PreComputeFrames(Image<Rgba32> loadedImage, int targetWidth, int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(loadedImage);

        using var clonedImage = loadedImage.Clone();
        
        clonedImage.Mutate(x => x.Resize(targetWidth, targetHeight));

        var processedFrames = new List<AsciiPixel[,]>();

        foreach (var frame in clonedImage.Frames)
        {
            var pixelGrid = new AsciiPixel[targetWidth, targetHeight];
            
            frame.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (var x = 0; x < row.Length; x++)
                    {
                        ref readonly var pixel = ref row[x];
                        var data = AnsiColorMapper.MapAscii(pixel);
                        pixelGrid[x, y] = new AsciiPixel(pixel.R, pixel.G, pixel.B, data.Brightness, data.Symbol);
                    }
                }
            });
            processedFrames.Add(pixelGrid);
        }
        return processedFrames;
    }
}

