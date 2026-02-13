using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Services;

public class PdfReportService : IPdfReportService
{
    private readonly ApplicationDbContext _context;
    private readonly IChartService _chartService;
    private readonly string _reportsPath;

    public PdfReportService(ApplicationDbContext context, IChartService chartService, IConfiguration configuration)
    {
        _context = context;
        _chartService = chartService;
        _reportsPath = configuration["ReportsPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Reports");
        
        // Ensure reports directory exists
        if (!Directory.Exists(_reportsPath))
        {
            Directory.CreateDirectory(_reportsPath);
        }

        // Configure QuestPDF license
        QuestPDF.Settings.License = LicenseType.Community;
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
            .Include(a => a.Verifications)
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

        // Generate PDF file
        var fileName = $"Report_{period}_{scope ?? "all"}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
        var filePath = Path.Combine(_reportsPath, fileName);

        // Create PDF document
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header()
                    .Element(c => ComposeHeader(c, period, scope));

                page.Content()
                    .Element(c => ComposeContent(c, activities));

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Trang ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
            });
        }).GeneratePdf(filePath);

        return filePath;
    }

    private void ComposeHeader(IContainer container, string period, string? scope)
    {
        container.Column(column =>
        {
            column.Item().AlignCenter().Text("BÁO CÁO PHÁT THẢI KHÍ NHÀ KÍNH")
                .FontSize(18).Bold().FontColor(Colors.Blue.Darken2);

            column.Item().PaddingTop(5).AlignCenter().Text($"Kỳ báo cáo: {period}")
                .FontSize(12).SemiBold();

            column.Item().AlignCenter().Text($"Phạm vi: {scope ?? "Tất cả"}")
                .FontSize(12).SemiBold();

            column.Item().PaddingTop(5).AlignCenter().Text($"Ngày tạo: {DateTime.Now:dd/MM/yyyy HH:mm}")
                .FontSize(9).Italic();

            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);
        });
    }

    private void ComposeContent(IContainer container, List<Core.Entities.Activity> activities)
    {
        container.Column(column =>
        {
            // Summary section
            column.Item().Element(c => ComposeSummary(c, activities));

            column.Item().PaddingTop(20);

            // By Scope section
            column.Item().Element(c => ComposeByScope(c, activities));

            column.Item().PageBreak();

            // Charts section
            column.Item().Element(c => ComposeCharts(c, activities));

            column.Item().PageBreak();

            // By Source section
            column.Item().Element(c => ComposeBySource(c, activities));

            column.Item().PageBreak();

            // By Fuel section
            column.Item().Element(c => ComposeByFuel(c, activities));

            column.Item().PageBreak();

            // Details section
            column.Item().Element(c => ComposeDetails(c, activities));
        });
    }

    private void ComposeSummary(IContainer container, List<Core.Entities.Activity> activities)
    {
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var totalActivities = activities.Count;
        var verifiedCount = activities.Count(a => a.Verifications.Any(v => v.Status == "verified"));

        container.Column(column =>
        {
            column.Item().Text("TỔNG QUAN").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            column.Item().Row(row =>
            {
                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(col =>
                {
                    col.Item().Text("Tổng phát thải").FontSize(10).SemiBold();
                    col.Item().Text($"{totalCO2eq:N2} kg CO2eq").FontSize(16).Bold().FontColor(Colors.Red.Darken1);
                });

                row.Spacing(10);

                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(col =>
                {
                    col.Item().Text("Số hoạt động").FontSize(10).SemiBold();
                    col.Item().Text($"{totalActivities}").FontSize(16).Bold().FontColor(Colors.Blue.Darken1);
                });

                row.Spacing(10);

                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(col =>
                {
                    col.Item().Text("Đã kiểm định").FontSize(10).SemiBold();
                    col.Item().Text($"{verifiedCount}/{totalActivities}").FontSize(16).Bold().FontColor(Colors.Green.Darken1);
                });
            });
        });
    }

    private void ComposeByScope(IContainer container, List<Core.Entities.Activity> activities)
    {
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var scopeGroups = activities
            .GroupBy(a => a.Source.Category.Scope.ScopeName)
            .OrderBy(g => g.Key)
            .ToList();

        container.Column(column =>
        {
            column.Item().Text("PHÁT THẢI THEO PHẠM VI").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Phạm vi").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Số hoạt động").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("CO2eq (kg)").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Tỷ lệ (%)").SemiBold();
                });

                // Data rows
                foreach (var group in scopeGroups)
                {
                    var scopeCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
                    var percentage = totalCO2eq > 0 ? (scopeCO2eq / totalCO2eq * 100) : 0;

                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(group.Count().ToString());
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{scopeCO2eq:N2}");
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{percentage:N2}%");
                }

                // Total row
                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("TỔNG CỘNG").Bold();
                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(activities.Count.ToString()).Bold();
                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"{totalCO2eq:N2}").Bold();
                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("100.00%").Bold();
            });
        });
    }

    private void ComposeBySource(IContainer container, List<Core.Entities.Activity> activities)
    {
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var sourceGroups = activities
            .GroupBy(a => new
            {
                SourceName = a.Source.SourceName,
                Scope = a.Source.Category.Scope.ScopeName,
                Category = a.Source.Category.CategoryName
            })
            .OrderByDescending(g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq)))
            .Take(10)
            .ToList();

        container.Column(column =>
        {
            column.Item().Text("TOP 10 NGUỒN PHÁT THẢI").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Nguồn phát thải").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Phạm vi").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Danh mục").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Số HĐ").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("CO2eq (kg)").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Tỷ lệ").SemiBold();
                });

                // Data rows
                foreach (var group in sourceGroups)
                {
                    var sourceCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
                    var percentage = totalCO2eq > 0 ? (sourceCO2eq / totalCO2eq * 100) : 0;

                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key.SourceName).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key.Scope).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key.Category).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(group.Count().ToString()).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{sourceCO2eq:N2}").FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{percentage:N2}%").FontSize(9);
                }
            });
        });
    }

    private void ComposeByFuel(IContainer container, List<Core.Entities.Activity> activities)
    {
        var totalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq));
        var fuelGroups = activities
            .GroupBy(a => new
            {
                FuelName = a.Fuel.FuelName,
                Unit = a.Unit,
                EmissionFactor = a.Fuel.EmissionFactor
            })
            .OrderByDescending(g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq)))
            .ToList();

        container.Column(column =>
        {
            column.Item().Text("PHÁT THẢI THEO NHIÊN LIỆU").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Nhiên liệu").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Đơn vị").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Tổng số lượng").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Hệ số PThải").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("CO2eq (kg)").SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Tỷ lệ").SemiBold();
                });

                // Data rows
                foreach (var group in fuelGroups)
                {
                    var totalQuantity = group.Sum(a => a.Quantity);
                    var fuelCO2eq = group.Sum(a => a.Emissions.Sum(e => e.CO2eq));
                    var percentage = totalCO2eq > 0 ? (fuelCO2eq / totalCO2eq * 100) : 0;

                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key.FuelName).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(group.Key.Unit).FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{totalQuantity:N2}").FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{group.Key.EmissionFactor:N4}").FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{fuelCO2eq:N2}").FontSize(9);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{percentage:N2}%").FontSize(9);
                }
            });
        });
    }

    private void ComposeCharts(IContainer container, List<Core.Entities.Activity> activities)
    {
        container.Column(column =>
        {
            column.Item().Text("BIỂU ĐỒ PHÁT THẢI").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            // Scope chart
            var scopeData = activities
                .GroupBy(a => a.Source.Category.Scope.ScopeName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
                );

            if (scopeData.Any())
            {
                column.Item().Text("Biểu đồ Phát thải theo Phạm vi").FontSize(12).SemiBold();
                column.Item().PaddingTop(5);

                var scopeChartBase64 = _chartService.GenerateScopeChart(scopeData);
                var scopeChartBytes = Convert.FromBase64String(scopeChartBase64);

                column.Item().Image(scopeChartBytes).FitWidth();
                column.Item().PaddingTop(20);
            }

            // Time series chart
            var timeData = activities
                .GroupBy(a => a.Period.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
                );

            if (timeData.Any())
            {
                column.Item().Text("Biểu đồ Phát thải theo Thời gian").FontSize(12).SemiBold();
                column.Item().PaddingTop(5);

                var timeChartBase64 = _chartService.GenerateTimeSeriesChart(timeData);
                var timeChartBytes = Convert.FromBase64String(timeChartBase64);

                column.Item().Image(timeChartBytes).FitWidth();
                column.Item().PaddingTop(20);
            }

            // Top sources chart
            var sourceData = activities
                .GroupBy(a => a.Source.SourceName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(a => a.Emissions.Sum(e => e.CO2eq))
                );

            if (sourceData.Any())
            {
                column.Item().Text("Biểu đồ Top 10 Nguồn Phát thải").FontSize(12).SemiBold();
                column.Item().PaddingTop(5);

                var topSourcesChartBase64 = _chartService.GenerateTopSourcesChart(sourceData, 10);
                var topSourcesChartBytes = Convert.FromBase64String(topSourcesChartBase64);

                column.Item().Image(topSourcesChartBytes).FitWidth();
            }
        });
    }

    private void ComposeDetails(IContainer container, List<Core.Entities.Activity> activities)
    {
        container.Column(column =>
        {
            column.Item().Text("CHI TIẾT HOẠT ĐỘNG").FontSize(14).Bold().FontColor(Colors.Blue.Darken1);
            column.Item().PaddingTop(10);

            var sortedActivities = activities.OrderBy(a => a.Period).ThenBy(a => a.Source.SourceName).ToList();

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(25);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("STT").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Phạm vi").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Danh mục").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Nguồn").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Thiết bị").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Nhiên liệu").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Số lượng").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("CO2eq").FontSize(8).SemiBold();
                    header.Cell().Background(Colors.Blue.Lighten3).Padding(3).Text("Kỳ").FontSize(8).SemiBold();
                });

                // Data rows
                int stt = 1;
                foreach (var activity in sortedActivities)
                {
                    var emission = activity.Emissions.FirstOrDefault();

                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(stt.ToString()).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.Source.Category.Scope.ScopeName).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.Source.Category.CategoryName).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.Source.SourceName).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.EquipmentName).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.Fuel.FuelName).FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).AlignRight().Text($"{activity.Quantity:N2}").FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).AlignRight().Text($"{emission?.CO2eq ?? 0:N2}").FontSize(7);
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(activity.Period.ToString("yyyy-MM")).FontSize(7);

                    stt++;
                }
            });
        });
    }
}
