using System.IO;
using System.Text.Json;
using DienChiNhanh.Data;

namespace DienChiNhanh.Desktop.Services;

public sealed record AiSettingsConfig(
    string GeminiApiKey = "",
    string GeminiModel = "gemini-2.5-flash");

public sealed record AiSettingsViewDto(
    bool HasGeminiApiKey,
    string MaskedGeminiApiKey,
    string GeminiModel,
    string ConfigPath);

/// <summary>
/// Lưu và đọc cấu hình AI cục bộ tại %LOCALAPPDATA%\DienChiNhanh\ai-config.json (không ghi vào Git).
/// </summary>
public static class AiSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string GetConfigFilePath() =>
        Path.Combine(DatabaseConfig.GetConfigDirectory(), "ai-config.json");

    public static AiSettingsConfig Load()
    {
        var path = GetConfigFilePath();
        if (File.Exists(path))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<AiSettingsConfig>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null)
                {
                    return new AiSettingsConfig(
                        GeminiApiKey: loaded.GeminiApiKey?.Trim() ?? string.Empty,
                        GeminiModel: string.IsNullOrWhiteSpace(loaded.GeminiModel)
                            ? "gemini-2.5-flash"
                            : loaded.GeminiModel.Trim());
                }
            }
            catch
            {
                // Bỏ qua nếu tệp cấu hình bị hỏng.
            }
        }

        return new AiSettingsConfig();
    }

    public static AiSettingsViewDto LoadView()
    {
        var cfg = Load();
        var envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var effectiveKey = !string.IsNullOrWhiteSpace(cfg.GeminiApiKey) ? cfg.GeminiApiKey : (envKey ?? string.Empty);

        return new AiSettingsViewDto(
            HasGeminiApiKey: !string.IsNullOrWhiteSpace(effectiveKey),
            MaskedGeminiApiKey: MaskKey(effectiveKey),
            GeminiModel: cfg.GeminiModel,
            ConfigPath: GetConfigFilePath());
    }

    public static AiSettingsViewDto Save(string? geminiApiKey, string? geminiModel, bool clearKey = false)
    {
        var current = Load();
        var nextKey = clearKey
            ? string.Empty
            : string.IsNullOrWhiteSpace(geminiApiKey)
                ? current.GeminiApiKey
                : geminiApiKey.Trim();

        var nextModel = string.IsNullOrWhiteSpace(geminiModel)
            ? current.GeminiModel
            : geminiModel.Trim();

        var next = new AiSettingsConfig(nextKey, nextModel);
        Directory.CreateDirectory(DatabaseConfig.GetConfigDirectory());
        File.WriteAllText(GetConfigFilePath(), JsonSerializer.Serialize(next, JsonOptions));

        return LoadView();
    }

    private static string MaskKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        if (key.Length <= 8)
        {
            return new string('*', key.Length);
        }

        return $"{key[..4]}...{key[^4..]}";
    }
}
