namespace ImageRecognition.API.Services;

public interface IImageProcessingService
{
    Task ProcessAsync(Guid imageId, CancellationToken ct = default);
}
