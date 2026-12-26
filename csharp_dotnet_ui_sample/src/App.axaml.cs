using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using csharp_dotnet_ui_sample.EventLog;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using csharp_dotnet_ui_sample.ViewModels;
using csharp_dotnet_ui_sample.Views;

namespace csharp_dotnet_ui_sample;

/// <summary>
/// The application. Creates the main window and the objects that it uses.
/// </summary>
public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Adds USB and serial ports to NurApi. It has only network connections itself.
            NordicID.NurApi.USBTransport.Support.Init();
            NurApiDotNet.SerialTransport.Support.Init();

            var session = new ReaderSession();
            var discovery = new ReaderDiscovery();
            var inventoryModel = new InventoryModel();
            var inventoryService = new InventoryService(session, inventoryModel);
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(
                    new SidebarViewModel(session, discovery),
                    new InventoryViewModel(
                        session, inventoryModel, inventoryService, new SettingsViewModel(session, inventoryService)),
                    new DiagnosticsViewModel(session, inventoryService),
                    new EventLogViewModel(new EventWriter(session, inventoryService)))
            };
            desktop.Exit += (_, _) =>
            {
                discovery.Stop();
                session.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
