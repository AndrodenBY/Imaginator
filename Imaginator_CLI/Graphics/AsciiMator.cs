using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Imaginator.Helpers;

namespace Imaginator.Graphics;

public static class AsciiMator
{
    public static List<AsciiFrame> PreComputeFrames(Image<Rgba32> loadedImage, int targetWidth, int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(loadedImage);

        var frameCount = loadedImage.Frames.Count;
        var processedFrames = new AsciiFrame[frameCount];

        // Every frame's clone+resize+map is independent of every other frame,
        // so they're fanned out across cores instead of walked one at a time.
        // Each iteration still clones and resizes only its own frame (not the
        // whole animation up front) so peak memory stays bounded to about
        // "degree of parallelism" full-size frames in flight, not all of them -
        // this is what used to make opening (or resizing) a large gif stall.
        Parallel.For(0, frameCount, i =>
        {
            using var frameImage = loadedImage.Frames.CloneFrame(i);
            frameImage.Mutate(x => x.Resize(targetWidth, targetHeight));

            var pixelGrid = new AsciiFrame(targetWidth, targetHeight);

            frameImage.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    AnsiColorMapper.MapAsciiRow(accessor.GetRowSpan(y), pixelGrid.GetRowSpan(y));
                }
            });

            // Each thread only ever writes its own slot, so no locking is
            // needed to keep frame order intact.
            processedFrames[i] = pixelGrid;
        });

        return [..processedFrames];
    }
}

