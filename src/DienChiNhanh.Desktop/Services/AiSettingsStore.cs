using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using DienChiNhanh.Data;
using DienChiNhanh.Data.Services;

namespace DienChiNhanh.Desktop.Services;

public sealed class AiSettingsConfig
{
    public string Provider { get; set; } = GeminiApiHelper.ProviderGemini;

    public string GeminiApiBaseUrl { get; set; } = string.Empty;
    public string GeminiApiKey { get; set; } = string.Empty;
    public string GeminiModel { get; set; } = GeminiApiHelper.DefaultModel;

    public string OpenAiApiBaseUrl { get; set; } = "https://api.xingchiapi.com";
    public string OpenAiApiKey { get; set; } = string.Empty;
    public string OpenAiModel { get; set; } = string.Empty;
    public string OpenAiProtocol { get; set; } = GeminiApiHelper.ProtocolAuto;

    // Giữ tương thích ngược chỉ để đọc tệp ai-config.json cũ rồi di trú sang hồ sơ riêng từng nhà cung cấp
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ApiBaseUrl { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ApiKey { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Model { get; set; }

    public string GetEffectiveBaseUrl(string? provider = null)
    {
        var p = GeminiApiHelper.NormalizeProvider(provider ?? Provider);
        return p == GeminiApiHelper.ProviderOpenAi
            ? (string.IsNullOrWhiteSpace(OpenAiApiBaseUrl) ? "https://api.xingchiapi.com" : OpenAiApiBaseUrl.Trim())
            : GeminiApiBaseUrl.Trim();
    }

    public string GetEffectiveApiKey(string? provider = null)
    {
        var p = GeminiApiHelper.NormalizeProvider(provider ?? Provider);
        if (p == GeminiApiHelper.ProviderOpenAi)
        {
            return OpenAiApiKey.Trim();
        }

        if (!string.IsNullOrWhiteSpace(GeminiApiKey))
        {
            return GeminiApiKey.Trim();
        }

        return Environment.GetEnvironmentVariable("GEMINI_API_KEY")?.Trim() ?? string.Empty;
    }

    public string GetEffectiveModel(string? provider = null)
    {
        var p = GeminiApiHelper.NormalizeProvider(provider ?? Provider);
        if (p == GeminiApiHelper.ProviderOpenAi)
        {
            return OpenAiModel.Trim();
        }

        return string.IsNullOrWhiteSpace(GeminiModel)
            ? GeminiApiHelper.DefaultModel
            : GeminiModel.Trim();
    }

    public string GetEffectiveProtocol(string? provider = null)
    {
        var p = GeminiApiHelper.NormalizeProvider(provider ?? Provider);
        return p == GeminiApiHelper.ProviderOpenAi
            ? GeminiApiHelper.NormalizeProtocol(OpenAiProtocol)
            : GeminiApiHelper.ProtocolGeminiNative;
    }
}

public sealed record AiProviderProfileViewDto(
    string ApiBaseUrl,
    bool HasApiKey,
    string MaskedApiKey,
    string Model,
    string ApiProtocol);

public sealed record AiSettingsViewDto(
    string Provider,
    string ApiBaseUrl,
    bool HasApiKey,
    string MaskedApiKey,
    string Model,
    string ApiProtocol,
    string ConfigPath,
    AiProviderProfileViewDto GeminiProfile,
    AiProviderProfileViewDto OpenAiProfile);

/// <summary>
/// Lưu và đọc cấu hình AI cục bộ theo từng nhà cung cấp tại %LOCALAPPDATA%\DienChiNhanh\ai-config.json.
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
                    return NormalizeAndMigrateLoadedConfig(loaded);
                }
            }
            catch
            {
                // Bỏ qua nếu tệp cấu hình bị hỏng.
            }
        }

        return new AiSettingsConfig();
    }

    public static AiSettingsViewDto LoadView() => BuildView(Load(), GetConfigFilePath());

    public static AiSettingsViewDto BuildView(AiSettingsConfig cfg, string? configPath = null)
    {
        var activeProvider = GeminiApiHelper.NormalizeProvider(cfg.Provider);

        var geminiKey = cfg.GetEffectiveApiKey(GeminiApiHelper.ProviderGemini);
        var geminiProfile = new AiProviderProfileViewDto(
            ApiBaseUrl: cfg.GetEffectiveBaseUrl(GeminiApiHelper.ProviderGemini),
            HasApiKey: !string.IsNullOrWhiteSpace(geminiKey),
            MaskedApiKey: MaskKey(geminiKey),
            Model: cfg.GetEffectiveModel(GeminiApiHelper.ProviderGemini),
            ApiProtocol: GeminiApiHelper.ProtocolGeminiNative);

        var openAiKey = cfg.GetEffectiveApiKey(GeminiApiHelper.ProviderOpenAi);
        var openAiProfile = new AiProviderProfileViewDto(
            ApiBaseUrl: cfg.GetEffectiveBaseUrl(GeminiApiHelper.ProviderOpenAi),
            HasApiKey: !string.IsNullOrWhiteSpace(openAiKey),
            MaskedApiKey: MaskKey(openAiKey),
            Model: cfg.GetEffectiveModel(GeminiApiHelper.ProviderOpenAi),
            ApiProtocol: cfg.GetEffectiveProtocol(GeminiApiHelper.ProviderOpenAi));

        var activeProfile = activeProvider == GeminiApiHelper.ProviderOpenAi ? openAiProfile : geminiProfile;

        return new AiSettingsViewDto(
            Provider: activeProvider,
            ApiBaseUrl: activeProfile.ApiBaseUrl,
            HasApiKey: activeProfile.HasApiKey,
            MaskedApiKey: activeProfile.MaskedApiKey,
            Model: activeProfile.Model,
            ApiProtocol: activeProfile.ApiProtocol,
            ConfigPath: configPath ?? GetConfigFilePath(),
            GeminiProfile: geminiProfile,
            OpenAiProfile: openAiProfile);
    }

    public static AiSettingsViewDto Save(
        string? provider,
        string? apiBaseUrl,
        string? apiKey,
        string? model,
        bool clearKey = false,
        string? apiProtocol = null)
    {
        var current = Load();
        var updated = ApplyUpdate(current, provider, apiBaseUrl, apiKey, model, clearKey, apiProtocol);

        Directory.CreateDirectory(DatabaseConfig.GetConfigDirectory());
        File.WriteAllText(GetConfigFilePath(), JsonSerializer.Serialize(updated, JsonOptions));

        return BuildView(updated, GetConfigFilePath());
    }

    public static AiSettingsConfig ApplyUpdate(
        AiSettingsConfig current,
        string? provider,
        string? apiBaseUrl,
        string? apiKey,
        string? model,
        bool clearKey = false,
        string? apiProtocol = null)
    {
        var nextProvider = string.IsNullOrWhiteSpace(provider)
            ? GeminiApiHelper.NormalizeProvider(current.Provider)
            : GeminiApiHelper.NormalizeProvider(provider);

        var next = new AiSettingsConfig
        {
            Provider = nextProvider,
            GeminiApiBaseUrl = current.GeminiApiBaseUrl,
            GeminiApiKey = current.GeminiApiKey,
            GeminiModel = string.IsNullOrWhiteSpace(current.GeminiModel) ? GeminiApiHelper.DefaultModel : current.GeminiModel.Trim(),
            OpenAiApiBaseUrl = string.IsNullOrWhiteSpace(current.OpenAiApiBaseUrl) ? "https://api.xingchiapi.com" : current.OpenAiApiBaseUrl.Trim(),
            OpenAiApiKey = current.OpenAiApiKey,
            OpenAiModel = current.OpenAiModel,
            OpenAiProtocol = GeminiApiHelper.NormalizeProtocol(current.OpenAiProtocol)
        };

        if (nextProvider == GeminiApiHelper.ProviderOpenAi)
        {
            var rawBase = string.IsNullOrWhiteSpace(apiBaseUrl) ? next.OpenAiApiBaseUrl : apiBaseUrl.Trim();
            next.OpenAiApiBaseUrl = GeminiApiHelper.NormalizeOpenAiBaseUrl(rawBase);
            next.OpenAiApiKey = clearKey
                ? string.Empty
                : string.IsNullOrWhiteSpace(apiKey)
                    ? next.OpenAiApiKey
                    : apiKey.Trim();
            if (model is not null)
            {
                next.OpenAiModel = model.Trim();
            }
            if (!string.IsNullOrWhiteSpace(apiProtocol))
            {
                next.OpenAiProtocol = GeminiApiHelper.NormalizeProtocol(apiProtocol);
            }
        }
        else
        {
            if (apiBaseUrl is not null)
            {
                next.GeminiApiBaseUrl = string.IsNullOrWhiteSpace(apiBaseUrl)
                    ? string.Empty
                    : GeminiApiHelper.NormalizeOpenAiBaseUrl(apiBaseUrl);
            }

            next.GeminiApiKey = clearKey
                ? string.Empty
                : string.IsNullOrWhiteSpace(apiKey)
                    ? next.GeminiApiKey
                    : apiKey.Trim();

            var nextGeminiModel = model is null ? next.GeminiModel : model.Trim();
            next.GeminiModel = string.IsNullOrWhiteSpace(nextGeminiModel)
                ? GeminiApiHelper.DefaultModel
                : nextGeminiModel;
        }

        return next;
    }

    private static AiSettingsConfig NormalizeAndMigrateLoadedConfig(AiSettingsConfig loaded)
    {
        var provider = GeminiApiHelper.NormalizeProvider(loaded.Provider);

        var geminiKey = !string.IsNullOrWhiteSpace(loaded.GeminiApiKey)
            ? loaded.GeminiApiKey.Trim()
            : (provider == GeminiApiHelper.ProviderGemini && !string.IsNullOrWhiteSpace(loaded.ApiKey)
                ? loaded.ApiKey.Trim()
                : string.Empty);

        var geminiModel = !string.IsNullOrWhiteSpace(loaded.GeminiModel)
            ? loaded.GeminiModel.Trim()
            : (provider == GeminiApiHelper.ProviderGemini && !string.IsNullOrWhiteSpace(loaded.Model)
                ? loaded.Model.Trim()
                : GeminiApiHelper.DefaultModel);

        var geminiBaseUrl = !string.IsNullOrWhiteSpace(loaded.GeminiApiBaseUrl)
            ? loaded.GeminiApiBaseUrl.Trim()
            : string.Empty;

        var openAiBaseUrl = !string.IsNullOrWhiteSpace(loaded.OpenAiApiBaseUrl)
            ? loaded.OpenAiApiBaseUrl.Trim()
            : (!string.IsNullOrWhiteSpace(loaded.ApiBaseUrl)
                ? loaded.ApiBaseUrl.Trim()
                : "https://api.xingchiapi.com");

        var openAiKey = !string.IsNullOrWhiteSpace(loaded.OpenAiApiKey)
            ? loaded.OpenAiApiKey.Trim()
            : (provider == GeminiApiHelper.ProviderOpenAi && !string.IsNullOrWhiteSpace(loaded.ApiKey)
                ? loaded.ApiKey.Trim()
                : string.Empty);

        var openAiModel = !string.IsNullOrWhiteSpace(loaded.OpenAiModel)
            ? loaded.OpenAiModel.Trim()
            : (provider == GeminiApiHelper.ProviderOpenAi && !string.IsNullOrWhiteSpace(loaded.Model)
                ? loaded.Model.Trim()
                : string.Empty);

        return new AiSettingsConfig
        {
            Provider = provider,
            GeminiApiBaseUrl = geminiBaseUrl,
            GeminiApiKey = geminiKey,
            GeminiModel = geminiModel,
            OpenAiApiBaseUrl = openAiBaseUrl,
            OpenAiApiKey = openAiKey,
            OpenAiModel = openAiModel,
            OpenAiProtocol = GeminiApiHelper.NormalizeProtocol(loaded.OpenAiProtocol)
        };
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
