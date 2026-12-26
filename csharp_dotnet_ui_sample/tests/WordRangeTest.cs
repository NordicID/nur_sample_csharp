using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks which words are written after a change.
/// </summary>
public class WordRangeTest
{
    [Theory]
    [InlineData("000000000000", "000000000000", "")]
    [InlineData("000000000000", "010000000000", "word 0")]
    [InlineData("000000000000", "000000000001", "word 2")]
    [InlineData("000000000000", "000100000001", "word 0, word 2")]
    [InlineData("000000000000", "111111111111", "words 0 to 1, word 2")] // at most 2 words together
    public void FindsTheChangedWords(string before, string after, string expected)
    {
        IReadOnlyList<WordRange> changes =
            WordRange.Changes(Convert.FromHexString(before), Convert.FromHexString(after), 2);

        Assert.Equal(expected, string.Join(", ", changes));
    }

    [Fact]
    public void TakesItsPartOfTheBank()
    {
        Assert.Equal([3, 4, 5, 6], new WordRange(1, 2).Of([1, 2, 3, 4, 5, 6, 7, 8]));
    }
}
