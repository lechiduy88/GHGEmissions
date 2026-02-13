using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using GHGEmissions.Application.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace GHGEmissions.Tests.UnitTests;

public class FileStorageServiceTests
{
    private readonly Mock<ILogger<FileStorageService>> _mockLogger;
    private readonly FileStorageService _service;

    public FileStorageServiceTests()
    {
        _mockLogger = new Mock<ILogger<FileStorageService>>();
        _service = new FileStorageService(_mockLogger.Object);
    }

    [Theory]
    [InlineData("test.pdf", true)]
    [InlineData("test.jpg", true)]
    [InlineData("test.jpeg", true)]
    [InlineData("test.png", true)]
    [InlineData("test.xlsx", true)]
    [InlineData("test.xls", true)]
    [InlineData("test.exe", false)]
    [InlineData("test.txt", false)]
    [InlineData("test.doc", false)]
    public void IsValidFileType_WithVariousExtensions_ReturnsExpectedResult(string fileName, bool expected)
    {
        // Arrange
        var mockFile = CreateMockFile(fileName, "application/octet-stream", 1024);

        // Act
        var result = _service.IsValidFileType(mockFile);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1024, 10, true)]                    // 1KB < 10MB
    [InlineData(5 * 1024 * 1024, 10, true)]         // 5MB < 10MB
    [InlineData(10 * 1024 * 1024, 10, true)]        // 10MB = 10MB
    [InlineData(11 * 1024 * 1024, 10, false)]       // 11MB > 10MB
    [InlineData(1024, 1, true)]                     // 1KB < 1MB
    [InlineData(2 * 1024 * 1024, 1, false)]         // 2MB > 1MB
    public void IsValidFileSize_WithVariousSizes_ReturnsExpectedResult(long fileSize, int maxSizeMB, bool expected)
    {
        // Arrange
        var mockFile = CreateMockFile("test.pdf", "application/pdf", fileSize);

        // Act
        var result = _service.IsValidFileSize(mockFile, maxSizeMB);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task SaveFileAsync_WithValidFile_SavesFileAndReturnsPath()
    {
        // Arrange
        var activityId = 1;
        var mockFile = CreateMockFile("test.pdf", "application/pdf", 1024);

        // Act
        var result = await _service.SaveFileAsync(mockFile, activityId);

        // Assert
        Assert.NotNull(result);
        Assert.Contains($"uploads{Path.DirectorySeparatorChar}activity_{activityId}", result);
        Assert.EndsWith(".pdf", result);
    }

    [Fact]
    public async Task SaveFileAsync_WithJpegImage_CompressesAndSavesImage()
    {
        // Arrange
        var activityId = 2;
        var mockFile = CreateMockImageFile("test.jpg", "image/jpeg");

        // Act
        var result = await _service.SaveFileAsync(mockFile, activityId);

        // Assert
        Assert.NotNull(result);
        Assert.Contains($"uploads{Path.DirectorySeparatorChar}activity_{activityId}", result);
        Assert.EndsWith(".jpg", result);
        
        // Verify file was created
        var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", result);
        Assert.True(File.Exists(fullPath));
        
        // Cleanup
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    [Fact]
    public async Task SaveFileAsync_WithPngImage_CompressesAndSavesImage()
    {
        // Arrange
        var activityId = 3;
        var mockFile = CreateMockImageFile("test.png", "image/png");

        // Act
        var result = await _service.SaveFileAsync(mockFile, activityId);

        // Assert
        Assert.NotNull(result);
        Assert.Contains($"uploads{Path.DirectorySeparatorChar}activity_{activityId}", result);
        Assert.EndsWith(".png", result);
        
        // Verify file was created
        var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", result);
        Assert.True(File.Exists(fullPath));
        
        // Cleanup
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    [Fact]
    public async Task SaveFileAsync_WithNonImageFile_SavesWithoutCompression()
    {
        // Arrange
        var activityId = 4;
        var mockFile = CreateMockFile("test.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 2048);

        // Act
        var result = await _service.SaveFileAsync(mockFile, activityId);

        // Assert
        Assert.NotNull(result);
        Assert.Contains($"uploads{Path.DirectorySeparatorChar}activity_{activityId}", result);
        Assert.EndsWith(".xlsx", result);
    }

    private static IFormFile CreateMockFile(string fileName, string contentType, long length)
    {
        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.ContentType).Returns(contentType);
        mockFile.Setup(f => f.Length).Returns(length);
        
        var memoryStream = new MemoryStream();
        mockFile.Setup(f => f.OpenReadStream()).Returns(memoryStream);
        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Callback<Stream, CancellationToken>((stream, token) =>
            {
                var bytes = new byte[length];
                stream.Write(bytes, 0, bytes.Length);
            })
            .Returns(Task.CompletedTask);
        
        return mockFile.Object;
    }

    private static IFormFile CreateMockImageFile(string fileName, string contentType)
    {
        // Create a simple test image
        using var image = new Image<Rgba32>(100, 100);
        
        // Fill with a color
        image.Mutate(x => x.BackgroundColor(Color.Blue));
        
        var memoryStream = new MemoryStream();
        
        if (fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            image.SaveAsPng(memoryStream);
        }
        else if (fileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || 
                 fileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            image.SaveAsJpeg(memoryStream);
        }
        
        memoryStream.Position = 0;
        
        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.ContentType).Returns(contentType);
        mockFile.Setup(f => f.Length).Returns(memoryStream.Length);
        mockFile.Setup(f => f.OpenReadStream()).Returns(() =>
        {
            var newStream = new MemoryStream();
            memoryStream.Position = 0;
            memoryStream.CopyTo(newStream);
            newStream.Position = 0;
            return newStream;
        });
        
        return mockFile.Object;
    }
}
