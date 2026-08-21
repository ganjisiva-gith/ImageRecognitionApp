namespace ImageRecognition.API.Services;

public interface IFileStorageService
{
    Task<(string storedFileName, string fullPath)> SaveAsync(IFormFile file, CancellationToken ct = default);
    string GetFullPath(string storedFileName);
    void Delete(string storedFileName);
}
