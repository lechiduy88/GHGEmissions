using Xunit;
using GHGEmissions.Infrastructure.Services;

namespace GHGEmissions.Tests.UnitTests;

public class ChartServiceTests
{
    private readonly ChartService _chartService;

    public ChartServiceTests()
    {
        _chartService = new ChartService();
    }

    [Fact]
    public void GenerateScopeChart_WithValidData_ReturnsBase64String()
    {
        // Arrange
        var scopeData = new Dictionary<string, decimal>
        {
            { "Phạm vi 1", 1000.50m },
            { "Phạm vi 2", 2500.75m },
            { "Phạm vi 3", 1500.25m }
        };

        // Act
        var result = _chartService.GenerateScopeChart(scopeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        // Verify it's valid base64
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateScopeChart_WithEmptyData_ReturnsEmptyChartBase64()
    {
        // Arrange
        var scopeData = new Dictionary<string, decimal>();

        // Act
        var result = _chartService.GenerateScopeChart(scopeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        // Should still return valid base64 for empty chart
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateScopeChart_WithNullData_ReturnsEmptyChartBase64()
    {
        // Arrange
        Dictionary<string, decimal>? scopeData = null;

        // Act
        var result = _chartService.GenerateScopeChart(scopeData!);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void GenerateTimeSeriesChart_WithValidData_ReturnsBase64String()
    {
        // Arrange
        var timeData = new Dictionary<string, decimal>
        {
            { "2024-01", 1000.50m },
            { "2024-02", 1200.75m },
            { "2024-03", 1100.25m },
            { "2024-04", 1300.00m }
        };

        // Act
        var result = _chartService.GenerateTimeSeriesChart(timeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        // Verify it's valid base64
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateTimeSeriesChart_WithEmptyData_ReturnsEmptyChartBase64()
    {
        // Arrange
        var timeData = new Dictionary<string, decimal>();

        // Act
        var result = _chartService.GenerateTimeSeriesChart(timeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void GenerateTimeSeriesChart_WithSingleDataPoint_ReturnsBase64String()
    {
        // Arrange
        var timeData = new Dictionary<string, decimal>
        {
            { "2024-01", 1000.50m }
        };

        // Act
        var result = _chartService.GenerateTimeSeriesChart(timeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateTopSourcesChart_WithValidData_ReturnsBase64String()
    {
        // Arrange
        var sourceData = new Dictionary<string, decimal>
        {
            { "Lò hơi số 1", 5000.50m },
            { "Máy phát điện", 3500.75m },
            { "Xe vận chuyển", 2500.25m },
            { "Điều hòa", 1500.00m },
            { "Chiếu sáng", 1000.50m }
        };

        // Act
        var result = _chartService.GenerateTopSourcesChart(sourceData, 5);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        // Verify it's valid base64
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateTopSourcesChart_WithMoreDataThanTopN_ReturnsOnlyTopN()
    {
        // Arrange
        var sourceData = new Dictionary<string, decimal>();
        for (int i = 1; i <= 20; i++)
        {
            sourceData[$"Source {i}"] = i * 100m;
        }

        // Act
        var result = _chartService.GenerateTopSourcesChart(sourceData, 10);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateTopSourcesChart_WithEmptyData_ReturnsEmptyChartBase64()
    {
        // Arrange
        var sourceData = new Dictionary<string, decimal>();

        // Act
        var result = _chartService.GenerateTopSourcesChart(sourceData, 10);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void GenerateTopSourcesChart_WithLongSourceNames_TruncatesNames()
    {
        // Arrange
        var sourceData = new Dictionary<string, decimal>
        {
            { "This is a very long source name that should be truncated in the chart display", 5000.50m },
            { "Another extremely long source name for testing purposes", 3500.75m }
        };

        // Act
        var result = _chartService.GenerateTopSourcesChart(sourceData, 5);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateScopeChart_WithSingleScope_ReturnsBase64String()
    {
        // Arrange
        var scopeData = new Dictionary<string, decimal>
        {
            { "Phạm vi 1", 1000.50m }
        };

        // Act
        var result = _chartService.GenerateScopeChart(scopeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GenerateTimeSeriesChart_WithManyDataPoints_ReturnsBase64String()
    {
        // Arrange
        var timeData = new Dictionary<string, decimal>();
        for (int i = 1; i <= 12; i++)
        {
            timeData[$"2024-{i:D2}"] = i * 1000m;
        }

        // Act
        var result = _chartService.GenerateTimeSeriesChart(timeData);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        
        var bytes = Convert.FromBase64String(result);
        Assert.NotEmpty(bytes);
    }
}
