using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace AdbManager.Services;

/// <summary>Выпуск программы на GitHub: версия из тега (v1.2.3) и страница релиза.</summary>
public sealed record AppRelease(Version Version, string PageUrl, UpdateAsset? Asset);

public sealed record UpdateAsset(Uri Url, string Sha256, long Size);

/// <summary>Проверка новой версии ADB Manager по GitHub Releases (последний стабильный выпуск).</summary>
public static class UpdateChecker
{
    public const string ProjectSite = "https://beliy26.github.io/AdbManager/";
    public const string RepositoryPage = "https://github.com/beliy26/AdbManager";
    public const string ReleasesPage = RepositoryPage + "/releases";
    private const string LatestApi = "https://api.github.com/repos/beliy26/AdbManager/releases/latest";

    /// <summary>Версия запущенной программы (<c>&lt;Version&gt;</c> из csproj), без номера ревизии.</summary>
    public static Version CurrentVersion { get; } = Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0));

    /// <summary>Последний выпуск; null — если тег не похож на версию.</summary>
    public static async Task<AppRelease?> GetLatestAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        // GitHub API без User-Agent отвечает 403.
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AdbManager", CurrentVersion.ToString()));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var doc = JsonDocument.Parse(await http.GetStringAsync(LatestApi, ct));
        var root = doc.RootElement;

        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var version)) return null;
        var page = root.TryGetProperty("html_url", out var u) && u.GetString() is { } url
                   && url.StartsWith(ReleasesPage, StringComparison.Ordinal) ? url : ReleasesPage;
        version = Normalize(version);
        return new AppRelease(version, page, FindAsset(root, tag, version));
    }

    private static UpdateAsset? FindAsset(JsonElement root, string tag, Version version)
    {
        var architecture = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => null
        };
        if (architecture is null || tag != $"v{version}" || !root.TryGetProperty("assets", out var assets))
            return null;

        var name = $"AdbManager-{version}-win-{architecture}.zip";
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != name || asset.GetProperty("state").GetString() != "uploaded"
                || !asset.TryGetProperty("digest", out var digestValue) || digestValue.GetString() is not { } digest
                || !digest.StartsWith("sha256:", StringComparison.Ordinal) || digest.Length != 71
                || !digest[7..].All(Uri.IsHexDigit) || !asset.GetProperty("size").TryGetInt64(out var size)
                || size <= 0)
                continue;

            var url = $"{ReleasesPage}/download/{tag}/{name}";
            if (asset.GetProperty("browser_download_url").GetString() == url)
                return new UpdateAsset(new Uri(url), digest[7..], size);
        }
        return null;
    }

    // 1.5 и 1.5.0.0 — одна версия: сравниваем по трём числам.
    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
