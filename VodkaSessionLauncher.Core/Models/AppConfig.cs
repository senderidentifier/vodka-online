namespace VodkaSessionLauncher.Core.Models;

public sealed record AppConfig
{
    public string VodkaExecutablePath { get; init; } = string.Empty;
    public string OpenVpnExecutablePath { get; init; } = string.Empty;
    public string GameDirectoryPath { get; init; } = string.Empty;
    public string LauncherProjectPath { get; init; } = string.Empty;
    public string PlayerName { get; init; } = string.Empty;
    public string RelayUrl { get; init; } = string.Empty;
    public string UpdateUrl { get; init; } = string.Empty;
    public bool NotificationsEnabled { get; init; } = true;
    public string Language { get; init; } = "fr";
}
