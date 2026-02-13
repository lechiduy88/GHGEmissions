using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class AuditLogRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuditLogRepository _repository;

    public AuditLogRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new AuditLogRepository(_context);
    }

    [Fact]
    public async Task AddAsync_AddsAuditLog()
    {
        // Arrange
        var log = new AuditLog { UserId = 1, Action = "CREATE", TableAffected = "Activities", RecordId = 1 };
        
        // Act
        var result = await _repository.AddAsync(log);

        // Assert
        Assert.NotEqual(0, result.LogId);
        Assert.Equal("CREATE", result.Action);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsAuditLog()
    {
        // Arrange
        var log = new AuditLog { UserId = 1, Action = "CREATE", TableAffected = "Activities", RecordId = 1 };
        var added = await _repository.AddAsync(log);

        // Act
        var result = await _repository.GetByIdAsync(added.LogId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(added.LogId, result.LogId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
