using System.Diagnostics;

namespace VodkaSessionLauncher.Core.Services;

public static class OpenVpnDetection
{
    public static string? FindOpenVpnExecutable(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath)
            && File.Exists(configuredPath))
        {
            return configuredPath;
        }

        try
        {
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = "where.exe",
                Arguments = "openvpn.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            if (process is null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(5000);
            if (process.ExitCode != 0)
            {
                return null;
            }

            return output
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .FirstOrDefault(File.Exists);
        }
        catch
        {
            return null;
        }
    }
}
