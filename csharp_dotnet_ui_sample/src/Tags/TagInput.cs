using System.Globalization;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Reads the values for a tag that a user types. The messages of the exceptions are for the user.
/// </summary>
public static class TagInput
{
    private const int DigitsPerWord = 4;
    private const int MaxEpcDigits = NurApi.MAX_EPC_LENGTH * 2;

    /// <summary>
    /// Reads a password of 32 bits: a decimal number, or a hexadecimal one that starts with 0x. An empty text is 0,
    /// which means no password.
    /// </summary>
    /// <exception cref="FormatException">It is not a password.</exception>
    public static uint ParsePassword(string text)
    {
        string trimmed = text.Trim();
        if (trimmed == "")
        {
            return 0;
        }
        bool isHex = trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        // The message does not repeat the text, because it is a secret.
        return uint.TryParse(isHex ? trimmed[2..] : trimmed, isHex ? NumberStyles.AllowHexSpecifier : NumberStyles.None,
            CultureInfo.InvariantCulture, out uint password)
            ? password
            : throw new FormatException("A password must be a number such as 1234 or 0x12AB34CD.");
    }

    /// <summary>
    /// Reads a password that a tag will get. An empty text is refused, so that nobody removes a password by accident.
    /// </summary>
    /// <exception cref="FormatException">It is not a password.</exception>
    public static uint ParseNewPassword(string text)
    {
        return string.IsNullOrWhiteSpace(text)
            ? throw new FormatException("Enter the new password. To remove the password, enter 0.")
            : ParsePassword(text);
    }

    /// <summary>
    /// Reads the password to kill a tag with. Zero is refused, because a tag with this kill password cannot be killed.
    /// </summary>
    /// <exception cref="FormatException">It is not a password for killing.</exception>
    public static uint ParseKillPassword(string text)
    {
        uint password = ParsePassword(text);
        return password != 0
            ? password
            : throw new FormatException("Enter the kill password of the tag. A tag whose kill password is zero cannot be"
                + " killed, so set one first.");
    }

    /// <summary>
    /// Reads an EPC. It must be whole words of 2 bytes, and spaces are allowed.
    /// </summary>
    /// <exception cref="FormatException">It is not an EPC.</exception>
    public static byte[] ParseEpc(string text)
    {
        string digits = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        if (digits.Length is 0 or > MaxEpcDigits || digits.Length % DigitsPerWord != 0
            || !digits.All(char.IsAsciiHexDigit))
        {
            throw new FormatException($"An EPC must have 4, 8, 12 and so on up to {MaxEpcDigits} hexadecimal digits."
                + $" This one has {digits.Length} characters.");
        }
        return Convert.FromHexString(digits);
    }
}
