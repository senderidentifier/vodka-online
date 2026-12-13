namespace VodkaSessionLauncher.Core.Services;

public static class VodkaDetection
{
    public static string? FindVodkaExecutable(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            if (File.Exists(configuredPath))
            {
                return configuredPath;
            }

            if (Directory.Exists(configuredPath))
            {
                var candidate = Path.Combine(configuredPath, "Vodka.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        var localApplicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        var defaultCandidate = Path.Combine(localApplicationData, "VODKA", "Vodka.exe");
        return File.Exists(defaultCandidate) ? defaultCandidate : null;
    }
}
