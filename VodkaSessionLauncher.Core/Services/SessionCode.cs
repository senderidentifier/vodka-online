using System.Security.Cryptography;

namespace VodkaSessionLauncher.Core.Services;

public static class SessionCode
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Generate()
    {
        var suffix = new char[4];
        for (var index = 0; index < suffix.Length; index++)
        {
            suffix[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return $"GTA-{new string(suffix)}";
    }

    public static bool IsValid(string? code)
    {
        return !string.IsNullOrWhiteSpace(code)
            && code.Trim().ToUpperInvariant()
                is { Length: 8 }
            && code.Trim().ToUpperInvariant().StartsWith("GTA-", StringComparison.Ordinal)
            && code.Trim().ToUpperInvariant()[4..].All(character =>
                Alphabet.Contains(character));
    }

    public static string Normalize(string code)
    {
        return code.Trim().ToUpperInvariant();
    }
}
