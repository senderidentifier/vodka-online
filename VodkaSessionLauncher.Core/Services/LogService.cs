using System.Text.Json;
using System.Text.RegularExpressions;

namespace VodkaSessionLauncher.Core.Services;

public sealed class LogService
{
    private readonly string _logPath;

    public LogService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VodkaSessionLauncher",
            "logs",
            "events.jsonl"))
    {
    }

    public LogService(string logPath)
    {
        _logPath = logPath;
    }

    public async Task AppendAsync(
        string level,
        string eventName,
        string? detail = null,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_logPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var entry = new
        {
            Timestamp = DateTimeOffset.UtcNow,
            Level = level,
            Event = eventName,
            Detail = detail is null ? null : Redact(detail)
        };
        var line = JsonSerializer.Serialize(entry);
        await File.AppendAllTextAsync(_logPath, line + Environment.NewLine, cancellationToken);
    }

    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await File.ReadAllTextAsync(_logPath, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return string.Empty;
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_logPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(_logPath, string.Empty, cancellationToken);
    }

    private static string Redact(string value)
    {
        var redacted = Regex.Replace(
            value,
            @"(?<!\d)(?:\d{1,3}\.){3}\d{1,3}(?!\d)",
            "[adresse masquée]",
            RegexOptions.CultureInvariant);
        return Regex.Replace(
            redacted,
            @"(?i)\b(token|password|secret|authorization)\s*[:=]\s*\S+",
            "$1=[masqué]",
            RegexOptions.CultureInvariant);
    }
}
