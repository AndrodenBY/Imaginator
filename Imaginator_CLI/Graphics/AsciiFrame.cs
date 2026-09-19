namespace Imaginator.Graphics;

/// <summary>
/// One precomputed animation frame: a <paramref name="width"/> x <paramref name="height"/>
/// grid of <see cref="AsciiPixel"/>, backed by a single flattened, row-major array.
/// </summary>
/// <remarks>
/// A true <c>AsciiPixel[,]</c> rectangular array carries extra rank-checking
/// overhead on every element access compared to a 1D array with manual index
/// math, and - unlike a 1D array - a row of it can't be exposed as a
/// contiguous <see cref="Span{T}"/>. Flattening to <c>Width * Height</c> with
/// <c>y * Width + x</c> indexing avoids the former and enables the latter
/// (see <see cref="GetRowSpan"/>), which the row-batched, SIMD-friendly
/// brightness mapping in <see cref="Helpers.AnsiColorMapper"/> relies on.
/// </remarks>
public readonly struct AsciiFrame
{
    private readonly AsciiPixel[] _pixels;

    public int Width { get; }
    public int Height { get; }

    public AsciiFrame(int width, int height)
    {
        Width = width;
        Height = height;
        _pixels = new AsciiPixel[width * height];
    }

    public ref AsciiPixel this[int x, int y] => ref _pixels[y * Width + x];

    /// <summary>A contiguous, writable view over row <paramref name="y"/>.</summary>
    public Span<AsciiPixel> GetRowSpan(int y) => _pixels.AsSpan(y * Width, Width);
}
