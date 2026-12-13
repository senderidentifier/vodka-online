using System.Diagnostics;
using System.Text.RegularExpressions;
using VodkaSessionLauncher.Core.Models;

namespace VodkaSessionLauncher.Core.Services;

public sealed class OpenVpnService
{
    private Process? _process;

    public bool IsRunning => _process is { HasExited: false };

    public async Task ValidateAsync(
        string? executablePath,
        CancellationToken cancellationToken = default)
    {
        var executable = OpenVpnDetection.FindOpenVpnExecutable(executablePath);
        if (executable is null)
        {
            throw new InvalidOperationException(
                "openvpn.exe est introuvable. Sélectionnez openvpn.exe dans les paramètres.");
        }

        await Task.CompletedTask;
        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task StartAsync(
        OpenVpnConfiguration configuration,
        string? executablePath,
        CancellationToken cancellationToken = default)
    {
        var executable = OpenVpnDetection.FindOpenVpnExecutable(executablePath);
        if (executable is null)
        {
            throw new InvalidOperationException(
                "openvpn.exe est introuvable. Sélectionnez openvpn.exe dans les paramètres.");
        }

        await StopAsync(cancellationToken);
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VodkaSessionLauncher",
            "network");
        Directory.CreateDirectory(directory);
        var configPath = Path.Combine(directory, "VodkaSessionLauncher.ovpn");
        var logPath = Path.Combine(directory, "openvpn.log");
        await File.WriteAllTextAsync(
            configPath,
            configuration.ConfigText,
            cancellationToken);

        var process = Process.Start(new ProcessStartInfo
        {
            FileName = executable,
            Arguments = $"--config \"{configPath}\" --log \"{logPath}\"",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        });
        if (process is null)
        {
            throw new InvalidOperationException(
                "OpenVPN n’a pas pu démarrer.");
        }

        _process = process;
        await Task.Delay(TimeSpan.FromSeconds(6), cancellationToken);
        if (process.HasExited)
        {
            var detail = await ReadDiagnosticAsync(logPath, cancellationToken);
            throw new InvalidOperationException(
                $"OpenVPN s’est arrêté au démarrage. {detail}");
        }

        var log = await ReadLogAsync(logPath, cancellationToken);
        if (!log.Contains(
            "Initialization Sequence Completed",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "OpenVPN n’a pas terminé la connexion. Vérifiez les certificats et le serveur.");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_process is null)
        {
            return;
        }

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync(cancellationToken);
            }
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    private static async Task<string> ReadLogAsync(
        string logPath,
        CancellationToken cancellationToken)
    {
        try
        {
            return await File.ReadAllTextAsync(logPath, cancellationToken);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static async Task<string> ReadDiagnosticAsync(
        string logPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var content = await ReadLogAsync(logPath, cancellationToken);
            var lines = content
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.Contains("ERROR", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("fatal", StringComparison.OrdinalIgnoreCase))
                .Take(3);
            return Regex.Replace(
                string.Join(" ", lines),
                @"(?<!\d)(?:\d{1,3}\.){3}\d{1,3}(?!\d)",
                "[adresse masquée]",
                RegexOptions.CultureInvariant);
        }
        catch
        {
            return "Consultez le journal OpenVPN local.";
        }
    }
}
