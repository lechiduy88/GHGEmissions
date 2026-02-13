using Microsoft.AspNetCore.Http;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Service interface for file storage operations
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Save a file to storage
    /// </summary>
    /// <param name="file">File to save</param>
    /// <param name="activityId">Activity ID for organizing files</param>
    /// <returns>File path where the file was saved</returns>
    Task<string> SaveFileAsync(IFormFile file, int activityId);

    /// <summary>
    /// Delete a file from storage
    /// </summary>
    /// <param name="filePath">Path to the file to delete</param>
    Task DeleteFileAsync(string filePath);

    /// <summary>
    /// Get file stream for download
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <returns>File stream and content type</returns>
    Task<(Stream stream, string contentType)> GetFileAsync(string filePath);

    /// <summary>
    /// Validate file type
    /// </summary>
    /// <param name="file">File to validate</param>
    /// <returns>True if file type is allowed</returns>
    bool IsValidFileType(IFormFile file);

    /// <summary>
    /// Validate file size
    /// </summary>
    /// <param name="file">File to validate</param>
    /// <param name="maxSizeInMB">Maximum file size in MB</param>
    /// <returns>True if file size is within limit</returns>
    bool IsValidFileSize(IFormFile file, int maxSizeInMB = 10);
}
