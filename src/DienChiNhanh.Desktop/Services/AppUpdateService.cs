using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using DienChiNhanh.Core.Billing;
using DienChiNhanh.Data;
using DienChiNhanh.Data.Models;

namespace DienChiNhanh.Desktop.Services;

public sealed record AppDownloadUpdateResult(
    string FilePath,
    string FileName,
    string Sha256,
    bool ChecksumVerified,
    bool Launched);

/// <summary>
/// Kiểm tra, tải về và xác thực chữ ký SHA-256 bản phát hành mới từ GitHub Releases.
/// </summary>
public sealed class AppUpdateService
{
    public const string GitHubOwner = "dangbinhduongwork-ai";
    public const string GitHubRepo = "DienChiNhanh";
    public const string ReleasesPageUrl = $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases";
    private const string LatestReleaseApiUrl = $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";

    private static readonly HttpClient SharedHttp = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DienChiNhanh/4.1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static string GetCurrentVersionString()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        return ver is not null ? $"{ver.Major}.{ver.Minor}.{ver.Build}" : "4.1.0";
    }

    public async Task<AppVersionCheckResult> CheckForUpdateAsync(CancellationToken cancellationToken = default)
    {
        var currentVersion = GetCurrentVersionString();

        try
        {
            using var res = await SharedHttp.GetAsync(LatestReleaseApiUrl, cancellationToken);
            if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new AppVersionCheckResult(
                    CurrentVersion: currentVersion,
                    LatestVersion: currentVersion,
                    HasUpdate: false,
                    ReleaseUrl: ReleasesPageUrl,
                    ReleaseName: "Chưa có bản Release nào được phát hành trên GitHub",
                    ReleaseNotes: "Kho lưu trữ chưa tạo tag phát hành (v*). Bạn đang dùng phiên bản mới nhất hiện có.",
                    DownloadUrl: null,
                    DownloadAssetName: null,
                    ChecksumUrl: null,
                    PublishedAt: null);
            }

            if (!res.IsSuccessStatusCode)
            {
                throw new DomainValidationException(
                    $"Không thể kiểm tra cập nhật từ GitHub (HTTP {(int)res.StatusCode}).");
            }

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cancellationToken));
            var root = doc.RootElement;

            var tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : currentVersion;
            var htmlUrl = root.TryGetProperty("html_url", out var urlProp) ? urlProp.GetString() : ReleasesPageUrl;
            var releaseName = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : tagName;
            var releaseNotes = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() : null;
            var publishedAt = root.TryGetProperty("published_at", out var pubProp) ? pubProp.GetString() : null;

            string? setupUrl = null;
            string? setupName = null;
            string? exeUrl = null;
            string? exeName = null;
            string? checksumUrl = null;

            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                    var dl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(dl))
                    {
                        continue;
                    }

                    if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase) &&
                        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        setupUrl = dl;
                        setupName = name;
                    }
                    else if (name.Equals("DienChiNhanh.Desktop.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = dl;
                        exeName = name;
                    }
                    else if (name.Contains("SHA256", StringComparison.OrdinalIgnoreCase))
                    {
                        checksumUrl = dl;
                    }
                }
            }

            var latestNormalized = string.IsNullOrWhiteSpace(tagName) ? currentVersion : tagName.Trim();
            var hasUpdate = UpdateVersionHelper.CompareVersions(currentVersion, latestNormalized);

            return new AppVersionCheckResult(
                CurrentVersion: currentVersion,
                LatestVersion: latestNormalized.TrimStart('v', 'V'),
                HasUpdate: hasUpdate,
                ReleaseUrl: htmlUrl ?? ReleasesPageUrl,
                ReleaseName: releaseName,
                ReleaseNotes: releaseNotes,
                DownloadUrl: setupUrl ?? exeUrl,
                DownloadAssetName: setupName ?? exeName,
                ChecksumUrl: checksumUrl,
                PublishedAt: publishedAt);
        }
        catch (DomainValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DomainValidationException($"Không thể kết nối GitHub Releases: {ex.Message}");
        }
    }

    public async Task<AppDownloadUpdateResult> DownloadAndVerifyAsync(
        string downloadUrl,
        string assetName,
        string? checksumUrl,
        bool launchInstaller,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(downloadUrl) ||
            !downloadUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException("Đường dẫn tải bản cập nhật không hợp lệ.");
        }

        var safeName = Path.GetFileName(string.IsNullOrWhiteSpace(assetName) ? "DienChiNhanh-Update.exe" : assetName);
        var updatesDir = Path.Combine(DatabaseConfig.GetConfigDirectory(), "updates");
        Directory.CreateDirectory(updatesDir);
        var targetPath = Path.Combine(updatesDir, safeName);

        using (var res = await SharedHttp.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            res.EnsureSuccessStatusCode();
            await using var remoteStream = await res.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = File.Create(targetPath);
            await remoteStream.CopyToAsync(fileStream, cancellationToken);
        }

        string actualSha;
        await using (var verifyStream = File.OpenRead(targetPath))
        {
            actualSha = await UpdateVersionHelper.ComputeSha256HexAsync(verifyStream, cancellationToken);
        }

        var checksumVerified = false;
        if (!string.IsNullOrWhiteSpace(checksumUrl))
        {
            var sumsRaw = await SharedHttp.GetStringAsync(checksumUrl, cancellationToken);
            var map = UpdateVersionHelper.ParseSha256Sums(sumsRaw);
            if (map.TryGetValue(safeName, out var expectedSha))
            {
                if (!string.Equals(expectedSha, actualSha, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(targetPath);
                    throw new DomainValidationException(
                        $"Kiểm tra SHA-256 thất bại cho tệp '{safeName}'. Bản tải về đã bị xóa để đảm bảo an toàn.");
                }

                checksumVerified = true;
            }
        }

        var launched = false;
        if (launchInstaller)
        {
            if (safeName.Contains("Setup", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = targetPath,
                    UseShellExecute = true
                });
                launched = true;
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{targetPath}\"",
                    UseShellExecute = true
                });
                launched = true;
            }
        }

        return new AppDownloadUpdateResult(
            FilePath: targetPath,
            FileName: safeName,
            Sha256: actualSha,
            ChecksumVerified: checksumVerified,
            Launched: launched);
    }
}
