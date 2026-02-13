using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GHGEmissions.Tests.SeedDataTests;

public class DataSourceSeedDataTest
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void DataSource_SeedData_Should_Contain_Five_DataSources()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var dataSources = context.DataSources.ToList();

        // Assert
        Assert.Equal(5, dataSources.Count);
    }

    [Fact]
    public void DataSource_SeedData_Should_Contain_Required_DataSources()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var expectedDataSources = new[]
        {
            "Đo liên tục",
            "Hóa đơn",
            "Thống kê",
            "Ước tính",
            "Từ nhà cung cấp"
        };

        // Act
        var dataSources = context.DataSources.ToList();
        var dataSourceNames = dataSources.Select(ds => ds.SourceName).ToList();

        // Assert
        foreach (var expectedName in expectedDataSources)
        {
            Assert.Contains(expectedName, dataSourceNames);
        }
    }

    [Fact]
    public void DataSource_DoLienTuc_Should_Have_High_Reliability()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var doLienTuc = context.DataSources.FirstOrDefault(ds => ds.SourceName == "Đo liên tục");

        // Assert
        Assert.NotNull(doLienTuc);
        Assert.Equal("high", doLienTuc.ReliabilityLevel);
        Assert.True(doLienTuc.IsActive);
        Assert.Contains("CEMS", doLienTuc.Description);
    }

    [Fact]
    public void DataSource_HoaDon_Should_Have_High_Reliability()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var hoaDon = context.DataSources.FirstOrDefault(ds => ds.SourceName == "Hóa đơn");

        // Assert
        Assert.NotNull(hoaDon);
        Assert.Equal("high", hoaDon.ReliabilityLevel);
        Assert.True(hoaDon.IsActive);
        Assert.Contains("hóa đơn", hoaDon.Description);
    }

    [Fact]
    public void DataSource_ThongKe_Should_Have_Medium_Reliability()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var thongKe = context.DataSources.FirstOrDefault(ds => ds.SourceName == "Thống kê");

        // Assert
        Assert.NotNull(thongKe);
        Assert.Equal("medium", thongKe.ReliabilityLevel);
        Assert.True(thongKe.IsActive);
        Assert.Contains("thống kê", thongKe.Description);
    }

    [Fact]
    public void DataSource_UocTinh_Should_Have_Low_Reliability()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var uocTinh = context.DataSources.FirstOrDefault(ds => ds.SourceName == "Ước tính");

        // Assert
        Assert.NotNull(uocTinh);
        Assert.Equal("low", uocTinh.ReliabilityLevel);
        Assert.True(uocTinh.IsActive);
        Assert.Contains("ước tính", uocTinh.Description);
    }

    [Fact]
    public void DataSource_TuNhaCungCap_Should_Have_Medium_Reliability()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var tuNhaCungCap = context.DataSources.FirstOrDefault(ds => ds.SourceName == "Từ nhà cung cấp");

        // Assert
        Assert.NotNull(tuNhaCungCap);
        Assert.Equal("medium", tuNhaCungCap.ReliabilityLevel);
        Assert.True(tuNhaCungCap.IsActive);
        Assert.Contains("nhà cung cấp", tuNhaCungCap.Description);
    }

    [Fact]
    public void DataSource_SeedData_Should_Have_Correct_Ids()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var dataSources = context.DataSources.OrderBy(ds => ds.DataSourceId).ToList();

        // Assert
        Assert.Equal(1, dataSources[0].DataSourceId);
        Assert.Equal("Đo liên tục", dataSources[0].SourceName);

        Assert.Equal(2, dataSources[1].DataSourceId);
        Assert.Equal("Hóa đơn", dataSources[1].SourceName);

        Assert.Equal(3, dataSources[2].DataSourceId);
        Assert.Equal("Thống kê", dataSources[2].SourceName);

        Assert.Equal(4, dataSources[3].DataSourceId);
        Assert.Equal("Ước tính", dataSources[3].SourceName);

        Assert.Equal(5, dataSources[4].DataSourceId);
        Assert.Equal("Từ nhà cung cấp", dataSources[4].SourceName);
    }

    [Fact]
    public void DataSource_SeedData_Should_All_Be_Active()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var dataSources = context.DataSources.ToList();

        // Assert
        Assert.All(dataSources, ds => Assert.True(ds.IsActive));
    }

    [Fact]
    public void DataSource_SeedData_Should_Have_CreatedAt_Timestamp()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var expectedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var dataSources = context.DataSources.ToList();

        // Assert
        Assert.All(dataSources, ds => Assert.Equal(expectedDate, ds.CreatedAt));
    }

    [Fact]
    public void DataSource_SeedData_Should_Have_Descriptions()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var dataSources = context.DataSources.ToList();

        // Assert
        Assert.All(dataSources, ds =>
        {
            Assert.NotNull(ds.Description);
            Assert.NotEmpty(ds.Description);
        });
    }

    [Fact]
    public void DataSource_ReliabilityLevels_Should_Be_Valid()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var validLevels = new[] { "high", "medium", "low" };

        // Act
        var dataSources = context.DataSources.ToList();

        // Assert
        Assert.All(dataSources, ds => Assert.Contains(ds.ReliabilityLevel, validLevels));
    }

    [Fact]
    public void DataSource_SeedData_Should_Match_Requirement_6_2()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        // Requirement 6.2: Hệ_thống PHẢI hỗ trợ các nguồn dữ liệu phổ biến:
        // Đo liên tục, Hóa đơn, Thống kê, Ước tính, Từ nhà cung cấp
        var requiredDataSources = new[]
        {
            "Đo liên tục",
            "Hóa đơn",
            "Thống kê",
            "Ước tính",
            "Từ nhà cung cấp"
        };

        // Act
        var dataSources = context.DataSources.Select(ds => ds.SourceName).ToList();

        // Assert
        foreach (var required in requiredDataSources)
        {
            Assert.Contains(required, dataSources);
        }
    }
}
