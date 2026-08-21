using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageRecognition.API.Services;

/// <summary>
/// Default, no-API-key-required analyzer. It inspects real pixel data to produce
/// genuinely computed labels (orientation, brightness, dominant colors) so the app
/// works out of the box. Set AiAnalysis:Provider = "OpenAI" (and an API key) in
/// appsettings.json to switch to OpenAiVisionAnalysisService for richer, model-based
/// descriptions instead.
/// </summary>
public class MockAiAnalysisService : IAiAnalysisService
{
    public async Task<AiAnalysisResult> AnalyzeAsync(string imagePath, CancellationToken ct = default)
    {
        using var image = await Image.LoadAsync<Rgba32>(imagePath, ct);

        var labels = new List<AiLabel>();

        var orientation = image.Width == image.Height ? "square" : image.Width > image.Height ? "landscape" : "portrait";
        labels.Add(new AiLabel($"orientation:{orientation}", 1.0));

        using var clone = image.Clone(ctx => ctx.Resize(64, 0));

        double brightnessSum = 0;
        int count = 0;
        var colorBuckets = new Dictionary<string, int>();

        clone.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                foreach (var px in row)
                {
                    brightnessSum += (px.R + px.G + px.B) / 3.0;
                    count++;

                    var bucket = ClassifyColor(px.R, px.G, px.B);
                    colorBuckets[bucket] = colorBuckets.GetValueOrDefault(bucket) + 1;
                }
            }
        });

        var avgBrightness = count > 0 ? brightnessSum / count : 0;
        var brightnessLabel = avgBrightness > 170 ? "bright" : avgBrightness < 85 ? "dark" : "medium-brightness";
        labels.Add(new AiLabel(brightnessLabel, 1.0));

        var topColors = colorBuckets.OrderByDescending(kv => kv.Value).Take(3).ToList();
        foreach (var (color, freq) in topColors)
        {
            labels.Add(new AiLabel($"dominant-color:{color}", count > 0 ? Math.Round((double)freq / count, 2) : 0));
        }

        var topColorNames = string.Join(", ", topColors.Take(2).Select(kv => kv.Key));
        var summary = $"A {orientation} image ({image.Width}x{image.Height}px), predominantly {brightnessLabel}, " +
                       $"with dominant color(s): {topColorNames}.";

        return new AiAnalysisResult(summary, labels);
    }

    private static string ClassifyColor(byte r, byte g, byte b)
    {
        if (r > 200 && g > 200 && b > 200) return "white";
        if (r < 50 && g < 50 && b < 50) return "black";
        if (r > g && r > b) return "red-toned";
        if (g > r && g > b) return "green-toned";
        if (b > r && b > g) return "blue-toned";
        return "neutral-gray";
    }
}
