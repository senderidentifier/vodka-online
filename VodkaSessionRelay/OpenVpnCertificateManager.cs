using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using VodkaSessionLauncher.Core.Models;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionRelay;

public sealed class OpenVpnCertificateManager
{
    private readonly string _pkiPath;
    private readonly string _ccdPath;
    private readonly string _easyrsaPath;
    private readonly string _remoteEndpoint;
    private readonly int _remotePort;
    private readonly ConcurrentDictionary<string, string> _clientNames = new();

    public OpenVpnCertificateManager()
    {
        _pkiPath = Environment.GetEnvironmentVariable("EASYRSA_PKI")
            ?? "/etc/openvpn/server/pki";
        _ccdPath = Environment.GetEnvironmentVariable("OPENVPN_CCD")
            ?? "/etc/openvpn/server/ccd";
        _easyrsaPath = Environment.GetEnvironmentVariable("EASYRSA_BIN")
            ?? "easyrsa";
        _remoteEndpoint = Environment.GetEnvironmentVariable("OPENVPN_REMOTE")
            ?? string.Empty;
        _remotePort = int.TryParse(
            Environment.GetEnvironmentVariable("OPENVPN_PORT"),
            out var configuredPort)
                ? configuredPort
                : 1194;
    }

    public async Task<OpenVpnConfiguration> IssueClientAsync(
        string code,
        string playerName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_remoteEndpoint))
        {
            throw new InvalidOperationException(
                "OPENVPN_REMOTE doit être configuré sur le serveur.");
        }

        if (!SessionCode.IsValid(code))
        {
            throw new InvalidOperationException("Code de session invalide.");
        }

        var clientName = $"vsl-{Sanitize(code)}-{Guid.NewGuid():N}";
        Directory.CreateDirectory(_ccdPath);
        var virtualIp = await AllocateVirtualIpAsync(cancellationToken);
        var ccdFile = Path.Combine(_ccdPath, clientName);
        await File.WriteAllTextAsync(
            ccdFile,
            $"ifconfig-push {virtualIp} 255.255.255.0{Environment.NewLine}",
            cancellationToken);

        try
        {
            await RunEasyrsaAsync(
                cancellationToken,
                "build-client-full",
                clientName,
                "nopass");
            var configuration = await BuildConfigurationAsync(
                clientName,
                virtualIp,
                cancellationToken);
            _clientNames[clientName] = virtualIp;
            return configuration;
        }
        catch
        {
            File.Delete(ccdFile);
            throw;
        }
    }

    public async Task RevokeClientAsync(
        string clientName,
        CancellationToken cancellationToken = default)
    {
        if (!Regex.IsMatch(clientName, @"^vsl-[A-Z0-9]+-[a-f0-9]{32}$"))
        {
            throw new InvalidOperationException("Nom de certificat invalide.");
        }

        await RunEasyrsaAsync(
            cancellationToken,
            "revoke",
            clientName);
        await RunEasyrsaAsync(
            cancellationToken,
            "gen-crl");
        File.Delete(Path.Combine(_ccdPath, clientName));
        _clientNames.TryRemove(clientName, out _);
    }

    private async Task<string> AllocateVirtualIpAsync(
        CancellationToken cancellationToken)
    {
        var used = new HashSet<int>();
        foreach (var file in Directory.EnumerateFiles(_ccdPath, "vsl-*"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var content = await File.ReadAllTextAsync(file, cancellationToken);
            var match = Regex.Match(content, @"ifconfig-push 10\.8\.0\.(\d+)");
            if (match.Success
                && int.TryParse(match.Groups[1].Value, out var value))
            {
                used.Add(value);
            }
        }

        for (var value = 2; value <= 254; value++)
        {
            if (!used.Contains(value))
            {
                return $"10.8.0.{value}";
            }
        }

        throw new InvalidOperationException(
            "Le réseau virtuel ne peut plus attribuer d’adresse.");
    }

    private async Task<OpenVpnConfiguration> BuildConfigurationAsync(
        string clientName,
        string virtualIp,
        CancellationToken cancellationToken)
    {
        var ca = await ReadRequiredFileAsync(
            Path.Combine(_pkiPath, "ca.crt"),
            cancellationToken);
        var cert = await ReadRequiredFileAsync(
            Path.Combine(_pkiPath, "issued", $"{clientName}.crt"),
            cancellationToken);
        var key = await ReadRequiredFileAsync(
            Path.Combine(_pkiPath, "private", $"{clientName}.key"),
            cancellationToken);
        var tlsAuth = await ReadRequiredFileAsync(
            Path.Combine(_pkiPath, "ta.key"),
            cancellationToken);

        var config = new StringBuilder()
            .AppendLine("client")
            .AppendLine("dev tap")
            .AppendLine("proto udp")
            .AppendLine($"remote {_remoteEndpoint} {_remotePort}")
            .AppendLine("resolv-retry infinite")
            .AppendLine("nobind")
            .AppendLine("persist-key")
            .AppendLine("persist-tun")
            .AppendLine("remote-cert-tls server")
            .AppendLine("auth-nocache")
            .AppendLine("cipher AES-256-GCM")
            .AppendLine("auth SHA256")
            .AppendLine("key-direction 1")
            .AppendLine("verb 3")
            .AppendLine("ping 10")
            .AppendLine("ping-restart 120")
            .AppendLine("<ca>")
            .Append(ca)
            .AppendLine("</ca>")
            .AppendLine("<cert>")
            .Append(cert)
            .AppendLine("</cert>")
            .AppendLine("<key>")
            .Append(key)
            .AppendLine("</key>")
            .AppendLine("<tls-auth>")
            .Append(tlsAuth)
            .AppendLine("</tls-auth>");

        return new OpenVpnConfiguration(
            config.ToString(),
            virtualIp,
            $"{_remoteEndpoint}:{_remotePort}",
            clientName);
    }

    private async Task RunEasyrsaAsync(
        CancellationToken cancellationToken,
        params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _easyrsaPath,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        startInfo.ArgumentList.Add("--batch");
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var process = Process.Start(startInfo);
        if (process is null)
        {
            throw new InvalidOperationException(
                "easyrsa n’a pas pu démarrer.");
        }

        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"easyrsa a échoué ({process.ExitCode}). {error}");
        }
    }

    private static async Task<string> ReadRequiredFileAsync(
        string path,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Fichier OpenVPN introuvable : {Path.GetFileName(path)}");
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    private static string Sanitize(string value)
    {
        return Regex.Replace(value.ToUpperInvariant(), @"[^A-Z0-9]", "");
    }
}
