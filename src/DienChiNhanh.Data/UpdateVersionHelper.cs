using System.Security.Cryptography;
using System.Text.Json;
using DienChiNhanh.Data.Models;

namespace DienChiNhanh.Data;

/// <summary>
/// Tiện ích so sánh phiên bản phát hành (SemVer), phân tích GitHub Releases và đối chiếu SHA-256.
/// </summary>
public static class UpdateVersionHelper
{
    public static Version ParseNormalizedVersion(string? rawVersion)
    {
        if (string.IsNullOrWhiteSpace(rawVersion))
        {
            return new Version(0, 0, 0);
        }

        var cleaned = rawVersion.Trim();
        if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned[1..];
        }

        var dashIndex = cleaned.IndexOfAny(['-', '+']);
        if (dashIndex > 0)
        {
            cleaned = cleaned[..dashIndex];
        }

        var parts = cleaned.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var major = parts.Length > 0 && int.TryParse(parts[0], out var mj) ? mj : 0;
        var minor = parts.Length > 1 && int.TryParse(parts[1], out var mn) ? mn : 0;
        var build = parts.Length > 2 && int.TryParse(parts[2], out var bd) ? bd : 0;
        return new Version(major, minor, build);
    }

    public static bool CompareVersions(string currentVersion, string latestTag)
    {
        var current = ParseNormalizedVersion(currentVersion);
        var latest = ParseNormalizedVersion(latestTag);
        return latest > current;
    }

    public static async Task<string> ComputeSha256HexAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static Dictionary<string, string> ParseSha256Sums(string content)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(content))
        {
            return result;
        }

        var lines = content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                continue;
            }

            var hash = parts[0].Trim().ToLowerInvariant();
            var fileName = Path.GetFileName(parts[^1].Trim().TrimStart('*'));
            if (!string.IsNullOrWhiteSpace(hash) && !string.IsNullOrWhiteSpace(fileName))
            {
                result[fileName] = hash;
            }
        }

        return result;
    }

    public static AppVersionCheckResult ParseGitHubReleaseJson(
        string json,
        string currentVersion,
        string fallbackReleasesUrl)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : currentVersion;
        var htmlUrl = root.TryGetProperty("html_url", out var urlProp) ? urlProp.GetString() : fallbackReleasesUrl;
        var releaseName = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : tagName;
        var releaseNotes = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() : null;
        var publishedAt = root.TryGetProperty("published_at", out var pubProp) ? pubProp.GetString() : null;

        string? setupUrl = null;
        string? setupName = null;
        long? setupSize = null;

        string? desktopExeUrl = null;
        string? desktopExeName = null;
        long? desktopExeSize = null;

        string? fallbackExeUrl = null;
        string? fallbackExeName = null;
        long? fallbackExeSize = null;

        string? checksumUrl = null;

        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                var dl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                long? size = asset.TryGetProperty("size", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out var parsedSize)
                    ? parsedSize
                    : null;

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(dl))
                {
                    continue;
                }

                if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    setupUrl = dl;
                    setupName = name;
                    setupSize = size;
                }
                else if (name.Equals("DienChiNhanh.Desktop.exe", StringComparison.OrdinalIgnoreCase))
                {
                    desktopExeUrl = dl;
                    desktopExeName = name;
                    desktopExeSize = size;
                }
                else if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                         !name.Contains("Api", StringComparison.OrdinalIgnoreCase) &&
                         fallbackExeUrl is null)
                {
                    fallbackExeUrl = dl;
                    fallbackExeName = name;
                    fallbackExeSize = size;
                }
                else if (name.Contains("SHA256", StringComparison.OrdinalIgnoreCase))
                {
                    checksumUrl = dl;
                }
            }
        }

        var latestNormalized = string.IsNullOrWhiteSpace(tagName) ? currentVersion : tagName.Trim();
        var hasUpdate = CompareVersions(currentVersion, latestNormalized);

        var downloadUrl = setupUrl ?? desktopExeUrl ?? fallbackExeUrl;
        var downloadName = setupName ?? desktopExeName ?? fallbackExeName;
        var downloadSize = setupUrl is not null
            ? setupSize
            : desktopExeUrl is not null
                ? desktopExeSize
                : fallbackExeSize;

        return new AppVersionCheckResult(
            CurrentVersion: currentVersion,
            LatestVersion: latestNormalized.TrimStart('v', 'V'),
            HasUpdate: hasUpdate,
            ReleaseUrl: htmlUrl ?? fallbackReleasesUrl,
            ReleaseName: releaseName,
            ReleaseNotes: releaseNotes,
            DownloadUrl: downloadUrl,
            DownloadAssetName: downloadName,
            ChecksumUrl: checksumUrl,
            PublishedAt: publishedAt,
            DownloadSizeBytes: downloadSize);
    }

    public static string BuildSelfUpdatePowerShellScript() =>
        """
        param(
            [Parameter(Mandatory = $true)][int]$ProcessId,
            [Parameter(Mandatory = $true)][string]$SourcePath,
            [Parameter(Mandatory = $true)][string]$TargetPath
        )

        $ErrorActionPreference = 'Stop'

        for ($i = 0; $i -lt 120; $i++) {
            $proc = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
            if (-not $proc) {
                break
            }
            Start-Sleep -Milliseconds 250
        }

        $copied = $false
        for ($retry = 0; $retry -lt 25; $retry++) {
            try {
                Copy-Item -LiteralPath $SourcePath -Destination $TargetPath -Force
                $copied = $true
                break
            }
            catch {
                Start-Sleep -Milliseconds 400
            }
        }

        $launchPath = if ($copied) { $TargetPath } else { $SourcePath }
        $workDir = Split-Path -Parent $launchPath
        Start-Process -FilePath $launchPath -WorkingDirectory $workDir

        if ($copied) {
            Remove-Item -LiteralPath $SourcePath -Force -ErrorAction SilentlyContinue
        }
        """;
}
