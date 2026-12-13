using VodkaSessionLauncher.Core.Models;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Services;

public sealed class AppServices
{
    public ConfigService ConfigService { get; } = new();
    public RelaySession RelaySession { get; } = new();
    public OpenVpnService OpenVpnService { get; } = new();
    public GameLauncher GameLauncher { get; } = new();
    public LogService LogService { get; } = new();
    public UpdateChecker UpdateChecker { get; } = new();
    public PathPicker PathPicker { get; } = new();
    public NotificationService NotificationService { get; } = new();

    public AppConfig Config { get; private set; } = new();
    public string? SessionCode { get; set; }
    public string? SessionRole { get; set; }
    public string? VirtualNetworkIp { get; private set; }
    public string? StartupError { get; private set; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Config = await ConfigService.LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            StartupError = exception.Message;
            Config = new AppConfig();
        }
    }

    public async Task SaveConfigAsync(
        AppConfig config,
        CancellationToken cancellationToken = default)
    {
        await ConfigService.SaveAsync(config, cancellationToken);
        Config = config;
    }

    public async Task ResetConfigAsync(CancellationToken cancellationToken = default)
    {
        await ConfigService.ResetAsync(cancellationToken);
        Config = new AppConfig();
    }

    public async Task StartVirtualNetworkAsync(
        string code,
        string playerName,
        string relayUrl,
        CancellationToken cancellationToken = default)
    {
        var configuration =
            await RelaySession.RequestNetworkConfigurationAsync(
                code,
                playerName,
                relayUrl,
                cancellationToken);
        await OpenVpnService.StartAsync(
            configuration,
            Config.OpenVpnExecutablePath,
            cancellationToken);
        VirtualNetworkIp = configuration.VirtualIp;
    }

    public async Task StopVirtualNetworkAsync(
        CancellationToken cancellationToken = default)
    {
        await OpenVpnService.StopAsync(cancellationToken);
        await RelaySession.DisconnectAsync(cancellationToken);
        VirtualNetworkIp = null;
    }

    public void Notify(string message)
    {
        if (Config.NotificationsEnabled)
        {
            NotificationService.Notify(message);
        }
    }
}
