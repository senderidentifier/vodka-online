using System.Diagnostics;

namespace VodkaSessionLauncher.Core.Services;

public sealed class GameLauncher
{
    public async Task ValidateVodkaAsync(
        string? vodkaExecutablePath,
        CancellationToken cancellationToken = default)
    {
        var executable = VodkaDetection.FindVodkaExecutable(vodkaExecutablePath);
        if (executable is null)
        {
            throw new InvalidOperationException(
                "Vodka.exe est introuvable. Sélectionnez Vodka.exe dans les paramètres.");
        }

        await Task.CompletedTask;
        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task LaunchAsync(
        string? vodkaExecutablePath,
        string? gameDirectoryPath,
        string? launcherProjectPath,
        CancellationToken cancellationToken = default)
    {
        var executable = VodkaDetection.FindVodkaExecutable(vodkaExecutablePath);
        if (executable is null)
        {
            throw new InvalidOperationException(
                "Vodka.exe est introuvable. Sélectionnez Vodka.exe dans les paramètres.");
        }

        if (string.IsNullOrWhiteSpace(launcherProjectPath)
            || !Directory.Exists(launcherProjectPath))
        {
            throw new InvalidOperationException(
                "Sélectionnez le dossier du lanceur existant dans les paramètres.");
        }

        var playCommand = Path.Combine(launcherProjectPath, "play.cmd");
        if (!File.Exists(playCommand))
        {
            throw new InvalidOperationException(
                "play.cmd est introuvable dans le dossier du lanceur existant.");
        }

        var resolvedGameDirectory = string.IsNullOrWhiteSpace(gameDirectoryPath)
            ? ReadGameDirectory(launcherProjectPath)
            : gameDirectoryPath;
        if (!File.Exists(Path.Combine(resolvedGameDirectory, "game_scarlett_master.exe")))
        {
            throw new InvalidOperationException(
                "Le dossier du jeu ne contient pas game_scarlett_master.exe.");
        }

        if (Process.GetProcessesByName("larp").Length > 0)
        {
            throw new InvalidOperationException(
                "Une instance du jeu est déjà en cours.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = true
        });

        await Task.Delay(TimeSpan.FromSeconds(2.5), cancellationToken);
        if (Process.GetProcessesByName("Vodka").Length == 0)
        {
            throw new InvalidOperationException(
                "Vodka ne semble pas avoir démarré. Vérifiez Vodka.exe.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/d /c call \"{playCommand}\"",
            WorkingDirectory = launcherProjectPath,
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }

    public static string ReadGameDirectory(string launcherProjectPath)
    {
        var gameDirectoryFile = Path.Combine(launcherProjectPath, "game-dir.txt");
        if (!File.Exists(gameDirectoryFile))
        {
            throw new InvalidOperationException(
                "game-dir.txt est introuvable dans le dossier du lanceur.");
        }

        var value = File.ReadLines(gameDirectoryFile).FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                "game-dir.txt ne contient aucun chemin.");
        }

        return value;
    }

    public static void OpenVodkaFolder(string? vodkaExecutablePath)
    {
        var executable = VodkaDetection.FindVodkaExecutable(vodkaExecutablePath);
        if (executable is null)
        {
            throw new InvalidOperationException(
                "Vodka.exe est introuvable. Sélectionnez Vodka.exe dans les paramètres.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{Path.GetDirectoryName(executable)}\"",
            UseShellExecute = true
        });
    }
}
