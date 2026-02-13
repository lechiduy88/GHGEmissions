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

public class AttachmentsControllerDeleteTests
{
    private readonly Mock<IAttachmentRepository> _mockAttachmentRepo;
    private readonly Mock<IActivityRepository> _mockActivityRepo;
    private readonly Mock<IFileStorageService> _mockFileStorage;
    private readonly Mock<ILogger<AttachmentsController>> _mockLogger;
    private readonly AttachmentsController _controller;

    public AttachmentsControllerDeleteTests()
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

        // Setup user context
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task DeleteAttachment_WithValidId_ReturnsOk()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "/uploads/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.DeleteFileAsync(attachment.FilePath))
            .Returns(Task.CompletedTask);
        _mockAttachmentRepo.Setup(r => r.DeleteAsync(attachment, default))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteAttachment(attachmentId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Contains("Xóa file đính kèm thành công", response.Message);

        // Verify methods were called
        _mockAttachmentRepo.Verify(r => r.GetByIdAsync(attachmentId, default), Times.Once);
        _mockFileStorage.Verify(s => s.DeleteFileAsync(attachment.FilePath), Times.Once);
        _mockAttachmentRepo.Verify(r => r.DeleteAsync(attachment, default), Times.Once);
    }

    [Fact]
    public async Task DeleteAttachment_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var attachmentId = 999;
        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync((Attachment?)null);

        // Act
        var result = await _controller.DeleteAttachment(attachmentId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy file đính kèm", response.Message);

        // Verify delete was not called
        _mockFileStorage.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Never);
        _mockAttachmentRepo.Verify(r => r.DeleteAsync(It.IsAny<Attachment>(), default), Times.Never);
    }

    [Fact]
    public async Task DeleteAttachment_WhenPhysicalFileNotFound_StillDeletesDatabaseRecord()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "/uploads/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.DeleteFileAsync(attachment.FilePath))
            .ThrowsAsync(new FileNotFoundException("File not found"));
        _mockAttachmentRepo.Setup(r => r.DeleteAsync(attachment, default))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteAttachment(attachmentId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        Assert.True(response.Success);

        // Verify database deletion still happened
        _mockAttachmentRepo.Verify(r => r.DeleteAsync(attachment, default), Times.Once);
    }

    [Fact]
    public async Task DeleteAttachment_DeletesBothPhysicalFileAndDatabaseRecord()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "/uploads/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.DeleteFileAsync(attachment.FilePath))
            .Returns(Task.CompletedTask);
        _mockAttachmentRepo.Setup(r => r.DeleteAsync(attachment, default))
            .Returns(Task.CompletedTask);

        // Act
        await _controller.DeleteAttachment(attachmentId);

        // Assert - Verify both operations were called
        _mockFileStorage.Verify(s => s.DeleteFileAsync(attachment.FilePath), Times.Once);
        _mockAttachmentRepo.Verify(r => r.DeleteAsync(attachment, default), Times.Once);
    }

    [Fact]
    public async Task DeleteAttachment_WithException_ReturnsInternalServerError()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "/uploads/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.DeleteFileAsync(attachment.FilePath))
            .ThrowsAsync(new Exception("Unexpected error"));

        // Act
        var result = await _controller.DeleteAttachment(attachmentId);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, statusCodeResult.StatusCode);
        var response = Assert.IsType<ApiResponseDto<object>>(statusCodeResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Đã xảy ra lỗi khi xóa file đính kèm", response.Message);
    }

    [Fact]
    public async Task DeleteAttachment_LogsSuccessfulDeletion()
    {
        // Arrange
        var attachmentId = 1;
        var attachment = new Attachment
        {
            AttachmentId = attachmentId,
            ActivityId = 1,
            FileName = "test.pdf",
            FilePath = "/uploads/test.pdf",
            FileSize = 1024,
            FileType = ".pdf",
            UploadedBy = 1,
            UploadedAt = DateTime.UtcNow
        };

        _mockAttachmentRepo.Setup(r => r.GetByIdAsync(attachmentId, default))
            .ReturnsAsync(attachment);
        _mockFileStorage.Setup(s => s.DeleteFileAsync(attachment.FilePath))
            .Returns(Task.CompletedTask);
        _mockAttachmentRepo.Setup(r => r.DeleteAsync(attachment, default))
            .Returns(Task.CompletedTask);

        // Act
        await _controller.DeleteAttachment(attachmentId);

        // Assert - Verify logging occurred
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Attachment deleted")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
