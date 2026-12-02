namespace DienChiNhanh.Data.Models;

public sealed record AiQueryRequest(
    string Question,
    int DefaultYear,
    int DefaultMonth,
    string? GeminiApiKey = null,
    string? GeminiModel = null);

public sealed record AiInsightTableRow(
    string Col1,
    string Col2,
    string Col3,
    string Col4);

public sealed record AiQueryResponse(
    string Answer,
    string EngineMode,
    string DetectedIntent,
    int Year,
    int Month,
    IReadOnlyList<string> TableHeaders,
    IReadOnlyList<AiInsightTableRow> Rows,
    IReadOnlyList<string> SuggestedFollowUps,
    string? Warning = null);

public sealed record MeterOcrRequest(
    string ImageBase64,
    string MimeType,
    int? OldIndex,
    int? PreviousConsumptionKwh = null,
    string? FileName = null,
    string? GeminiApiKey = null,
    string? GeminiModel = null);

public sealed record MeterOcrResult(
    int? DetectedIndex,
    double Confidence,
    string EngineMode,
    string RawText,
    string? AnomalyWarning,
    bool IsSuspicious,
    string Explanation);

public sealed record AppVersionCheckResult(
    string CurrentVersion,
    string LatestVersion,
    bool HasUpdate,
    string ReleaseUrl,
    string? ReleaseName,
    string? ReleaseNotes,
    string? DownloadUrl,
    string? DownloadAssetName,
    string? ChecksumUrl,
    string? PublishedAt);
