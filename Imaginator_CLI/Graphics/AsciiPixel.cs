namespace Imaginator.Graphics;

public readonly record struct AsciiPixel(byte Red, byte Green, byte Blue, byte Brightness, char Symbol)
{
    public bool ColorsMatch(in AsciiPixel other)
    {
        return Red == other.Red && Green == other.Green && Blue == other.Blue;
    }
}
