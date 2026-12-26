using System.Text.RegularExpressions;

namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// The address of a reader, such as tcp://192.168.1.110, usb://com7 or ser://com7.
/// </summary>
public sealed partial record ReaderAddress
{
    /// <summary>The scheme of a network reader.</summary>
    public const string Tcp = "tcp";
    /// <summary>The scheme of a reader on USB, which also has a serial port.</summary>
    public const string Usb = "usb";
    /// <summary>The scheme of a serial port. NurApi does not know if there is a reader.</summary>
    public const string Serial = "ser";

    private ReaderAddress(Uri uri)
    {
        Uri = uri;
        Text = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }

    /// <summary>
    /// The address for NurApi. It can have settings after a question mark, such as the speed of a serial port.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    /// The address for the user. It does not have the settings.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Reads an address that a user has typed. The name of a port, such as COM7 or /dev/ttyACM0, is enough.
    /// </summary>
    /// <exception cref="FormatException">The address is not valid. The message is for the user.</exception>
    public static ReaderAddress Parse(string input)
    {
        string text = input.Trim();
        if (PortName().IsMatch(text))
        {
            text = $"{Serial}://{text}";
        }
        if (Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) && FromUri(uri) is { } address)
        {
            return address;
        }
        throw new FormatException(
            "Not a reader address. Use a form such as tcp://192.168.1.110, tcp://192.168.1.110:4333 or COM7.");
    }

    /// <summary>
    /// Returns null if the URI does not name a reader, or if this application does not support its kind.
    /// </summary>
    public static ReaderAddress? FromUri(Uri uri)
    {
        bool valid = uri.Scheme switch
        {
            Tcp => uri.Host != "" && uri.Port != 0,
            // The port is the host on Windows (usb://com7) and the path on Linux (usb:///dev/ttyACM0).
            Usb or Serial => uri.Host != "" || uri.AbsolutePath.Length > 1,
            _ => false
        };
        return valid ? new ReaderAddress(uri) : null;
    }

    [GeneratedRegex(@"^(com\d+|/dev/\S+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PortName();
}
