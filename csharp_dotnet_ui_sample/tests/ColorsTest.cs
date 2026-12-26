using System.Xml.Linq;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks the colours of the themes. A colour that only one theme has would be missing in the other one, and the
/// application would not report it.
/// </summary>
public class ColorsTest
{
    private static readonly XName Key = XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");

    [Fact]
    public void BothThemesHaveTheSameColors()
    {
        Dictionary<string, List<string>> themes = XDocument.Load("Colors.axaml")
            .Descendants()
            .Where(element => element.Attribute(Key)?.Value is "Light" or "Dark")
            .ToDictionary(
                theme => theme.Attribute(Key)!.Value,
                theme => theme.Elements().Select(color => color.Attribute(Key)!.Value).Order().ToList());

        Assert.NotEmpty(themes["Light"]);
        Assert.Equal(themes["Light"], themes["Dark"]);
    }
}
