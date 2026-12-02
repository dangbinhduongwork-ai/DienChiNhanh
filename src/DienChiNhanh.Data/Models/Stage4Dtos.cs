namespace DienChiNhanh.Data.Models;

public sealed record AiQueryRequest(
    string Question,
    int DefaultYear,
    int DefaultMonth,
    string? GeminiApiKey = null,
    string? GeminiModel = null,
    string? AiProvider = null,
    string? AiApiBaseUrl = null,
    string? AiProtocol = null);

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

public sealed record AiModelsRequest(
    string Provider,
    string? ApiBaseUrl = null,
    string? ApiKey = null);

public sealed record AiModelsResponse(
    string Provider,
    string EndpointUsed,
    IReadOnlyList<string> Models,
    string? RecommendedModel = null);

public sealed record AiConnectionTestRequest(
    string Provider,
    string? ApiBaseUrl = null,
    string? ApiKey = null,
    string? Model = null,
    string? ApiProtocol = null);

public sealed record AiConnectionTestResponse(
    bool Ok,
    string Provider,
    string EndpointUsed,
    string ProtocolUsed,
    string ModelUsed,
    long LatencyMs,
    string? ReplyPreview,
    string? Error);

public sealed record MeterOcrRequest(
    string ImageBase64,
    string MimeType,
    int? OldIndex,
    int? PreviousConsumptionKwh = null,
    string? FileName = null,
    string? GeminiApiKey = null,
    string? GeminiModel = null,
    string? AiProvider = null,
    string? AiApiBaseUrl = null,
    string? AiProtocol = null);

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
    string? PublishedAt,
    long? DownloadSizeBytes = null);

public sealed record AppUpdateProgressDto(
    string Stage,
    int Percent,
    long DownloadedBytes,
    long TotalBytes,
    string Message);
