namespace ImageRecognition.API.Models;

public enum ProcessingStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}

public class ImageRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string StoragePath { get; set; } = string.Empty;

    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;

    public string? AiSummary { get; set; }
    public string? AiLabelsJson { get; set; }

    public string? OcrText { get; set; }
    public double? OcrConfidence { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    public int ReprocessCount { get; set; }
}
