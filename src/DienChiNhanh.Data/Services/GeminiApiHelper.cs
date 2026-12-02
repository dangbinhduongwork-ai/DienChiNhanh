using System.Text;
using System.Text.Json;

namespace DienChiNhanh.Data.Services;

/// <summary>
/// Helper dùng chung để gọi Google Gemini REST API cho Trợ lý phân tích dữ liệu và OCR ảnh công tơ.
/// </summary>
internal static class GeminiApiHelper
{
    public const string DefaultModel = "gemini-2.5-flash";

    private static readonly HttpClient SharedHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(25)
    };

    public static string? ResolveApiKey(string? explicitKey)
    {
        if (!string.IsNullOrWhiteSpace(explicitKey))
        {
            return explicitKey.Trim();
        }

        var env = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        return string.IsNullOrWhiteSpace(env) ? null : env.Trim();
    }

    public static async Task<(bool Ok, string? Text, string? Error)> GenerateTextAsync(
        string apiKey,
        string? model,
        string prompt,
        CancellationToken cancellationToken)
    {
        var modelName = string.IsNullOrWhiteSpace(model) ? DefaultModel : model.Trim();
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt }
                    }
                }
            }
        };

        return await SendGenerateContentAsync(apiKey, modelName, payload, cancellationToken);
    }

    public static async Task<(bool Ok, string? Text, string? Error)> GenerateVisionAsync(
        string apiKey,
        string? model,
        string prompt,
        string mimeType,
        string base64Data,
        CancellationToken cancellationToken)
    {
        var modelName = string.IsNullOrWhiteSpace(model) ? DefaultModel : model.Trim();
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType,
                                data = StripDataUrlPrefix(base64Data)
                            }
                        }
                    }
                }
            }
        };

        return await SendGenerateContentAsync(apiKey, modelName, payload, cancellationToken);
    }

    private static async Task<(bool Ok, string? Text, string? Error)> SendGenerateContentAsync(
        string apiKey,
        string modelName,
        object payload,
        CancellationToken cancellationToken)
    {
        var url =
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelName)}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            using var res = await SharedHttp.SendAsync(req, cancellationToken);
            var body = await res.Content.ReadAsStringAsync(cancellationToken);

            if (!res.IsSuccessStatusCode)
            {
                return (false, null, $"Gemini API trả về HTTP {(int)res.StatusCode}.");
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.GetArrayLength() == 0)
            {
                return (false, null, "Gemini API không trả về ứng viên nội dung.");
            }

            var first = candidates[0];
            if (!first.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.GetArrayLength() == 0)
            {
                return (false, null, "Phản hồi Gemini thiếu phần nội dung văn bản.");
            }

            var text = parts[0].TryGetProperty("text", out var textProp) ? textProp.GetString() : null;
            return string.IsNullOrWhiteSpace(text)
                ? (false, null, "Phản hồi Gemini rỗng.")
                : (true, text.Trim(), null);
        }
        catch (Exception ex)
        {
            return (false, null, $"Không thể gọi Gemini API: {ex.Message}");
        }
    }

    private static string StripDataUrlPrefix(string raw)
    {
        var idx = raw.IndexOf("base64,", StringComparison.OrdinalIgnoreCase);
        return idx >= 0 ? raw[(idx + 7)..].Trim() : raw.Trim();
    }
}
