using System.Text.Json;
using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class LogServiceTests
{
    [Fact]
    public async Task AppendAsync_RedactsIpAndSecret()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"vodka-log-{Guid.NewGuid():N}.jsonl");
        var logService = new LogService(path);

        try
        {
            await logService.AppendAsync(
                "error",
                "test",
                "IP 192.168.1.10 token=secret-value");
            var content = await logService.ReadAsync();
            using var document = JsonDocument.Parse(content);
            var detail = document.RootElement.GetProperty("Detail").GetString();

            Assert.Contains("[adresse masquée]", detail);
            Assert.Contains("token=[masqué]", detail);
            Assert.DoesNotContain("192.168.1.10", detail);
            Assert.DoesNotContain("secret-value", detail);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
