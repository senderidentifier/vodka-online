using System.Windows;
using System.Windows.Controls;
using VodkaSessionLauncher.Views;

namespace VodkaSessionLauncher;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SelectHomeTab();
        if (!string.IsNullOrWhiteSpace(App.Services.StartupError))
        {
            SetStatus(App.Services.StartupError);
        }
    }

    public void SetStatus(string message)
    {
        StatusText.Text = message;
    }

    public void SelectHomeTab()
    {
        SetActiveNavigation(HomeNavButton);
        ContentHost.Content = new HomeView();
    }

    public void SelectSessionTab()
    {
        SetActiveNavigation(SessionNavButton);
        ContentHost.Content = new SessionView();
    }

    public void SelectSettingsTab()
    {
        SetActiveNavigation(SettingsNavButton);
        ContentHost.Content = new SettingsView();
    }

    public void SelectLogTab()
    {
        SetActiveNavigation(LogNavButton);
        ContentHost.Content = new LogView();
    }

    private void SetActiveNavigation(System.Windows.Controls.Button activeButton)
    {
        foreach (var button in new[]
        {
            HomeNavButton,
            SessionNavButton,
            SettingsNavButton,
            LogNavButton
        })
        {
            button.Tag = button == activeButton ? "Active" : string.Empty;
        }
    }

    private void HomeNavButton_Click(object sender, RoutedEventArgs e)
    {
        SelectHomeTab();
    }

    private void SessionNavButton_Click(object sender, RoutedEventArgs e)
    {
        SelectSessionTab();
    }

    private void SettingsNavButton_Click(object sender, RoutedEventArgs e)
    {
        SelectSettingsTab();
    }

    private void LogNavButton_Click(object sender, RoutedEventArgs e)
    {
        SelectLogTab();
    }
}