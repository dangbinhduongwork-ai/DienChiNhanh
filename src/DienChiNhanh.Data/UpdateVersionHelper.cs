using System.Security.Cryptography;

namespace DienChiNhanh.Data;

/// <summary>
/// Tiện ích so sánh phiên bản phát hành (SemVer) và đối chiếu mã băm SHA-256 khi tải bản cập nhật.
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
}
