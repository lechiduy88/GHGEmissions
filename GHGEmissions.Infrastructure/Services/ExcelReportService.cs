using OfficeOpenXml;
using OfficeOpenXml.Style;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;
using System.Drawing;

namespace GHGEmissions.Infrastructure.Services;

public class ExcelReportService : IExcelReportService
{
    private readonly ApplicationDbContext _context;
    private readonly IChartService _chartService;
    private readonly string _reportsPath;

    public ExcelReportService(ApplicationDbContext context, IChartService chartService, IConfiguration configuration)
    {
        _context = context;
        _chartService = chartService;
        _reportsPath = configuration["ReportsPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Reports");
        
        // Ensure reports directory exists
        if (!Directory.Exists(_reportsPath))
        {
            Directory.CreateDirectory(_reportsPath);
        }
    }

    public async Task<string> GenerateReportAsync(string period, string? scope, CancellationToken cancellationToken = default)
    {
        // Query activities for the specified period and scope
        var query = _context.Activities
            .Include(a => a.Source)
                .ThenInclude(s => s.Category)
                    .ThenInclude(c => c.Scope)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Include(a => a.Emissions)
            .AsQueryable();

        // Filter by period
        if (DateTime.TryParse(period, out var periodDate))
        {
            query = query.Where(a => a.Period.Year == periodDate.Year && a.Period.Month == periodDate.Month);
        }
        else if (period.Contains("-Q"))
        {
            // Quarter format: "2024-Q1"
            var parts = period.Split("-Q");
            if (parts.Length == 2 && int.TryParse(parts[0], out var year) && int.TryParse(parts[1], out var quarter))
            {
                var startMonth = (quarter - 1) * 3 + 1;
                var endMonth = startMonth + 2;
                query = query.Where(a => a.Period.Year == year && a.Period.Month >= startMonth && a.Period.Month <= endMonth);
            }
        }
        else if (int.TryParse(period, out var year))
        {
            // Year format: "2024"
            query = query.Where(a => a.Period.Year == year);
        }

        // Filter by scope if specified
        if (!string.IsNullOrEmpty(scope) && scope != "all")
        {
            query = query.Where(a => a.Source.Category.Scope.ScopeName == scope);
        }

        var activities = await query.ToListAsync(cancellationToken);

        // Generate Excel file
        var fileName = $"Report_{period}_{scope ?? "all"}_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
        var filePath = Path.Combine(_reportsPath, fileName);

        using (var package = new ExcelPackage())
        {
            // Summary sheet
            CreateSummarySheet(package, activities, period, scope);

            // Details sheet
            CreateDetailsSheet(package, activities);

            // By Source sheet
            CreateBySourceSheet(package, activities);

            // By Fuel sheet
            CreateByFuelSheet(package, activities);

            // Charts sheet
            CreateChartsSheet(package, activities);

            // Save the file
            await package.SaveAsAsync(new FileInfo(filePath), cancellationToken);
        }

        return filePath;
    }

    private void CreateSummarySheet(ExcelPackage package, List<Core.Entities.Activity> activities, string period, string? scope)
    {
        var worksheet = package.Workbook.Worksheets.Add("Tổng quan");

        // Title
        worksheet.Cells["A1"].Value = "BÁO CÁO PHÁT THẢI KHÍ NHÀ KÍNH";
        worksheet.Cells["A1:E1"].Merge = true;
        worksheet.Cells["A1"].Style.Font.Size = 16;
        worksheet.Cells["A1"].Style.Font.Bold = true;
        worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Period and Scope
        worksheet.Cells["A2"].Value = $"Kỳ báo cáo: {period}";
        worksheet.Cells["A2:E2"].Merge = true;
        worksheet.Cells["A2"].Style.Font.Size = 12;
        worksheet.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        worksheet.Cells["A3"].Value = $"Phạm vi: {scope ?? "Tất cả"}";
        worksheet.Cells["A3:E3"].Merge = true;
        worksheet.Cells["A3"].Style.Font.Size = 12;
        worksheet.Cells["A3"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Summary by Scope
        worksheet.Cells["A5"].Value = "TỔNG HỢP THEO PHẠM VI";
        worksheet.Cells["A5:E5"].Merge = true;
        worksheet.Cells["A5"].Style.Font.Bold = true;
        worksheet.Cells["A5"].Style.Fill.PatternType = ExcelFillStyle.Solid;
        worksheet.Cells["A5"].Style.Fill.BackgroundColor.SetColor(Color.LightGray);

        // Headers
        worksheet.Cells["A6"].Value = "Phạm vi";
        worksheet.Cells["B6"].Value = "Số hoạt động";
        worksheet.Cells["C6"].Value = "Tổng CO2eq (kg)";
        worksheet.Cells["D6"].Value = "Tỷ lệ (%)";
        worksheet.Cells["E6"].Value = "Trạng thái kiểm định";

        var headerRange = worksheet.Cells["A6:E6"];
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        headerRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);

        // Calculate totals by scope
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var scopeGroups = activities
            .GroupBy(a => a.Source.Category.Scope.ScopeName)
            .OrderBy(g => g.Key)
            .ToList();

        int row = 7;
        foreach (var group in scopeGroups)
        {
            var scopeCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
            var percentage = totalCO2eq > 0 ? (scopeCO2eq / totalCO2eq * 100) : 0;
            var verifiedCount = group.Count(a => a.Verifications.Any(v => v.Status == "verified"));

            worksheet.Cells[row, 1].Value = group.Key;
            worksheet.Cells[row, 2].Value = group.Count();
            worksheet.Cells[row, 3].Value = scopeCO2eq;
            worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 4].Value = percentage;
            worksheet.Cells[row, 4].Style.Numberformat.Format = "0.00%";
            worksheet.Cells[row, 5].Value = $"{verifiedCount}/{group.Count()} đã kiểm định";

            row++;
        }

