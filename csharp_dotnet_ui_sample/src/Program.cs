using Avalonia;

namespace csharp_dotnet_ui_sample;

/// <summary>
/// Starts the application.
/// </summary>
internal static class Program
{
    // Windows needs a single-threaded apartment for the clipboard and for dragging.
    [STAThread]
    public static void Main(string[] args)
    {
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Configures Avalonia. The previewer of the development environments also calls this, by its name.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
