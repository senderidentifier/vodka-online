using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace VodkaSessionLauncher.Views;

public sealed partial class LogView : System.Windows.Controls.UserControl
{
    public LogView()
    {
        InitializeComponent();
    }

    private async void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var log = await App.Services.LogService.ReadAsync();
            LogOutputTextBox.Text = string.IsNullOrWhiteSpace(log)
                ? "Aucun événement."
                : log;
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = App.Services.PathPicker.PickSaveFile(
                "vodka-session-log");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            await File.WriteAllTextAsync(
                path,
                await App.Services.LogService.ReadAsync());
            App.ShellWindow?.SetStatus($"Journal exporté vers {path}");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.LogService.ClearAsync();
            await LoadAsync();
            App.ShellWindow?.SetStatus("Journal effacé.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }
}
