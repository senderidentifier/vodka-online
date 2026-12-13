using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class SessionCodeTests
{
    [Fact]
    public void Generate_CreatesValidCode()
    {
        var code = SessionCode.Generate();

        Assert.True(SessionCode.IsValid(code));
        Assert.StartsWith("GTA-", code);
    }

    [Fact]
    public void IsValid_RejectsInvalidCode()
    {
        Assert.False(SessionCode.IsValid("GTA-123"));
        Assert.False(SessionCode.IsValid("GTA-0000"));
        Assert.False(SessionCode.IsValid("GTA-1111"));
    }
}
