namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// The bits that a part of the tag memory is compared with, to select some of the tags.
/// </summary>
/// <param name="Bits">The length. It does not need to be whole bytes.</param>
/// <param name="Data">The bits, filled up to whole bytes.</param>
public sealed record HexMask(int Bits, byte[] Data)
{
    private const int BitsPerDigit = 4;

    /// <summary>
    /// The reader compares at most 255 bits, which is 63 whole digits or 31 whole bytes.
    /// </summary>
    private const int MaxBits = 255;
    private const int MaxDigits = MaxBits / BitsPerDigit;

    /// <summary>
    /// Makes a mask of memory content that is known. What does not fit in the mask is left out.
    /// </summary>
    public static HexMask Of(byte[] content)
    {
        byte[] data = content[..Math.Min(content.Length, MaxBits / 8)];
        return new HexMask(data.Length * 8, data);
    }

    /// <summary>
    /// Makes a mask of the hexadecimal digits that a user has typed.
    /// </summary>
    /// <exception cref="FormatException">The digits are not valid. The message is for the user.</exception>
    public static HexMask Parse(string text)
    {
        string digits = text.Trim();
        if (digits.Length is 0 or > MaxDigits || !digits.All(char.IsAsciiHexDigit))
        {
            throw new FormatException($"A mask must have 1 to {MaxDigits} hexadecimal digits.");
        }
        // Bytes need an even number of digits. The reader compares only the bits of the mask itself.
        byte[] data = Convert.FromHexString(digits.Length % 2 == 0 ? digits : digits + "0");
        return new HexMask(digits.Length * BitsPerDigit, data);
    }
}
