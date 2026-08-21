namespace ImageRecognition.API.Services;

public record AiLabel(string Label, double Confidence);
public record AiAnalysisResult(string Summary, List<AiLabel> Labels);

public interface IAiAnalysisService
{
    Task<AiAnalysisResult> AnalyzeAsync(string imagePath, CancellationToken ct = default);
}
