namespace ImageRecognition.API.Models.Dtos;

public record AiLabelDto(string Label, double Confidence);

public record ImageListItemDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    int Width,
    int Height,
    string Status,
    DateTime UploadedAtUtc,
    DateTime? ProcessedAtUtc,
    string? AiSummary
);

public record ImageDetailDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    int Width,
    int Height,
    string Status,
    DateTime UploadedAtUtc,
    DateTime? ProcessedAtUtc,
    int ReprocessCount,
    string? AiSummary,
    List<AiLabelDto> AiLabels,
    string? OcrText,
    double? OcrConfidence,
    string? ErrorMessage
);
