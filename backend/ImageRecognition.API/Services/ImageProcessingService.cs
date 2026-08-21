using System.Text.Json;
using ImageRecognition.API.Data;
using ImageRecognition.API.Models;
using Microsoft.EntityFrameworkCore;

namespace ImageRecognition.API.Services;

/// <summary>
/// Orchestrates a single image's processing pipeline: runs AI analysis and OCR
/// concurrently, then persists the results. Used for both first-time uploads
/// and the "reprocess" action so both paths share identical logic.
/// </summary>
public class ImageProcessingService : IImageProcessingService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAiAnalysisService _aiService;
    private readonly IOcrService _ocrService;
    private readonly IFileStorageService _storage;
    private readonly ILogger<ImageProcessingService> _logger;

    public ImageProcessingService(
        IServiceScopeFactory scopeFactory,
        IAiAnalysisService aiService,
        IOcrService ocrService,
        IFileStorageService storage,
        ILogger<ImageProcessingService> logger)
    {
        _scopeFactory = scopeFactory;
        _aiService = aiService;
        _ocrService = ocrService;
        _storage = storage;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid imageId, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var record = await db.Images.FirstOrDefaultAsync(i => i.Id == imageId, ct);
        if (record is null) return;

        record.Status = ProcessingStatus.Processing;
        await db.SaveChangesAsync(ct);

        var fullPath = _storage.GetFullPath(record.StoredFileName);

        try
        {
            var aiTask = _aiService.AnalyzeAsync(fullPath, ct);
            var ocrTask = _ocrService.ExtractTextAsync(fullPath, ct);
            await Task.WhenAll(aiTask, ocrTask);

            var ai = await aiTask;
            var ocr = await ocrTask;

            record.AiSummary = ai.Summary;
            record.AiLabelsJson = JsonSerializer.Serialize(ai.Labels);
            record.OcrText = ocr.Text;
            record.OcrConfidence = ocr.Confidence;
            record.Status = ProcessingStatus.Completed;
            record.ErrorMessage = null;
            record.ProcessedAtUtc = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing failed for image {ImageId}", imageId);
            record.Status = ProcessingStatus.Failed;
            record.ErrorMessage = ex.Message;
        }

        await db.SaveChangesAsync(ct);
    }
}
