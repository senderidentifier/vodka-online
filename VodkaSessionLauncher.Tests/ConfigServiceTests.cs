using VodkaSessionLauncher.Core.Models;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class ConfigServiceTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesConfiguration()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"vodka-config-{Guid.NewGuid():N}.json");
        var service = new ConfigService(path);
        var config = new AppConfig
        {
            PlayerName = "Alex",
            RelayUrl = "ws://localhost:8787",
            NotificationsEnabled = false
        };

        try
        {
            await service.SaveAsync(config);
            var loaded = await service.LoadAsync();

            Assert.Equal("Alex", loaded.PlayerName);
            Assert.Equal("ws://localhost:8787", loaded.RelayUrl);
            Assert.False(loaded.NotificationsEnabled);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
