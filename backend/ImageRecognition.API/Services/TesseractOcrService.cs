using Tesseract;

namespace ImageRecognition.API.Services;

/// <summary>
/// Extracts text from an image using the Tesseract OCR engine.
/// Requires trained language data (e.g. eng.traineddata) in the configured Ocr:TessDataPath folder.
/// </summary>
public class TesseractOcrService : IOcrService
{
    private readonly string _tessDataPath;
    private readonly string _language;
    private readonly ILogger<TesseractOcrService> _logger;

    public TesseractOcrService(IConfiguration config, IWebHostEnvironment env, ILogger<TesseractOcrService> logger)
    {
        var configuredPath = config["Ocr:TessDataPath"] ?? "tessdata";
        _tessDataPath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(env.ContentRootPath, configuredPath);
        _language = config["Ocr:Language"] ?? "eng";
        _logger = logger;
    }

    public Task<OcrResult> ExtractTextAsync(string imagePath, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                using var engine = new TesseractEngine(_tessDataPath, _language, EngineMode.Default);
                using var img = Pix.LoadFromFile(imagePath);
                using var page = engine.Process(img);

                var text = page.GetText()?.Trim() ?? string.Empty;
                var confidence = Math.Round(page.GetMeanConfidence() * 100, 2);

                return new OcrResult(text, confidence);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "OCR extraction failed for {ImagePath}", imagePath);
                return new OcrResult(string.Empty, 0);
            }
        }, ct);
    }
}
