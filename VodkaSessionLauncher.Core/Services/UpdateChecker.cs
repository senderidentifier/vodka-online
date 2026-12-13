using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace VodkaSessionLauncher.Core.Services;

public sealed record UpdateCheckResult(
    string CurrentVersion,
    string LatestVersion,
    bool UpdateAvailable);

public sealed class UpdateChecker
{
    private readonly HttpClient _httpClient;

    public UpdateChecker(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<UpdateCheckResult> CheckAsync(
        string url,
        string currentVersion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException(
                "Aucune URL de vérification de mise à jour n’est configurée.");
        }

        var release = await _httpClient.GetFromJsonAsync<GitHubRelease>(
            url,
            cancellationToken);
        var latest = release?.TagName?.TrimStart('v');
        if (string.IsNullOrWhiteSpace(latest))
        {
            throw new InvalidOperationException(
                "La réponse de mise à jour ne contient aucune version.");
        }

        return new UpdateCheckResult(
            currentVersion,
            latest,
            !string.Equals(currentVersion, latest, StringComparison.OrdinalIgnoreCase));
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string? TagName);
}
