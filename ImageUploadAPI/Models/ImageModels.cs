namespace ImageUploadAPI.Models
{
    /// <summary>
    /// Response returned after a successful or failed image upload.
    /// </summary>
    public class ImageUploadResponse
    {
        /// <summary>Whether the operation succeeded.</summary>
        public bool Success { get; set; }

        /// <summary>Human-readable message describing the result.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Unique file name stored on the server (null on failure).</summary>
        public string? FileName { get; set; }

        /// <summary>Relative URL to retrieve the stored image.</summary>
        public string? ImageUrl { get; set; }

        /// <summary>Size of the stored file in bytes.</summary>
        public long? FileSizeBytes { get; set; }

        /// <summary>UTC timestamp of upload.</summary>
        public DateTime? UploadedAt { get; set; }
    }

    /// <summary>
    /// Metadata item returned when listing uploaded images.
    /// </summary>
    public class ImageListItem
    {
        public string FileName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// Generic error response body.
    /// </summary>
    public class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string? Detail { get; set; }
    }
}
