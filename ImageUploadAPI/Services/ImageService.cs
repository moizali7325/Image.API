using ImageUploadAPI.Models;
using Microsoft.AspNetCore.StaticFiles;

namespace ImageUploadAPI.Services
{
    /// <summary>
    /// Concrete implementation that stores images in a local folder.
    /// </summary>
    public class ImageService : IImageService
    {
        // ─── Constants ────────────────────────────────────────────────────────────
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };

        private static readonly HashSet<string> AllowedMimeTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg",
                "image/png"
            };

        // ─── Dependencies ─────────────────────────────────────────────────────────
        private readonly string _uploadFolder;
        private readonly ILogger<ImageService> _logger;
        private readonly IWebHostEnvironment _env;

        public ImageService(IWebHostEnvironment env, ILogger<ImageService> logger)
        {
            _env = env;
            _logger = logger;

            // Resolve upload folder relative to the web-root (falls back to ContentRoot).
            _uploadFolder = Path.Combine(env.ContentRootPath, "UploadedImages");

            // Ensure the directory exists when the service is first instantiated.
            if (!Directory.Exists(_uploadFolder))
            {
                Directory.CreateDirectory(_uploadFolder);
                _logger.LogInformation("Created upload folder at {Path}", _uploadFolder);
            }
        }

        // ─── IImageService ────────────────────────────────────────────────────────

        /// <inheritdoc />
        public async Task<ImageUploadResponse> SaveImageAsync(IFormFile file)
        {
            // ── 1. Null / empty guard ──────────────────────────────────────────
            if (file is null || file.Length == 0)
            {
                return Fail("No file was provided or the file is empty.");
            }

            // ── 2. Extension check ────────────────────────────────────────────
            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension))
            {
                return Fail($"File type '{extension}' is not allowed. Accepted types: .jpg, .jpeg, .png");
            }

            // ── 3. MIME-type check (guards against renamed files) ─────────────
            if (!AllowedMimeTypes.Contains(file.ContentType))
            {
                return Fail($"Content-Type '{file.ContentType}' is not allowed.");
            }

            // ── 4. File size check ────────────────────────────────────────────
            if (file.Length > MaxFileSizeBytes)
            {
                return Fail($"File size {file.Length / 1024.0 / 1024.0:F2} MB exceeds the 5 MB limit.");
            }

            // ── 5. Persist the file with a unique name ────────────────────────
            var uniqueFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var destinationPath = Path.Combine(_uploadFolder, uniqueFileName);

            try
            {
                await using var stream = new FileStream(
                    destinationPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 4096,
                    useAsync: true);

                await file.CopyToAsync(stream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save image {FileName}", uniqueFileName);
                return Fail("An error occurred while saving the image.");
            }

            _logger.LogInformation("Saved image {FileName} ({Bytes} bytes)", uniqueFileName, file.Length);

            return new ImageUploadResponse
            {
                Success = true,
                Message = "Image uploaded successfully.",
                FileName = uniqueFileName,
                ImageUrl = $"/api/images/{uniqueFileName}",
                FileSizeBytes = file.Length,
                UploadedAt = DateTime.UtcNow
            };
        }

        /// <inheritdoc />
        public Task<IEnumerable<ImageListItem>> GetAllImagesAsync()
        {
            var provider = new FileExtensionContentTypeProvider();

            var items = Directory
                .EnumerateFiles(_uploadFolder)
                .Where(f =>
                {
                    var ext = Path.GetExtension(f);
                    return AllowedExtensions.Contains(ext);
                })
                .Select(filePath =>
                {
                    var info = new FileInfo(filePath);
                    var fileName = info.Name;

                    // Determine Content-Type from extension.
                    if (!provider.TryGetContentType(fileName, out var contentType))
                        contentType = "application/octet-stream";

                    return new ImageListItem
                    {
                        FileName = fileName,
                        ImageUrl = $"/api/images/{fileName}",
                        FileSizeBytes = info.Length,
                        UploadedAt = info.CreationTimeUtc,
                        ContentType = contentType
                    };
                })
                .OrderByDescending(x => x.UploadedAt);

            return Task.FromResult<IEnumerable<ImageListItem>>(items);
        }

        /// <inheritdoc />
        public Task<(string PhysicalPath, string ContentType)?> GetImagePathAsync(string fileName)
        {
            // Sanitize: reject any path-traversal attempts.
            var safeFileName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeFileName))
                return Task.FromResult<(string, string)?>(null);

            var filePath = Path.Combine(_uploadFolder, safeFileName);

            if (!File.Exists(filePath))
                return Task.FromResult<(string, string)?>(null);

            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(safeFileName, out var contentType))
                contentType = "application/octet-stream";

            return Task.FromResult<(string, string)?>((filePath, contentType));
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private static ImageUploadResponse Fail(string message) =>
            new() { Success = false, Message = message };
    }
}
