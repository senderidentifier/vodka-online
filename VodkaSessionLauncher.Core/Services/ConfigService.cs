using System.Text.Json;
using VodkaSessionLauncher.Core.Models;

namespace VodkaSessionLauncher.Core.Services;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _configPath;

    public ConfigService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VodkaSessionLauncher",
            "config.json"))
    {
    }

    public ConfigService(string configPath)
    {
        _configPath = configPath;
    }

    public async Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await File.ReadAllTextAsync(_configPath, cancellationToken);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch (FileNotFoundException)
        {
            return new AppConfig();
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                "La configuration locale est invalide. Réinitialisez les paramètres.");
        }
    }

    public async Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_configPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(config, JsonOptions);
        await File.WriteAllTextAsync(_configPath, json, cancellationToken);
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await SaveAsync(new AppConfig(), cancellationToken);
    }
}
