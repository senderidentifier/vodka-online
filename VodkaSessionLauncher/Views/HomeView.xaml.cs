using System.Windows;
using System.Windows.Controls;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Views;

public sealed partial class HomeView : System.Windows.Controls.UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        var config = App.Services.Config;
        SetStatus(NetworkStatusText, config.OpenVpnExecutablePath);
        SetStatus(VodkaStatusText, config.VodkaExecutablePath);
        SetStatus(GameStatusText, config.GameDirectoryPath);
    }

    private static void SetStatus(TextBlock target, string path)
    {
        var configured = !string.IsNullOrWhiteSpace(path);
        target.Text = configured ? "Configuré" : "À configurer";
        target.Foreground = configured
            ? new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(74, 222, 128))
            : new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 138, 61));
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        App.ShellWindow?.SelectSettingsTab();
    }

    private async void CreateSessionButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var config = App.Services.Config;
            if (string.IsNullOrWhiteSpace(config.PlayerName))
            {
                App.ShellWindow?.SetStatus(
                    "Renseignez votre nom dans les paramètres.");
                App.ShellWindow?.SelectSettingsTab();
                return;
            }

            if (string.IsNullOrWhiteSpace(config.RelayUrl))
            {
                throw new InvalidOperationException(
                    "Configurez l’URL du relais dans les paramètres.");
            }

            var code = SessionCode.Generate();
            App.Services.SessionCode = code;
            App.Services.SessionRole = "host";
            await App.Services.RelaySession.HostAsync(
                code,
                config.PlayerName,
                config.RelayUrl);
            await App.Services.StartVirtualNetworkAsync(
                code,
                config.PlayerName,
                config.RelayUrl);
            App.Services.Notify("Session créée.");
            App.ShellWindow?.SelectSessionTab();
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private async void JoinSessionButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var code = SessionCode.Normalize(JoinCodeTextBox.Text);
            if (!SessionCode.IsValid(code))
            {
                throw new InvalidOperationException(
                    "Code invalide. Format attendu : GTA-84K2.");
            }

            var config = App.Services.Config;
            if (string.IsNullOrWhiteSpace(config.PlayerName))
            {
                App.ShellWindow?.SetStatus(
                    "Renseignez votre nom dans les paramètres.");
                App.ShellWindow?.SelectSettingsTab();
                return;
            }

            if (string.IsNullOrWhiteSpace(config.RelayUrl))
            {
                throw new InvalidOperationException(
                    "Configurez l’URL du relais dans les paramètres.");
            }

            App.Services.SessionCode = code;
            App.Services.SessionRole = "joiner";
            await App.Services.RelaySession.JoinAsync(
                code,
                config.PlayerName,
                config.RelayUrl);
            await App.Services.StartVirtualNetworkAsync(
                code,
                config.PlayerName,
                config.RelayUrl);
            App.Services.Notify("Session rejointe.");
            App.ShellWindow?.SelectSessionTab();
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }
}
