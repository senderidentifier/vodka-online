using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class GameLauncherTests
{
    [Fact]
    public void ReadGameDirectory_ReadsFirstLine()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"launcher-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, "game-dir.txt");
        File.WriteAllText(file, "D:\\GTA6\r\nignored");

        try
        {
            Assert.Equal("D:\\GTA6", GameLauncher.ReadGameDirectory(directory));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
