using System.Net.Http;
using System.Text.Json;

namespace Copyloft.Presentation.Services;

/// <summary>
/// Reads the newest release tag from the public GitHub releases API. This is Copyloft's only
/// network request: it runs when the Settings page opens and when the user clicks Check for
/// updates, sends only a GET with the "Copyloft" User-Agent, and never sends clipboard data.
/// </summary>
public sealed class UpdateChecker : IUpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/ai94iq/Copyloft/releases/latest";

    // Only a tag name is read; a release answer is a few kilobytes.
    internal const int MaxResponseBytes = 1024 * 1024;

    // 15 seconds: the first request pays for DNS and TLS on a cold start. No redirects, so the
    // answer comes from api.github.com itself. SendAsync reads the whole body into a buffer
    // capped at MaxResponseBytes (ResponseContentRead) and fails past it, so the JSON parser
    // only ever reads that capped buffer.
    private static readonly HttpClient Shared = Client(new SocketsHttpHandler { AllowAutoRedirect = false });

    private readonly HttpClient _http;

    public UpdateChecker()
        : this(Shared)
    {
    }

    internal UpdateChecker(HttpClient http) => _http = http;

    internal static HttpClient Client(HttpMessageHandler handler) => new(handler)
    {
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = MaxResponseBytes,
    };

    // The running build's version, e.g. "0.2.0".
    public static string CurrentVersion { get; } =
        typeof(UpdateChecker).Assembly.GetName().Version is { } version
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "0.0.0";

    public async Task<string?> NewerVersionAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
        request.Headers.UserAgent.ParseAdd("Copyloft");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var tag = document.RootElement.TryGetProperty("tag_name", out var value) ? value.GetString() : null;

        return IsNewer(tag, CurrentVersion) ? tag!.TrimStart('v', 'V') : null;
    }

    public static bool IsNewer(string? tag, string current)
    {
        if (tag is null) return false;

        var text = tag.TrimStart('v', 'V');
        return Version.TryParse(text, out var latest)
            && Version.TryParse(current, out var mine)
            && latest > mine;
    }
}
