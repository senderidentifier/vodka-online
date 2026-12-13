using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using VodkaSessionLauncher.Core.Models;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Views;

public sealed partial class SessionView : System.Windows.Controls.UserControl
{
    private readonly ObservableCollection<SessionPlayer> _players = [];

    public SessionView()
    {
        InitializeComponent();
        PlayersList.ItemsSource = _players;
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        SessionCodeText.Text = App.Services.SessionCode ?? "GTA-----";
        VirtualIpText.Text =
            $"Adresse virtuelle : {App.Services.VirtualNetworkIp ?? "—"}";
        App.Services.RelaySession.EventReceived += RelaySession_EventReceived;
    }

    private void UserControl_Unloaded(object sender, RoutedEventArgs e)
    {
        App.Services.RelaySession.EventReceived -= RelaySession_EventReceived;
    }

    private void RelaySession_EventReceived(object? sender, SessionEvent sessionEvent)
    {
        Dispatcher.Invoke(() =>
        {
            switch (sessionEvent.Kind)
            {
                case SessionEventKind.Connecting:
                case SessionEventKind.Connected:
                case SessionEventKind.Ready:
                case SessionEventKind.Disconnected:
                    SessionStatusText.Text =
                        sessionEvent.Message ?? "État réseau mis à jour.";
                    break;
                case SessionEventKind.Players:
                    _players.Clear();
                    foreach (var player in sessionEvent.Players ?? [])
                    {
                        _players.Add(player);
                    }
                    PlayerCountText.Text = _players.Count.ToString();
                    break;
                case SessionEventKind.Latency:
                    LatencyText.Text =
                        $"Latence : {sessionEvent.LatencyMilliseconds ?? 0} ms";
                    break;
                case SessionEventKind.Error:
                    SessionStatusText.Text =
                        sessionEvent.Message ?? "Erreur réseau.";
                    break;
            }
        });
    }

    private async void LaunchGameButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            App.ShellWindow?.SetStatus(
                "Vérification de Vodka et du dossier du jeu…");
            await App.Services.GameLauncher.LaunchAsync(
                App.Services.Config.VodkaExecutablePath,
                App.Services.Config.GameDirectoryPath,
                App.Services.Config.LauncherProjectPath);
            App.ShellWindow?.SetStatus(
                "Vodka et le lanceur existant ont été démarrés.");
            App.Services.Notify("Lancement demandé.");
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private void OpenVodkaFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            GameLauncher.OpenVodkaFolder(
                App.Services.Config.VodkaExecutablePath);
        }
        catch (Exception exception)
        {
            App.ShellWindow?.SetStatus(exception.Message);
        }
    }

    private void CopyCodeButton_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Clipboard.SetText(App.Services.SessionCode ?? string.Empty);
        App.ShellWindow?.SetStatus("Code copié.");
    }

    private async void CloseSessionButton_Click(object sender, RoutedEventArgs e)
    {
        await App.Services.StopVirtualNetworkAsync();
        App.Services.SessionCode = null;
        App.Services.SessionRole = null;
        App.ShellWindow?.SelectHomeTab();
    }
}
