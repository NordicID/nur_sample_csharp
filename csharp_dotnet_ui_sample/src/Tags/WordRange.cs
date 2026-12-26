namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// A part of a memory bank. Tags read and write whole words of 2 bytes.
/// </summary>
/// <param name="Address">The first word.</param>
/// <param name="Words">The number of words.</param>
public sealed record WordRange(int Address, int Words)
{
    public const int WordBytes = 2;
    public const int WordDigits = 2 * WordBytes;

    /// <summary>
    /// Finds the words that are different, as ranges of at most <paramref name="maxWords"/>. Both contents have the
    /// same length.
    /// </summary>
    public static IReadOnlyList<WordRange> Changes(byte[] before, byte[] after, int maxWords)
    {
        var ranges = new List<WordRange>();
        for (int word = 0; word < after.Length / WordBytes; word++)
        {
            var single = new WordRange(word, 1);
            if (single.Of(before).SequenceEqual(single.Of(after)))
            {
                continue;
            }
            if (ranges.Count > 0 && ranges[^1] is var last && last.Address + last.Words == word && last.Words < maxWords)
            {
                ranges[^1] = last with { Words = last.Words + 1 };
            }
            else
            {
                ranges.Add(single);
            }
        }
        return ranges;
    }

    /// <summary>
    /// Takes this part out of the content of the whole bank.
    /// </summary>
    public byte[] Of(byte[] bank)
    {
        return bank[(Address * WordBytes)..((Address + Words) * WordBytes)];
    }

    /// <summary>
    /// The words as a text for the user.
    /// </summary>
    public override string ToString()
    {
        return Words == 1 ? $"word {Address}" : $"words {Address} to {Address + Words - 1}";
    }
}
