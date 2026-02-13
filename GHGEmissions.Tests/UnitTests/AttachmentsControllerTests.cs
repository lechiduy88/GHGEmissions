using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class AttachmentsControllerTests
{
    private readonly Mock<IAttachmentRepository> _mockAttachmentRepo;
    private readonly Mock<IActivityRepository> _mockActivityRepo;
    private readonly Mock<IFileStorageService> _mockFileStorage;
    private readonly Mock<ILogger<AttachmentsController>> _mockLogger;
    private readonly AttachmentsController _controller;

    public AttachmentsControllerTests()
    {
        _mockAttachmentRepo = new Mock<IAttachmentRepository>();
        _mockActivityRepo = new Mock<IActivityRepository>();
        _mockFileStorage = new Mock<IFileStorageService>();
        _mockLogger = new Mock<ILogger<AttachmentsController>>();

        _controller = new AttachmentsController(
            _mockAttachmentRepo.Object,
            _mockActivityRepo.Object,
            _mockFileStorage.Object,
            _mockLogger.Object
        );

        // Setup user claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "DataEntry")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };
    }

    [Fact]
    public async Task UploadAttachment_WithValidFile_ReturnsCreatedResult()
    {
        // Arrange
        var activityId = 1;
        var mockFile = CreateMockFile("test.pdf", "application/pdf", 1024);
        var dto = new UploadAttachmentDto { File = mockFile };

        var activity = new Activity { ActivityId = activityId };
        _mockActivityRepo.Setup(r => r.GetByIdAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockFileStorage.Setup(s => s.SaveFileAsync(It.IsAny<IFormFile>(), activityId))
            .ReturnsAsync("uploads/activity_1/test.pdf");

        var attachment = new Attachment
        {
            AttachmentId = 1,
            ActivityId = activityId,
            FileName = "test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow,
            Uploader = new User { Id = 1, UserName = "testuser" }
        };

        _mockAttachmentRepo.Setup(r => r.AddAsync(It.IsAny<Attachment>(), default))
            .ReturnsAsync(attachment);
        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(1, default))
            .ReturnsAsync(attachment);

        // Act
        var result = await _controller.UploadAttachment(activityId, dto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<AttachmentDto>>(createdResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Tải lên file thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("test.pdf", response.Data.FileName);
    }

    [Fact]
    public async Task UploadAttachment_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var activityId = 999;
        var mockFile = CreateMockFile("test.pdf", "application/pdf", 1024);
        var dto = new UploadAttachmentDto { File = mockFile };

        _mockActivityRepo.Setup(r => r.GetByIdAsync(activityId, default))
            .ReturnsAsync((Activity?)null);

        // Act
        var result = await _controller.UploadAttachment(activityId, dto);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<AttachmentDto>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy hoạt động", response.Message);
    }

    // Note: File validation tests (null file, invalid type, too large) are now handled by FluentValidation
    // See UploadAttachmentDtoValidatorTests for comprehensive validation testing

    [Fact]
    public async Task GetAttachments_WithValidActivity_ReturnsAttachmentsList()
    {
        // Arrange
        var activityId = 1;
        var activity = new Activity { ActivityId = activityId };
        
        var attachments = new List<Attachment>
        {
            new Attachment
            {
                AttachmentId = 1,
                ActivityId = activityId,
                FileName = "test1.pdf",
                FileSize = 1024,
                FileType = ".pdf",
                UploadedBy = 1,
                UploadedAt = DateTime.UtcNow,
                Uploader = new User { Id = 1, UserName = "user1" }
            },
            new Attachment
            {
                AttachmentId = 2,
                ActivityId = activityId,
                FileName = "test2.jpg",
                FileSize = 2048,
                FileType = ".jpg",
                UploadedBy = 2,
                UploadedAt = DateTime.UtcNow.AddHours(-1),
                Uploader = new User { Id = 2, UserName = "user2" }
            }
        };

        _mockActivityRepo.Setup(r => r.GetByIdAsync(activityId, default))
            .ReturnsAsync(activity);
        _mockAttachmentRepo.Setup(r => r.GetByActivityAsync(activityId, default))
            .ReturnsAsync(attachments);

        // Act
        var result = await _controller.GetAttachments(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<AttachmentDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Contains("Lấy danh sách file đính kèm thành công", response.Message);
        Assert.NotNull(response.Data);
        
        var attachmentList = response.Data.ToList();
        Assert.Equal(2, attachmentList.Count);
        Assert.Equal("test1.pdf", attachmentList[0].FileName);
        Assert.Equal("test2.jpg", attachmentList[1].FileName);
        Assert.Equal("user1", attachmentList[0].UploadedByName);
        Assert.Equal("user2", attachmentList[1].UploadedByName);
    }

    [Fact]
    public async Task GetAttachments_WithNoAttachments_ReturnsEmptyList()
    {
        // Arrange
        var activityId = 1;
        var activity = new Activity { ActivityId = activityId };

        _mockActivityRepo.Setup(r => r.GetByIdAsync(activityId, default))
            .ReturnsAsync(activity);
        _mockAttachmentRepo.Setup(r => r.GetByActivityAsync(activityId, default))
            .ReturnsAsync(new List<Attachment>());

        // Act
        var result = await _controller.GetAttachments(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<AttachmentDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetAttachments_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var activityId = 999;

        _mockActivityRepo.Setup(r => r.GetByIdAsync(activityId, default))
            .ReturnsAsync((Activity?)null);

        // Act
        var result = await _controller.GetAttachments(activityId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<AttachmentDto>>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy hoạt động", response.Message);
    }

    [Fact]
    public async Task GetAttachment_WithValidId_ReturnsAttachment()
    {
        // Arrange
        var activityId = 1;
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = activityId,
            FileName = "test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow,
            Uploader = new User { Id = 1, UserName = "testuser" }
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);

        // Act
        var result = await _controller.GetAttachment(activityId, attachmentId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<AttachmentDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("test.pdf", response.Data.FileName);
        Assert.Equal("testuser", response.Data.UploadedByName);
    }

    [Fact]
    public async Task GetAttachment_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var activityId = 1;
        var attachmentId = 999;

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync((Attachment?)null);

        // Act
        var result = await _controller.GetAttachment(activityId, attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<AttachmentDto>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file đính kèm", response.Message);
    }

    [Fact]
    public async Task GetAttachment_WithMismatchedActivityId_ReturnsNotFound()
    {
        // Arrange
        var activityId = 1;
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 2, // Different activity ID
            FileName = "test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);

        // Act
        var result = await _controller.GetAttachment(activityId, attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<AttachmentDto>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file đính kèm", response.Message);
    }

    [Fact]
    public async Task DownloadAttachment_WithValidId_ReturnsFileResult()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "uploads/activity_1/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        var fileStream = new MemoryStream(new byte[1024]);
        var contentType = "application/pdf";

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.GetFileAsync(attachment.FilePath))
            .ReturnsAsync((fileStream, contentType));

        // Act
        var result = await _controller.DownloadAttachment(attachmentId);

        // Assert
        var fileResult = Assert.IsType<FileStreamResult>(result);
        Assert.Equal(contentType, fileResult.ContentType);
        Assert.Equal("test.pdf", fileResult.FileDownloadName);
        Assert.NotNull(fileResult.FileStream);
    }

    [Fact]
    public async Task DownloadAttachment_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var attachmentId = 999;

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync((Attachment?)null);

        // Act
        var result = await _controller.DownloadAttachment(attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file đính kèm", response.Message);
    }

    [Fact]
    public async Task DownloadAttachment_WithNonExistentFile_ReturnsNotFound()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "uploads/activity_1/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.GetFileAsync(attachment.FilePath))
            .ReturnsAsync((null!, string.Empty));

        // Act
        var result = await _controller.DownloadAttachment(attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file", response.Message);
    }

    [Fact]
    public async Task DownloadAttachment_WithFileNotFoundException_ReturnsNotFound()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "uploads/activity_1/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.GetFileAsync(attachment.FilePath))
            .ThrowsAsync(new FileNotFoundException("File not found"));

        // Act
        var result = await _controller.DownloadAttachment(attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file", response.Message);
    }

    [Fact]
    public async Task DownloadAttachment_WithException_ReturnsInternalServerError()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "uploads/activity_1/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.GetFileAsync(attachment.FilePath))
            .ThrowsAsync(new Exception("Unexpected error"));

        // Act
        var result = await _controller.DownloadAttachment(attachmentId);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, statusCodeResult.StatusCode);
        var response = Assert.IsType<ApiResponseDto<object>>(statusCodeResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Đã xảy ra lỗi khi tải xuống file", response.Message);
    }

    private static IFormFile CreateMockFile(string fileName, string contentType, long length)
    {
        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.ContentType).Returns(contentType);
        mockFile.Setup(f => f.Length).Returns(length);
        mockFile.Setup(f => f.OpenReadStream()).Returns(new MemoryStream());
        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mockFile.Object;
    }
}
