using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class OpenVpnDetectionTests
{
    [Fact]
    public void FindOpenVpnExecutable_UsesConfiguredFile()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"openvpn-{Guid.NewGuid():N}.exe");
        File.WriteAllText(path, "test");

        try
        {
            Assert.Equal(path, OpenVpnDetection.FindOpenVpnExecutable(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

}
