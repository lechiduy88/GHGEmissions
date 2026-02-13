using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class ReportRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ReportRepository _repository;

    public ReportRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new ReportRepository(_context);
    }

    [Fact]
    public async Task AddAsync_AddsReport()
    {
        // Arrange
        var report = new Report { Title = "Report 1", Period = "2024-01", GeneratedBy = 1, FilePath = "/path", Format = "pdf" };
        
        // Act
        var result = await _repository.AddAsync(report);

        // Assert
        Assert.NotEqual(0, result.ReportId);
        Assert.Equal("Report 1", result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsReport()
    {
        // Arrange
        var report = new Report { Title = "Report 1", Period = "2024-01", GeneratedBy = 1, FilePath = "/path", Format = "pdf" };
        var added = await _repository.AddAsync(report);

        // Act
        var result = await _repository.GetByIdAsync(added.ReportId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(added.ReportId, result.ReportId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
