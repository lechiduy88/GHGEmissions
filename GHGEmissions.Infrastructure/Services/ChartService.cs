using ScottPlot;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Infrastructure.Services;

public class ChartService : IChartService
{
    private const int ChartWidth = 800;
    private const int ChartHeight = 500;

    public string GenerateScopeChart(Dictionary<string, decimal> scopeData)
    {
        if (scopeData == null || !scopeData.Any())
        {
            return GenerateEmptyChart("Không có dữ liệu phát thải");
        }

        var plot = new Plot();
        plot.Title("Phát thải theo Phạm vi");
        plot.Layout.Frameless();

        // Prepare data for pie chart
        var values = scopeData.Values.Select(v => (double)v).ToArray();
        var labels = scopeData.Keys.ToArray();

        // Create pie chart
        var pie = plot.Add.Pie(values);
        pie.ExplodeFraction = 0.05;
        
        // Add labels with percentages
        var total = values.Sum();
        for (int i = 0; i < labels.Length; i++)
        {
            var percentage = total > 0 ? (values[i] / total * 100) : 0;
            pie.Slices[i].Label = $"{labels[i]}\n{values[i]:N0} kg\n({percentage:F1}%)";
            pie.Slices[i].LabelStyle.FontSize = 12;
            pie.Slices[i].LabelStyle.Bold = true;
        }

        // Set colors for scopes
        if (pie.Slices.Count > 0) pie.Slices[0].FillColor = ScottPlot.Color.FromHex("#FF6B6B"); // Red for Scope 1
        if (pie.Slices.Count > 1) pie.Slices[1].FillColor = ScottPlot.Color.FromHex("#4ECDC4"); // Teal for Scope 2
        if (pie.Slices.Count > 2) pie.Slices[2].FillColor = ScottPlot.Color.FromHex("#45B7D1"); // Blue for Scope 3

        plot.ShowLegend();

        return ConvertPlotToBase64(plot);
    }

    public string GenerateTimeSeriesChart(Dictionary<string, decimal> timeData)
    {
        if (timeData == null || !timeData.Any())
        {
            return GenerateEmptyChart("Không có dữ liệu theo thời gian");
        }

        var plot = new Plot();
        plot.Title("Phát thải theo Thời gian");
        plot.XLabel("Kỳ báo cáo");
        plot.YLabel("CO2eq (kg)");

        // Sort by time period
        var sortedData = timeData.OrderBy(kvp => kvp.Key).ToList();
        var positions = Enumerable.Range(0, sortedData.Count).Select(i => (double)i).ToArray();
        var values = sortedData.Select(kvp => (double)kvp.Value).ToArray();
        var labels = sortedData.Select(kvp => kvp.Key).ToArray();

        // Create bar chart
        var bars = plot.Add.Bars(positions, values);
        bars.Color = ScottPlot.Color.FromHex("#4ECDC4");
        
        // Add value labels on top of bars
        for (int i = 0; i < values.Length; i++)
        {
            var text = plot.Add.Text($"{values[i]:N0}", positions[i], values[i]);
            text.LabelFontSize = 10;
            text.LabelBold = true;
            text.LabelAlignment = Alignment.LowerCenter;
            text.OffsetY = 5;
        }

        // Set X axis labels
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
            positions,
            labels
        );
        plot.Axes.Bottom.MajorTickStyle.Length = 0;

        // Rotate labels if there are many
        if (labels.Length > 6)
        {
            plot.Axes.Bottom.TickLabelStyle.Rotation = 45;
            plot.Axes.Bottom.TickLabelStyle.Alignment = Alignment.MiddleLeft;
        }

        // Add grid
        plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#E0E0E0");

        return ConvertPlotToBase64(plot);
    }

    public string GenerateTopSourcesChart(Dictionary<string, decimal> sourceData, int topN = 10)
    {
        if (sourceData == null || !sourceData.Any())
        {
            return GenerateEmptyChart("Không có dữ liệu nguồn phát thải");
        }

        var plot = new Plot();
        plot.Title($"Top {topN} Nguồn Phát thải");
        plot.XLabel("CO2eq (kg)");
        plot.YLabel("Nguồn phát thải");

        // Get top N sources
        var topSources = sourceData
            .OrderByDescending(kvp => kvp.Value)
            .Take(topN)
            .Reverse() // Reverse to show highest at top
            .ToList();

        var positions = Enumerable.Range(0, topSources.Count).Select(i => (double)i).ToArray();
        var values = topSources.Select(kvp => (double)kvp.Value).ToArray();
        var labels = topSources.Select(kvp => kvp.Key).ToArray();

        // Create horizontal bar chart
        var bars = plot.Add.Bars(positions, values);
        bars.Horizontal = true;
        bars.Color = ScottPlot.Color.FromHex("#FF6B6B");

        // Add value labels
        for (int i = 0; i < values.Length; i++)
        {
            var text = plot.Add.Text($"{values[i]:N0}", values[i], positions[i]);
            text.LabelFontSize = 10;
            text.LabelBold = true;
            text.LabelAlignment = Alignment.MiddleLeft;
            text.OffsetX = 5;
        }

        // Set Y axis labels
        plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
            positions,
            labels
        );
        plot.Axes.Left.MajorTickStyle.Length = 0;

        // Truncate long labels
        var maxLabelLength = 30;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].Length > maxLabelLength)
            {
                labels[i] = labels[i].Substring(0, maxLabelLength - 3) + "...";
            }
        }

        // Add grid
        plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#E0E0E0");

        return ConvertPlotToBase64(plot);
    }

    private string ConvertPlotToBase64(Plot plot)
    {
        try
        {
            // Render plot to PNG bytes
            var imageBytes = plot.GetImage(ChartWidth, ChartHeight).GetImageBytes();
            
            // Convert to base64
            return Convert.ToBase64String(imageBytes);
        }
        catch (Exception ex)
        {
            // If chart generation fails, return empty chart
            Console.WriteLine($"Error generating chart: {ex.Message}");
            return GenerateEmptyChart("Lỗi tạo biểu đồ");
        }
    }

    private string GenerateEmptyChart(string message)
    {
        var plot = new Plot();
        plot.Title(message);
        plot.Layout.Frameless();
        
        // Add centered text
        var text = plot.Add.Text(message, 0.5, 0.5);
        text.LabelFontSize = 16;
        text.LabelFontColor = ScottPlot.Color.FromHex("#999999");
        text.LabelAlignment = Alignment.MiddleCenter;

        plot.Axes.SetLimits(0, 1, 0, 1);
        plot.HideGrid();

        return ConvertPlotToBase64(plot);
    }
}
