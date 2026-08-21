using System.Text.Json;
using ImageRecognition.API.Data;
using ImageRecognition.API.Models;
using ImageRecognition.API.Models.Dtos;
using ImageRecognition.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;

namespace ImageRecognition.API.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly IImageProcessingService _processor;

    private static readonly string[] AllowedContentTypes =
    {
        "image/jpeg", "image/png", "image/webp", "image/bmp", "image/gif", "image/tiff"
    };

    public ImagesController(AppDbContext db, IFileStorageService storage, IImageProcessingService processor)
    {
        _db = db;
        _storage = storage;
        _processor = processor;
    }

    // POST /api/images/upload  (multipart/form-data, field name "file")
    [HttpPost("upload")]
    [RequestSizeLimit(25_000_000)]
    public async Task<ActionResult<ImageDetailDto>> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file was provided.");

        if (!AllowedContentTypes.Contains(file.ContentType))
            return BadRequest("Unsupported file type. Allowed: jpg, png, webp, bmp, gif, tiff.");

        var (storedFileName, fullPath) = await _storage.SaveAsync(file, ct);

        int width, height;
        try
        {
            using var image = await Image.LoadAsync(fullPath, ct);
            width = image.Width;
            height = image.Height;
        }
        catch
        {
            _storage.Delete(storedFileName);
            return BadRequest("The uploaded file is not a valid image.");
        }

        var record = new ImageRecord
        {
            OriginalFileName = file.FileName,
            StoredFileName = storedFileName,
            ContentType = file.ContentType,
            FileSizeBytes = file.Length,
            Width = width,
            Height = height,
            StoragePath = storedFileName,
            Status = ProcessingStatus.Pending
        };

        _db.Images.Add(record);
        await _db.SaveChangesAsync(ct);

        await _processor.ProcessAsync(record.Id, ct);

        await _db.Entry(record).ReloadAsync(ct);
        return Ok(ToDetailDto(record));
    }

    // GET /api/images?page=1&pageSize=20
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ImageListItemDto>>> GetHistory(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await _db.Images
            .OrderByDescending(i => i.UploadedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new ImageListItemDto(
                i.Id, i.OriginalFileName, i.ContentType, i.FileSizeBytes,
                i.Width, i.Height, i.Status.ToString(), i.UploadedAtUtc, i.ProcessedAtUtc, i.AiSummary))
            .ToListAsync(ct);

        var total = await _db.Images.CountAsync(ct);
        Response.Headers.Append("X-Total-Count", total.ToString());

        return Ok(items);
    }

    // GET /api/images/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ImageDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var record = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (record is null) return NotFound();
        return Ok(ToDetailDto(record));
    }

    // GET /api/images/{id}/file  -> raw image bytes, used for <img src="...">
    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken ct)
    {
        var record = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (record is null) return NotFound();

        var path = _storage.GetFullPath(record.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();

        var stream = System.IO.File.OpenRead(path);
        return File(stream, record.ContentType);
    }

    // POST /api/images/{id}/reprocess  -> re-runs AI analysis + OCR on the stored file
    [HttpPost("{id:guid}/reprocess")]
    public async Task<ActionResult<ImageDetailDto>> Reprocess(Guid id, CancellationToken ct)
    {
        var record = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (record is null) return NotFound();

        record.ReprocessCount++;
        await _db.SaveChangesAsync(ct);

        await _processor.ProcessAsync(id, ct);

        await _db.Entry(record).ReloadAsync(ct);
        return Ok(ToDetailDto(record));
    }

    // DELETE /api/images/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var record = await _db.Images.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (record is null) return NotFound();

        _storage.Delete(record.StoredFileName);
        _db.Images.Remove(record);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static ImageDetailDto ToDetailDto(ImageRecord r)
    {
        var labels = string.IsNullOrWhiteSpace(r.AiLabelsJson)
            ? new List<AiLabelDto>()
            : JsonSerializer.Deserialize<List<AiLabelDto>>(r.AiLabelsJson) ?? new List<AiLabelDto>();

        return new ImageDetailDto(
            r.Id, r.OriginalFileName, r.ContentType, r.FileSizeBytes, r.Width, r.Height,
            r.Status.ToString(), r.UploadedAtUtc, r.ProcessedAtUtc, r.ReprocessCount,
            r.AiSummary, labels, r.OcrText, r.OcrConfidence, r.ErrorMessage);
    }
}
