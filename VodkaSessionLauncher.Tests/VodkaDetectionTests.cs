using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class VodkaDetectionTests
{
    [Fact]
    public void FindVodkaExecutable_UsesConfiguredFile()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"Vodka-{Guid.NewGuid():N}.exe");
        File.WriteAllText(path, "test");

        try
        {
            Assert.Equal(path, VodkaDetection.FindVodkaExecutable(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FindVodkaExecutable_UsesConfiguredDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"Vodka-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "Vodka.exe");
        File.WriteAllText(path, "test");

        try
        {
            Assert.Equal(path, VodkaDetection.FindVodkaExecutable(directory));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
