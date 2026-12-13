using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using VodkaSessionLauncher.Core.Models;

namespace VodkaSessionLauncher.Views;

public sealed partial class SettingsView : System.Windows.Controls.UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        LoadConfig();
    }

    private void LoadConfig()
    {
        var config = App.Services.Config;
        VodkaPathTextBox.Text = config.VodkaExecutablePath;
        OpenVpnPathTextBox.Text = config.OpenVpnExecutablePath;
        GameDirectoryTextBox.Text = config.GameDirectoryPath;
        LauncherProjectTextBox.Text = config.LauncherProjectPath;
        PlayerNameTextBox.Text = config.PlayerName;
        RelayUrlTextBox.Text = config.RelayUrl;
        UpdateUrlTextBox.Text = config.UpdateUrl;
        NotificationsCheckBox.IsChecked = config.NotificationsEnabled;
    }

    private AppConfig ReadConfig()
    {
        return new AppConfig
        {
            VodkaExecutablePath = VodkaPathTextBox.Text.Trim(),
            OpenVpnExecutablePath = OpenVpnPathTextBox.Text.Trim(),
            GameDirectoryPath = GameDirectoryTextBox.Text.Trim(),
            LauncherProjectPath = LauncherProjectTextBox.Text.Trim(),
            PlayerName = PlayerNameTextBox.Text.Trim(),
            RelayUrl = RelayUrlTextBox.Text.Trim(),
            UpdateUrl = UpdateUrlTextBox.Text.Trim(),
            NotificationsEnabled = NotificationsCheckBox.IsChecked == true,
            Language = "fr"
        };
    }

    private void SelectVodkaButton_Click(object sender, RoutedEventArgs e)
    {
        var path = App.Services.PathPicker.PickVodkaExecutable();
        if (!string.IsNullOrWhiteSpace(path))
        {
            VodkaPathTextBox.Text = path;
        }
    }

    private void SelectOpenVpnButton_Click(object sender, RoutedEventArgs e)
    {
        var path = App.Services.PathPicker.PickOpenVpnExecutable();
        if (!string.IsNullOrWhiteSpace(path))
        {
            OpenVpnPathTextBox.Text = path;
        }
    }

    private void SelectGameButton_Click(object sender, RoutedEventArgs e)
    {
        var path = App.Services.PathPicker.PickFolder(
            "Sélectionner le dossier du jeu");
        if (!string.IsNullOrWhiteSpace(path))
        {
            GameDirectoryTextBox.Text = path;
        }
    }

    private void SelectLauncherButton_Click(object sender, RoutedEventArgs e)
    {
        var path = App.Services.PathPicker.PickFolder(
            "Sélectionner le dossier du lanceur");
        if (!string.IsNullOrWhiteSpace(path))
        {
            LauncherProjectTextBox.Text = path;
        }
    }

    private async void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.SaveConfigAsync(ReadConfig());
            App.ShellWindow?.SetStatus("Paramètres enregistrés.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void TestVodkaButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.GameLauncher.ValidateVodkaAsync(
                VodkaPathTextBox.Text);
            App.ShellWindow?.SetStatus("Vodka.exe est valide.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void TestOpenVpnButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.OpenVpnService.ValidateAsync(
                OpenVpnPathTextBox.Text);
            App.ShellWindow?.SetStatus("openvpn.exe est valide.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void TestRelayButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.RelaySession.TestAsync(
                RelayUrlTextBox.Text.Trim());
            App.ShellWindow?.SetStatus("Connexion au relais validée.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void CheckUpdatesButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var version = typeof(App).Assembly.GetName().Version?.ToString(3)
                ?? "0.0.0";
            var result = await App.Services.UpdateChecker.CheckAsync(
                UpdateUrlTextBox.Text.Trim(),
                version);
            App.ShellWindow?.SetStatus(
                result.UpdateAvailable
                    ? $"Nouvelle version disponible : {result.LatestVersion}"
                    : $"Vous utilisez la dernière version ({result.CurrentVersion}).");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await App.Services.ResetConfigAsync();
            LoadConfig();
            App.ShellWindow?.SetStatus("Paramètres réinitialisés.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private void UninstallButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var script = System.IO.Path.Combine(
                AppContext.BaseDirectory,
                "uninstall.ps1");
            if (!System.IO.File.Exists(script))
            {
                throw new InvalidOperationException(
                    "Le script de désinstallation est introuvable.");
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments =
                    $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\"",
                UseShellExecute = true
            });
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }
}
