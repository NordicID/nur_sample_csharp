using System.Buffers.Binary;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// The part of the reserved memory bank that has the passwords. Each one is 2 words: the kill password is in words 0 and
/// 1, and the access password in words 2 and 3.
/// </summary>
/// <remarks>
/// This is not a record, because the text of a record has all its values, and passwords must not get into a log.
/// </remarks>
public sealed class ReservedBank(byte[] content)
{
    public const int Bank = NurApi.BANK_PASSWD;
    public const int Bytes = 2 * PasswordBytes;
    public const int PasswordBytes = 4;
    public const int PasswordWords = PasswordBytes / WordRange.WordBytes;

    public uint this[TagPassword password] =>
        BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(AddressOf(password) * WordRange.WordBytes));

    /// <summary>
    /// The first word of a password.
    /// </summary>
    public static int AddressOf(TagPassword password)
    {
        return password == TagPassword.Kill ? 0 : PasswordWords;
    }

    /// <summary>
    /// One of the 2 words of a password.
    /// </summary>
    public static byte[] WordOf(uint password, int word)
    {
        var bytes = new byte[PasswordBytes];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, password);
        return bytes[(word * WordRange.WordBytes)..((word + 1) * WordRange.WordBytes)];
    }

    public bool Has(int address, byte[] word)
    {
        return content.AsSpan(address * WordRange.WordBytes, word.Length).SequenceEqual(word);
    }

    /// <summary>
    /// The same bank with another word.
    /// </summary>
    public ReservedBank With(int address, byte[] word)
    {
        byte[] changed = [.. content];
        word.CopyTo(changed, address * WordRange.WordBytes);
        return new ReservedBank(changed);
    }
}
