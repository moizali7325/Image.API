using ImageUploadAPI.Models;
using ImageUploadAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageUploadAPI.Controllers
{
    /// <summary>
    /// Endpoints for uploading and retrieving images.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ImagesController : ControllerBase
    {
        private readonly IImageService _imageService;
        private readonly ILogger<ImagesController> _logger;

        public ImagesController(IImageService imageService, ILogger<ImagesController> logger)
        {
            _imageService = imageService;
            _logger = logger;
        }

        // ─── POST ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Upload a single image (JPEG or PNG, max 5 MB).
        /// </summary>
        /// <param name="file">The image file to upload (multipart/form-data).</param>
        /// <returns>Metadata about the stored image.</returns>
        /// <response code="201">Image stored successfully.</response>
        /// <response code="400">Validation failed (wrong type, too large, etc.).</response>
        /// <response code="500">An unexpected server error occurred.</response>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImageUploadResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            try
            {
                var result = await _imageService.SaveImageAsync(file);

                if (!result.Success)
                {
                    _logger.LogWarning("Upload rejected: {Message}", result.Message);
                    return BadRequest(new ErrorResponse { Error = "Validation failed", Detail = result.Message });
                }

                // 201 Created with a Location header pointing to the new resource.
                return CreatedAtAction(
                    nameof(GetImage),
                    new { fileName = result.FileName },
                    result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during image upload.");
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new ErrorResponse { Error = "Internal server error", Detail = ex.Message });
            }
        }

        // ─── GET (all) ────────────────────────────────────────────────────────────

        /// <summary>
        /// Retrieve metadata for all uploaded images.
        /// </summary>
        /// <returns>List of image metadata objects.</returns>
        /// <response code="200">Returns the list (may be empty).</response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ImageListItem>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var images = await _imageService.GetAllImagesAsync();
            return Ok(images);
        }

        // ─── GET (single) ─────────────────────────────────────────────────────────

        /// <summary>
        /// Download a single image by its unique file name.
        /// </summary>
        /// <param name="fileName">The file name returned during upload (e.g. abc123.jpg).</param>
        /// <returns>The raw image bytes.</returns>
        /// <response code="200">The requested image file.</response>
        /// <response code="400">The file name contains invalid characters.</response>
        /// <response code="404">No image found with that name.</response>
        [HttpGet("{fileName}")]
        [Produces("image/jpeg", "image/png", "application/json")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetImage(string fileName)
        {
            // Reject names that look suspicious.
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains(".."))
            {
                return BadRequest(new ErrorResponse { Error = "Invalid file name." });
            }

            var result = await _imageService.GetImagePathAsync(fileName);
            if (result is null)
            {
                return NotFound(new ErrorResponse { Error = $"Image '{fileName}' not found." });
            }

            var (physicalPath, contentType) = result.Value;

            // Stream the file directly from disk — no buffering in memory.
            var imageStream = new FileStream(
                physicalPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            return File(imageStream, contentType, enableRangeProcessing: true);
        }
    }
}
