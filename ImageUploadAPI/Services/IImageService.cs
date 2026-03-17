using ImageUploadAPI.Models;

namespace ImageUploadAPI.Services
{
    /// <summary>
    /// Contract for image storage operations.
    /// </summary>
    public interface IImageService
    {
        /// <summary>
        /// Persist an uploaded image and return metadata about the stored file.
        /// </summary>
        Task<ImageUploadResponse> SaveImageAsync(IFormFile file);

        /// <summary>
        /// Return metadata for every image in the upload folder.
        /// </summary>
        Task<IEnumerable<ImageListItem>> GetAllImagesAsync();

        /// <summary>
        /// Resolve the physical path for a stored image by its file name.
        /// Returns null when the file does not exist.
        /// </summary>
        Task<(string PhysicalPath, string ContentType)?> GetImagePathAsync(string fileName);
    }
}
