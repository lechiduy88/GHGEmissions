using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.IntegrationTests;

public class TestDatabaseFixture : IDisposable
{
    private readonly string _connectionString;
    private bool _disposed = false;

    public TestDatabaseFixture()
    {
        // Use in-memory database for testing
        _connectionString = $"TestDb_Views_{Guid.NewGuid()}";
    }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: _connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // Clean up resources if needed
            }
            _disposed = true;
        }
    }
}
