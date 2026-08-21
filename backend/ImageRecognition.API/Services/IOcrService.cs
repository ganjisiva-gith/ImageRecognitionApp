namespace ImageRecognition.API.Services;

public record OcrResult(string Text, double Confidence);

public interface IOcrService
{
    Task<OcrResult> ExtractTextAsync(string imagePath, CancellationToken ct = default);
}
