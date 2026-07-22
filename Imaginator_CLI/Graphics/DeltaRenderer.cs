using System.Text;

namespace Imaginator.Graphics;

public static class DeltaRenderer
{
    private static AsciiPixel[,] _lastFrame;

    public static void RenderDelta(AsciiPixel[,] currentFrame, int width, int height)
    {
        var output = new StringBuilder();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var cur = currentFrame[x, y];
                var old = _lastFrame?[x, y];

                // Only update if something changed
                if (old == null || !cur.Equals(old))
                {
                    // ANSI: Move cursor to (y+1, x+1) - 1-based indexing
                    output.Append($"\x1b[{y + 1};{x + 1}H"); 
                    output.Append(cur.AnsiColor);
                    output.Append(cur.Symbol);
                }
            }
        }

        Console.Write(output.ToString());
        _lastFrame = currentFrame; // Cache for next frame
    }
}
