using System.Buffers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Imaginator.Constants;
using Imaginator.Enums;
using Imaginator.Helpers;
using Imaginator.Interfaces;

namespace Imaginator.Graphics;

public static class AsciiMator
{
    public static List<AsciiPixel[,]> PreComputeFrames(Image<Rgba32> loadedImage, RenderMode mode)
    {
        ArgumentNullException.ThrowIfNull(loadedImage);

        using var clonedImage = loadedImage.Clone();
        
        var (width, height) = RenderSizing.GetRenderSize(clonedImage.Width, clonedImage.Height);
        
        clonedImage.Mutate(x => x.Resize(width, height));

        var processedFrames = new List<AsciiPixel[,]>();

        foreach (var frame in clonedImage.Frames)
        {
            var pixelGrid = new AsciiPixel[width, height];
            
            frame.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (var x = 0; x < row.Length; x++)
                    {
                        ref readonly var pixel = ref row[x];
                        var data = AnsiColorMapper.MapAscii(pixel);
                        pixelGrid[x, y] = new AsciiPixel(pixel.R, pixel.G, pixel.B, data.Symbol);
                    }
                }
            });
            processedFrames.Add(pixelGrid);
        }
        return processedFrames;
    }
    
    public static string BuildFrame(Image<Rgba32> frame, IAsciiRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(frame);
        
        using var clonedFrame = frame.Clone();
        
        var (width, height) = RenderSizing.GetRenderSize(clonedFrame.Width, clonedFrame.Height);
        clonedFrame.Mutate(x => x.Resize(width, height));
        
        var pixelPayloadSize = width * height * RenderSettings.MaxCharsPerPixel;
        var lineFormattingSize = height * RenderSettings.LineOverhead;
        
        var bufferSize = pixelPayloadSize + lineFormattingSize;
        char[] buffer = ArrayPool<char>.Shared.Rent(bufferSize);

        try
        {
            var contentLength = RenderImageToBuffer(clonedFrame, renderer, buffer);
            return new string(buffer, 0, contentLength);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }
    
    private static int RenderImageToBuffer(Image<Rgba32> frame, IAsciiRenderer renderer, char[] buffer)
    {
        var position = 0;
        Rgba32 lastColor = default;

        frame.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var rowSpan = accessor.GetRowSpan(y);
                
                position = RenderRow(rowSpan, renderer, buffer, position, ref lastColor);
                position += RenderBuffer.AddStringToBuffer(AnsiConstants.ResetColor, buffer, position);
                position += RenderBuffer.AddStringToBuffer(AnsiConstants.FrameLineEnd, buffer, position);
            }
        });

        return position;
    }
    
    private static int RenderRow(Span<Rgba32> row, IAsciiRenderer renderer, char[] buffer, int position, ref Rgba32 lastColor)
    {
        bool isFirstInLine = true;

        foreach (ref readonly var pixel in row)
        {
            var asciiData = AnsiColorMapper.MapAscii(pixel);
            
            if (isFirstInLine || !pixel.Equals(lastColor))
            {
                position += renderer.WriteColor(pixel, asciiData, buffer, position);
                lastColor = pixel;
                isFirstInLine = false;
            }

            buffer[position++] = renderer.GetSymbol(asciiData);
        }

        return position;
    }
}

