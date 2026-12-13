using System.Windows;
using VodkaSessionLauncher.Services;

namespace VodkaSessionLauncher;

public partial class App : System.Windows.Application
{
    public static AppServices Services { get; private set; } = new();
    public static MainWindow? ShellWindow { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Services = new AppServices();
        await Services.InitializeAsync();
        ShellWindow = new MainWindow();
        ShellWindow.Show();
    }
}

