using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class VerificationRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly VerificationRepository _repository;

    public VerificationRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new VerificationRepository(_context);
    }

    [Fact]
    public async Task AddAsync_AddsVerification()
    {
        // Arrange
        var verification = new Verification { ActivityId = 1, VerifiedBy = 1, Status = "verified" };
        
        // Act
        var result = await _repository.AddAsync(verification);

        // Assert
        Assert.NotEqual(0, result.VerificationId);
        Assert.Equal("verified", result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsVerification()
    {
        // Arrange
        var verification = new Verification { ActivityId = 1, VerifiedBy = 1, Status = "verified" };
        var added = await _repository.AddAsync(verification);

        // Act
        var result = await _repository.GetByIdAsync(added.VerificationId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(added.VerificationId, result.VerificationId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
