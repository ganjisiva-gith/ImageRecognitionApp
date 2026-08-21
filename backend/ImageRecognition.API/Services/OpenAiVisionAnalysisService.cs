using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ImageRecognition.API.Services;

/// <summary>
/// Optional real AI vision analyzer using OpenAI's GPT-4o vision API.
/// Enable by setting AiAnalysis:Provider = "OpenAI" and AiAnalysis:OpenAI:ApiKey
/// (preferably via user-secrets or an environment variable, not committed to source).
/// </summary>
public class OpenAiVisionAnalysisService : IAiAnalysisService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly ILogger<OpenAiVisionAnalysisService> _logger;

    public OpenAiVisionAnalysisService(IHttpClientFactory factory, IConfiguration config, ILogger<OpenAiVisionAnalysisService> logger)
    {
        _http = factory.CreateClient();
        _apiKey = config["AiAnalysis:OpenAI:ApiKey"] ?? string.Empty;
        _model = config["AiAnalysis:OpenAI:Model"] ?? "gpt-4o-mini";
        _logger = logger;
    }

    public async Task<AiAnalysisResult> AnalyzeAsync(string imagePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("OpenAI API key is not configured (AiAnalysis:OpenAI:ApiKey).");

        var bytes = await File.ReadAllBytesAsync(imagePath, ct);
        var base64 = Convert.ToBase64String(bytes);
        var mime = GetMimeType(imagePath);

        var payload = new
        {
            model = _model,
            messages = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "text", text = "Describe this image in 2 sentences, then on a new line list 5 short labels for objects/concepts visible, comma separated, prefixed with 'Labels:'." },
                        new { type = "image_url", image_url = new { url = $"data:{mime};base64,{base64}" } }
                    }
                }
            },
            max_tokens = 300
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;

        var labels = new List<AiLabel>();
        var labelsMarkerIndex = content.IndexOf("Labels:", StringComparison.OrdinalIgnoreCase);
        if (labelsMarkerIndex >= 0)
        {
            var labelsPart = content[(labelsMarkerIndex + "Labels:".Length)..];
            labels = labelsPart.Split(',')
                .Select(s => s.Trim().TrimEnd('.'))
                .Where(s => s.Length > 0)
                .Select(s => new AiLabel(s, 0.8))
                .ToList();
        }

        return new AiAnalysisResult(content.Trim(), labels);
    }

    private static string GetMimeType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        _ => "image/jpeg"
    };
}
