namespace ImageRecognition.API.Services;

/// <summary>
/// Stores uploaded images on local disk under FileStorage:RootPath.
/// Swap this out for an IFileStorageService backed by S3 / Azure Blob for cloud deployments.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    public LocalFileStorageService(IConfiguration config, IWebHostEnvironment env)
    {
        var configuredPath = config["FileStorage:RootPath"] ?? "UploadedImages";
        _rootPath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(env.ContentRootPath, configuredPath);

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<(string storedFileName, string fullPath)> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        var extension = Path.GetExtension(file.FileName);
        var storedFileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(_rootPath, storedFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return (storedFileName, fullPath);
    }

    public string GetFullPath(string storedFileName) => Path.Combine(_rootPath, storedFileName);

    public void Delete(string storedFileName)
    {
        var path = GetFullPath(storedFileName);
        if (File.Exists(path)) File.Delete(path);
    }
}