        // Total row
        worksheet.Cells[row, 1].Value = "TỔNG CỘNG";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 2].Value = activities.Count;
        worksheet.Cells[row, 2].Style.Font.Bold = true;
        worksheet.Cells[row, 3].Value = totalCO2eq;
        worksheet.Cells[row, 3].Style.Font.Bold = true;
        worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
        worksheet.Cells[row, 4].Value = 1.0;
        worksheet.Cells[row, 4].Style.Font.Bold = true;
        worksheet.Cells[row, 4].Style.Numberformat.Format = "0.00%";

        // Auto-fit columns
        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
    }

    private void CreateDetailsSheet(ExcelPackage package, List<Core.Entities.Activity> activities)
    {
        var worksheet = package.Workbook.Worksheets.Add("Chi tiết hoạt động");

        // Headers
        var headers = new[]
        {
            "STT", "Phạm vi", "Danh mục", "Nguồn phát thải", "Nhiên liệu",
            "Thiết bị/Hoạt động", "Số lượng", "Đơn vị", "CO2eq (kg)",
            "Nguồn dữ liệu", "Kỳ báo cáo", "Trạng thái kiểm định"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        var headerRange = worksheet.Cells[1, 1, 1, headers.Length];
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        headerRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);

        // Data rows
        int row = 2;
        int stt = 1;
        foreach (var activity in activities.OrderBy(a => a.Period).ThenBy(a => a.Source.SourceName))
        {
            var emission = activity.Emissions.FirstOrDefault();
            var verification = activity.Verifications.OrderByDescending(v => v.VerificationDate).FirstOrDefault();

            worksheet.Cells[row, 1].Value = stt++;
            worksheet.Cells[row, 2].Value = activity.Source.Category.Scope.ScopeName;
            worksheet.Cells[row, 3].Value = activity.Source.Category.CategoryName;
            worksheet.Cells[row, 4].Value = activity.Source.SourceName;
            worksheet.Cells[row, 5].Value = activity.Fuel.FuelName;
            worksheet.Cells[row, 6].Value = activity.EquipmentName;
            worksheet.Cells[row, 7].Value = activity.Quantity;
            worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 8].Value = activity.Unit;
            worksheet.Cells[row, 9].Value = emission?.CO2eq ?? 0;
            worksheet.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 10].Value = activity.DataSource.SourceName;
            worksheet.Cells[row, 11].Value = activity.Period.ToString("yyyy-MM");
            worksheet.Cells[row, 12].Value = verification?.Status ?? "Chưa kiểm định";

            row++;
        }

        // Auto-fit columns
        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
    }

    private void CreateBySourceSheet(ExcelPackage package, List<Core.Entities.Activity> activities)
    {
        var worksheet = package.Workbook.Worksheets.Add("Theo nguồn phát thải");

        // Headers
        worksheet.Cells["A1"].Value = "Nguồn phát thải";
        worksheet.Cells["B1"].Value = "Phạm vi";
        worksheet.Cells["C1"].Value = "Danh mục";
        worksheet.Cells["D1"].Value = "Số hoạt động";
        worksheet.Cells["E1"].Value = "Tổng CO2eq (kg)";
        worksheet.Cells["F1"].Value = "Tỷ lệ (%)";

        var headerRange = worksheet.Cells["A1:F1"];
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        headerRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);

        // Group by source
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var sourceGroups = activities
            .GroupBy(a => new
            {
                SourceId = a.SourceId,
                SourceName = a.Source.SourceName,
                Scope = a.Source.Category.Scope.ScopeName,
                Category = a.Source.Category.CategoryName
            })
            .OrderByDescending(g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq)))
            .ToList();

        int row = 2;
        foreach (var group in sourceGroups)
        {
            var sourceCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
            var percentage = totalCO2eq > 0 ? (sourceCO2eq / totalCO2eq * 100) : 0;

            worksheet.Cells[row, 1].Value = group.Key.SourceName;
            worksheet.Cells[row, 2].Value = group.Key.Scope;
            worksheet.Cells[row, 3].Value = group.Key.Category;
            worksheet.Cells[row, 4].Value = group.Count();
            worksheet.Cells[row, 5].Value = sourceCO2eq;
            worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 6].Value = percentage;
            worksheet.Cells[row, 6].Style.Numberformat.Format = "0.00%";

            row++;
        }

        // Auto-fit columns
        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
    }

    private void CreateByFuelSheet(ExcelPackage package, List<Core.Entities.Activity> activities)
    {
        var worksheet = package.Workbook.Worksheets.Add("Theo nhiên liệu");

        // Headers
        worksheet.Cells["A1"].Value = "Nhiên liệu";
        worksheet.Cells["B1"].Value = "Đơn vị";
        worksheet.Cells["C1"].Value = "Tổng số lượng";
        worksheet.Cells["D1"].Value = "Hệ số phát thải";
        worksheet.Cells["E1"].Value = "Tổng CO2eq (kg)";
        worksheet.Cells["F1"].Value = "Tỷ lệ (%)";

        var headerRange = worksheet.Cells["A1:F1"];
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        headerRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);

        // Group by fuel
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var fuelGroups = activities
            .GroupBy(a => new
            {
                FuelId = a.FuelId,
                FuelName = a.Fuel.FuelName,
                Unit = a.Unit,
                EmissionFactor = a.Fuel.EmissionFactor
            })
            .OrderByDescending(g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq)))
            .ToList();

        int row = 2;
        foreach (var group in fuelGroups)
        {
            var totalQuantity = group.Sum(a => a.Quantity);
            var fuelCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
            var percentage = totalCO2eq > 0 ? (fuelCO2eq / totalCO2eq * 100) : 0;

            worksheet.Cells[row, 1].Value = group.Key.FuelName;
            worksheet.Cells[row, 2].Value = group.Key.Unit;
            worksheet.Cells[row, 3].Value = totalQuantity;
            worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 4].Value = group.Key.EmissionFactor;
            worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.0000";
            worksheet.Cells[row, 5].Value = fuelCO2eq;
            worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
            worksheet.Cells[row, 6].Value = percentage;
            worksheet.Cells[row, 6].Style.Numberformat.Format = "0.00%";

            row++;
        }

        // Auto-fit columns
        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
    }

    private void CreateChartsSheet(ExcelPackage package, List<Core.Entities.Activity> activities)
    {
        var worksheet = package.Workbook.Worksheets.Add("Biểu đồ");

        // Title
        worksheet.Cells["A1"].Value = "BIỂU ĐỒ PHÁT THẢI";
        worksheet.Cells["A1:E1"].Merge = true;
        worksheet.Cells["A1"].Style.Font.Size = 16;
        worksheet.Cells["A1"].Style.Font.Bold = true;
        worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Generate scope chart
        var scopeData = activities
            .GroupBy(a => a.Source.Category.Scope.ScopeName)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
            );

        if (scopeData.Any())
        {
            var scopeChartBase64 = _chartService.GenerateScopeChart(scopeData);
            var scopeChartBytes = Convert.FromBase64String(scopeChartBase64);

            worksheet.Cells["A3"].Value = "Biểu đồ Phát thải theo Phạm vi:";
            worksheet.Cells["A3"].Style.Font.Bold = true;
            worksheet.Cells["A3"].Style.Font.Size = 12;

            // Add image to worksheet
            var scopePicture = worksheet.Drawings.AddPicture("ScopeChart", new MemoryStream(scopeChartBytes));
            scopePicture.SetPosition(3, 0, 0, 0); // Row 4, Column A
            scopePicture.SetSize(800, 500);
        }

        // Generate time series chart
        var timeData = activities
            .GroupBy(a => a.Period.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
            );

        if (timeData.Any())
        {
            var timeChartBase64 = _chartService.GenerateTimeSeriesChart(timeData);
            var timeChartBytes = Convert.FromBase64String(timeChartBase64);

            worksheet.Cells["A35"].Value = "Biểu đồ Phát thải theo Thời gian:";
            worksheet.Cells["A35"].Style.Font.Bold = true;
            worksheet.Cells["A35"].Style.Font.Size = 12;

            // Add image to worksheet
            var timePicture = worksheet.Drawings.AddPicture("TimeChart", new MemoryStream(timeChartBytes));
            timePicture.SetPosition(35, 0, 0, 0); // Row 36, Column A
            timePicture.SetSize(800, 500);
        }

        // Generate top sources chart
        var sourceData = activities
            .GroupBy(a => a.Source.SourceName)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
            );

        if (sourceData.Any())
        {
            var topSourcesChartBase64 = _chartService.GenerateTopSourcesChart(sourceData, 10);
            var topSourcesChartBytes = Convert.FromBase64String(topSourcesChartBase64);

            worksheet.Cells["A67"].Value = "Biểu đồ Top 10 Nguồn Phát thải:";
            worksheet.Cells["A67"].Style.Font.Bold = true;
            worksheet.Cells["A67"].Style.Font.Size = 12;

            // Add image to worksheet
            var sourcesPicture = worksheet.Drawings.AddPicture("TopSourcesChart", new MemoryStream(topSourcesChartBytes));
            sourcesPicture.SetPosition(67, 0, 0, 0); // Row 68, Column A
            sourcesPicture.SetSize(800, 500);
        }
    }
}
