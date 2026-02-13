using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class AttachmentRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AttachmentRepository _repository;

    public AttachmentRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new AttachmentRepository(_context);
    }

    [Fact]
    public async Task AddAsync_AddsAttachment()
    {
        // Arrange
        var attachment = new Attachment { ActivityId = 1, FileName = "file1.pdf", FilePath = "/path", FileType = "pdf", UploadedBy = 1 };
        
        // Act
        var result = await _repository.AddAsync(attachment);

        // Assert
        Assert.NotEqual(0, result.AttachmentId);
        Assert.Equal("file1.pdf", result.FileName);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsAttachment()
    {
        // Arrange
        var attachment = new Attachment { ActivityId = 1, FileName = "file1.pdf", FilePath = "/path", FileType = "pdf", UploadedBy = 1 };
        var added = await _repository.AddAsync(attachment);

        // Act
        var result = await _repository.GetByIdAsync(added.AttachmentId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(added.AttachmentId, result.AttachmentId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
