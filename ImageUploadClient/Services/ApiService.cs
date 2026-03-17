using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;

namespace ImageUploadClient.Services
{
    // ─── DTO types ────────────────────────────────────────────────────────────────

    /// <summary>Response from POST /api/images</summary>
    public class ImageUploadResponse
    {
        [JsonPropertyName("success")]   public bool Success { get; set; }
        [JsonPropertyName("message")]   public string Message { get; set; } = string.Empty;
        [JsonPropertyName("fileName")]  public string? FileName { get; set; }
        [JsonPropertyName("imageUrl")]  public string? ImageUrl { get; set; }
        [JsonPropertyName("fileSizeBytes")] public long? FileSizeBytes { get; set; }
        [JsonPropertyName("uploadedAt")]    public DateTime? UploadedAt { get; set; }
    }

    /// <summary>Single item from GET /api/images</summary>
    public class ImageListItem
    {
        [JsonPropertyName("fileName")]      public string FileName { get; set; } = string.Empty;
        [JsonPropertyName("imageUrl")]      public string ImageUrl { get; set; } = string.Empty;
        [JsonPropertyName("fileSizeBytes")] public long FileSizeBytes { get; set; }
        [JsonPropertyName("uploadedAt")]    public DateTime UploadedAt { get; set; }
        [JsonPropertyName("contentType")]   public string ContentType { get; set; } = string.Empty;
    }

    // ─── Service ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Wraps all HTTP calls to the Image Upload API.
    /// </summary>
    public class ApiService : IDisposable
    {
        private readonly HttpClient _http;

        // Change this if your API runs on a different address.
        private const string BaseAddress = "http://localhost:5000/";

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiService()
        {
            _http = new HttpClient { BaseAddress = new Uri(BaseAddress) };
            // Generous timeout for slow uploads.
            _http.Timeout = TimeSpan.FromSeconds(60);
        }

        // ─── Upload ───────────────────────────────────────────────────────────────

        /// <summary>
        /// POST the chosen image file to the API.
        /// </summary>
        /// <param name="filePath">Absolute path to the local image file.</param>
        /// <param name="progress">Optional progress reporter (0–100).</param>
        /// <param name="cancellationToken">Allows the caller to cancel mid-upload.</param>
        public async Task<ImageUploadResponse> UploadImageAsync(
            string filePath,
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var fileName = Path.GetFileName(filePath);
            var fileBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
            progress?.Report(10);

            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(fileBytes);

            // Determine Content-Type from extension.
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            var mimeType = ext == ".png" ? "image/png" : "image/jpeg";
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(mimeType);

            content.Add(fileContent, "file", fileName);
            progress?.Report(30);

            var response = await _http.PostAsync("api/images", content, cancellationToken);
            progress?.Report(80);

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            progress?.Report(95);

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<ImageUploadResponse>(json, _jsonOpts)
                    ?? throw new InvalidOperationException("Empty response from server.");
                progress?.Report(100);
                return result;
            }

            // Parse error body.
            var errorObj = JsonSerializer.Deserialize<JsonElement>(json, _jsonOpts);
            var detail = errorObj.TryGetProperty("detail", out var d) ? d.GetString() : json;
            throw new HttpRequestException($"Upload failed ({(int)response.StatusCode}): {detail}");
        }

        // ─── Get image bytes ──────────────────────────────────────────────────────

        /// <summary>
        /// Download the raw bytes for a stored image (used to display it in the UI).
        /// </summary>
        public async Task<byte[]> GetImageBytesAsync(string imageUrl,
            CancellationToken cancellationToken = default)
        {
            // imageUrl is like "/api/images/abc.jpg" – strip the leading slash.
            var relative = imageUrl.TrimStart('/');
            return await _http.GetByteArrayAsync(relative, cancellationToken);
        }

        // ─── List ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Fetch metadata for all uploaded images.
        /// </summary>
        public async Task<List<ImageListItem>> GetAllImagesAsync(
            CancellationToken cancellationToken = default)
        {
            var json = await _http.GetStringAsync("api/images", cancellationToken);
            return JsonSerializer.Deserialize<List<ImageListItem>>(json, _jsonOpts) ?? new();
        }

        public void Dispose() => _http.Dispose();
    }
}
