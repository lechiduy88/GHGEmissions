using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using GHGEmissions.Core.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;

namespace GHGEmissions.Application.Services;

/// <summary>
/// Service for handling file storage operations
/// </summary>
public class FileStorageService : IFileStorageService
{
    private readonly ILogger<FileStorageService> _logger;
    private readonly string _uploadPath;
    private readonly HashSet<string> _allowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png", ".xlsx", ".xls"
    };

    public FileStorageService(ILogger<FileStorageService> logger)
    {
        _logger = logger;
        
        // Set upload path to wwwroot/uploads
        _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        
        // Create directory if it doesn't exist
        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
            _logger.LogInformation("Created upload directory at {UploadPath}", _uploadPath);
        }
    }

    /// <summary>
    /// Save a file to storage
    /// </summary>
    public async Task<string> SaveFileAsync(IFormFile file, int activityId)
    {
        try
        {
            // Create activity-specific subdirectory
            var activityPath = Path.Combine(_uploadPath, $"activity_{activityId}");
            if (!Directory.Exists(activityPath))
            {
                Directory.CreateDirectory(activityPath);
            }

            // Generate unique filename to avoid conflicts
            var fileExtension = Path.GetExtension(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(activityPath, uniqueFileName);

            // Check if file is an image that should be compressed
            if (IsImageFile(fileExtension))
            {
                await SaveCompressedImageAsync(file, filePath, fileExtension);
            }
            else
            {
                // Save non-image files directly
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
            }

            _logger.LogInformation("File saved successfully: {FilePath}", filePath);

            // Return relative path for database storage
            return Path.Combine("uploads", $"activity_{activityId}", uniqueFileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving file {FileName}", file.FileName);
            throw;
        }
    }

    /// <summary>
    /// Delete a file from storage
    /// </summary>
    public async Task DeleteFileAsync(string filePath)
    {
        try
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", filePath);
            
            if (File.Exists(fullPath))
            {
                await Task.Run(() => File.Delete(fullPath));
                _logger.LogInformation("File deleted successfully: {FilePath}", fullPath);
            }
            else
            {
                _logger.LogWarning("File not found for deletion: {FilePath}", fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Get file stream for download
    /// </summary>
    public async Task<(Stream stream, string contentType)> GetFileAsync(string filePath)
    {
        try
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", filePath);
            
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }

            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
            var contentType = GetContentType(filePath);

            return await Task.FromResult((stream, contentType));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting file {FilePath}", filePath);
            throw;
        }
    }

    /// <summary>
    /// Validate file type
    /// </summary>
    public bool IsValidFileType(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        return _allowedExtensions.Contains(extension);
    }

    /// <summary>
    /// Validate file size
    /// </summary>
    public bool IsValidFileSize(IFormFile file, int maxSizeInMB = 10)
    {
        var maxSizeInBytes = maxSizeInMB * 1024 * 1024;
        return file.Length <= maxSizeInBytes;
    }

    /// <summary>
    /// Get content type based on file extension
    /// </summary>
    private string GetContentType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".xls" => "application/vnd.ms-excel",
            _ => "application/octet-stream"
        };
    }

    /// <summary>
    /// Check if file is an image that should be compressed
    /// </summary>
    private bool IsImageFile(string extension)
    {
        var imageExtensions = new[] { ".jpg", ".jpeg", ".png" };
        return imageExtensions.Contains(extension.ToLowerInvariant());
    }

    /// <summary>
    /// Save image with compression
    /// </summary>
    private async Task SaveCompressedImageAsync(IFormFile file, string filePath, string extension)
    {
        using var inputStream = file.OpenReadStream();
        using var image = await Image.LoadAsync(inputStream);

        // Compress and save based on format
        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            var encoder = new PngEncoder
            {
                CompressionLevel = PngCompressionLevel.BestCompression
            };
            await image.SaveAsync(filePath, encoder);
            _logger.LogInformation("PNG image compressed and saved: {FilePath}", filePath);
        }
        else // .jpg or .jpeg
        {
            var encoder = new JpegEncoder
            {
                Quality = 85 // Good balance between quality and file size
            };
            await image.SaveAsync(filePath, encoder);
            _logger.LogInformation("JPEG image compressed and saved: {FilePath}", filePath);
        }
    }
}
