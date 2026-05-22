using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Interfaces;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace GHGEmissions.API.Controllers;

/// <summary>
/// Extension methods for ReportsController - Export Summary Report
/// </summary>
public partial class ReportsController
{
    /// <summary>
    /// Export summary report to Excel
    /// </summary>
    /// <param name="year">Year to export</param>
    /// <param name="locationId">Location ID (null for VPIC1 total)</param>
    /// <param name="reportType">Report type: quantity, co2, or both</param>
    /// <returns>Excel file</returns>
    [HttpGet("export-summary")]
    public async Task<IActionResult> ExportSummaryReport(
        [FromQuery] int year,
        [FromQuery] int? locationId = null,
        [FromQuery] string? reportType = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // EPPlus v8 requires license to be set before usage
            ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

            // Default report type to CO2 if not specified
            reportType = reportType ?? "co2";

            // Get location name
            string locationName = "VPIC1";
            if (locationId.HasValue)
            {
                var location = await _context.Locations.FindAsync(new object[] { locationId.Value }, cancellationToken);
                locationName = location?.LocationName ?? "Unknown";
            }

            // Get all activities for the year
            var activities = await _activityRepository.GetActivitiesByYearAsync(year, locationId, cancellationToken);

            // Get all categories
            var categories = await _categoryRepository.GetAllAsync(cancellationToken);

            // Generate Excel file based on report type
            var excelBytes = GenerateSummaryExcel(activities, categories, year, locationName, reportType);

            var reportTypeName = reportType switch
            {
                "quantity" => "Khoi_luong",
                "co2" => "CO2",
                "both" => "Day_du",
                _ => "CO2"
            };

            var fileName = $"Bao_cao_phat_thai_{reportTypeName}_{year}_{locationName.Replace(" ", "_")}.xlsx";

            return File(
                excelBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting summary report for year {Year}, location {LocationId}", year, locationId);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xuất báo cáo",
                new List<string> { ex.Message }
            ));
        }
    }

    private byte[] GenerateSummaryExcel(
        IEnumerable<Core.Entities.Activity> activities,
        IEnumerable<Core.Entities.EmissionCategory> categories,
        int year,
        string locationName,
        string reportType)
    {
        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Báo cáo phát thải");

        // Set default font for entire worksheet
        worksheet.Cells.Style.Font.Name = "Times New Roman";
        worksheet.Cells.Style.Font.Size = 11;

        int currentRow = 1;
        
        // Sort categories by emission source code and exclude GHG-1-02A (Dầu DO lò đúc)
        var categoryList = categories
            .Where(c => !c.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
            .OrderBy(c => 
            {
                if (c.CategoryName.Contains("[") && c.CategoryName.Contains("]"))
                {
                    var start = c.CategoryName.IndexOf("[") + 1;
                    var end = c.CategoryName.IndexOf("]");
                    return c.CategoryName.Substring(start, end - start);
                }
                return c.CategoryName;
            }).ToList();
        
        // Determine data start column based on report type
        bool showTotalColumn = reportType != "quantity"; // Hide total column for quantity reports
        int dataStartCol = showTotalColumn ? 3 : 2;
        
        // Build column structure - expand categories with multiple fuels
        var columnStructure = new List<(int CategoryId, string CategoryName, string CategoryCode, string ScopeName, int? FuelId, string FuelName, string Unit)>();
        
        // Track which categories have multiple fuels for merging
        var categoryColumnRanges = new List<(int StartCol, int EndCol, string CategoryName, string CategoryCode, string ScopeName, string Unit)>();
        
        int currentCol = dataStartCol;
        
        foreach (var category in categoryList)
        {
            var categoryActivities = activities.Where(a => a.CategoryId == category.CategoryId).ToList();
            
            // Extract category code
            var code = "";
            if (category.CategoryName.Contains("[") && category.CategoryName.Contains("]"))
            {
                var start = category.CategoryName.IndexOf("[") + 1;
                var end = category.CategoryName.IndexOf("]");
                code = category.CategoryName.Substring(start, end - start);
            }
            
            // Extract display name
            var displayName = category.CategoryName;
            if (displayName.Contains("]"))
            {
                displayName = displayName.Substring(displayName.IndexOf("]") + 1).Trim();
            }
            
            if (categoryActivities.Any())
            {
                // Group by fuel to see if there are multiple fuels for this category
                var fuelGroups = categoryActivities
                    .GroupBy(a => new { a.FuelId, a.Fuel.FuelName, a.Fuel.Unit })
                    .OrderBy(g => g.Key.FuelName)
                    .ToList();
                
                int startCol = currentCol;
                
                // If category has multiple fuels (like Điều hòa with R22, R410a, etc.), create separate columns
                if (fuelGroups.Count > 1)
                {
                    foreach (var fuelGroup in fuelGroups)
                    {
                        columnStructure.Add((
                            category.CategoryId,
                            displayName,
                            code,
                            category.ScopeName,
                            fuelGroup.Key.FuelId,
                            fuelGroup.Key.FuelName,
                            fuelGroup.Key.Unit
                        ));
                        currentCol++;
                    }
                    
                    // Record range for merging (multiple columns)
                    categoryColumnRanges.Add((
                        startCol,
                        currentCol - 1,
                        displayName,
                        code,
                        category.ScopeName,
                        fuelGroups.First().Key.Unit
                    ));
                }
                else
                {
                    // Single fuel - use the most common one
                    var mostUsedFuel = fuelGroups.FirstOrDefault();
                    if (mostUsedFuel != null)
                    {
                        columnStructure.Add((
                            category.CategoryId,
                            displayName,
                            code,
                            category.ScopeName,
                            mostUsedFuel.Key.FuelId,
                            mostUsedFuel.Key.FuelName,
                            mostUsedFuel.Key.Unit
                        ));
                        
                        // Record range for merging (single column)
                        categoryColumnRanges.Add((
                            currentCol,
                            currentCol,
                            displayName,
                            code,
                            category.ScopeName,
                            mostUsedFuel.Key.Unit
                        ));
                        
                        currentCol++;
                    }
                }
            }
            else
            {
                // No activities - add empty column
                columnStructure.Add((
                    category.CategoryId,
                    displayName,
                    code,
                    category.ScopeName,
                    null,
                    "N/A",
                    ""
                ));
                
                categoryColumnRanges.Add((
                    currentCol,
                    currentCol,
                    displayName,
                    code,
                    category.ScopeName,
                    ""
                ));
                
                currentCol++;
            }
        }
        
        int totalColumns = columnStructure.Count + 2; // +2 for "Nguồn Phát thải" and "TOTAL" column
        int headerEndCol = showTotalColumn ? totalColumns : totalColumns - 1;

        // Row 1: Empty row for logo space
        currentRow++;
        
        // Row 2: Title with yellow background
        int titleStartCol = showTotalColumn ? 2 : 1;
        int titleEndCol = showTotalColumn ? totalColumns : totalColumns - 1;
        worksheet.Cells[currentRow, titleStartCol, currentRow, titleEndCol].Merge = true;
        worksheet.Cells[currentRow, titleStartCol].Value = $"BẢNG TỔNG HỢP PHÁT THẢI KHÍ NHÀ KÍNH NĂM {year} CỦA {locationName.ToUpper()}";
        worksheet.Cells[currentRow, titleStartCol].Style.Font.Bold = true;
        worksheet.Cells[currentRow, titleStartCol].Style.Font.Size = 14;
        worksheet.Cells[currentRow, titleStartCol].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        worksheet.Cells[currentRow, titleStartCol].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        worksheet.Cells[currentRow, titleStartCol].Style.Fill.PatternType = ExcelFillStyle.Solid;
        worksheet.Cells[currentRow, titleStartCol].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 255, 0)); // Yellow
        worksheet.Row(currentRow).Height = 30;
        currentRow += 2;

        // Header Row 1: Fuel type headers (merged for multi-fuel categories)
        worksheet.Cells[currentRow, 1].Value = "Nguồn\nPhát thải";
        worksheet.Cells[currentRow, 1].Style.WrapText = true;
        
        // Column 2 header depends on report type (hide for quantity reports)
        if (showTotalColumn)
        {
            string totalColumnHeader = "TOTAL\nCO2e";
            worksheet.Cells[currentRow, 2].Value = totalColumnHeader;
            worksheet.Cells[currentRow, 2].Style.WrapText = true;
        }
        
        // Merge cells for categories with multiple fuels
        foreach (var range in categoryColumnRanges)
        {
            if (range.StartCol == range.EndCol)
            {
                // Single column - show fuel name and unit
                var column = columnStructure[range.StartCol - dataStartCol];
                
                // For CO2 reports, show tCO2e instead of original unit
                string unitDisplay = reportType == "quantity" ? column.Unit : "tCO2e";
                
                string fuelDisplay = column.FuelName != "N/A" 
                    ? $"{column.FuelName}\n({unitDisplay})" 
                    : "N/A";
                worksheet.Cells[currentRow, range.StartCol].Value = fuelDisplay;
                worksheet.Cells[currentRow, range.StartCol].Style.WrapText = true;
            }
            else
            {
                // Multiple columns - merge and show category fuel type
                // For CO2 reports, show tCO2e instead of original unit
                string unitDisplay = reportType == "quantity" ? range.Unit : "tCO2e";
                
                worksheet.Cells[currentRow, range.StartCol, currentRow, range.EndCol].Merge = true;
                
                // Use category name instead of hardcoded "Môi chất lạnh"
                string mergedHeader = $"{range.CategoryName}\n({unitDisplay})";
                worksheet.Cells[currentRow, range.StartCol].Value = mergedHeader;
                worksheet.Cells[currentRow, range.StartCol].Style.WrapText = true;
            }
        }
        
        // Style header row 1 - Green background
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 11; // Larger font
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180)); // Light green
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            range.Style.Border.BorderAround(ExcelBorderStyle.Thin);
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        worksheet.Row(currentRow).Height = 50; // Taller row
        currentRow++;

        // Header Row 2: Category names (merged for multi-fuel categories)
        worksheet.Cells[currentRow, 1].Value = "Hoạt động";
        if (showTotalColumn)
        {
            worksheet.Cells[currentRow, 2].Value = "";
        }
        
        foreach (var range in categoryColumnRanges)
        {
            if (range.StartCol == range.EndCol)
            {
                // Single column
                worksheet.Cells[currentRow, range.StartCol].Value = range.CategoryName;
                worksheet.Cells[currentRow, range.StartCol].Style.WrapText = true;
            }
            else
            {
                // Multiple columns - merge
                worksheet.Cells[currentRow, range.StartCol, currentRow, range.EndCol].Merge = true;
                worksheet.Cells[currentRow, range.StartCol].Value = range.CategoryName;
                worksheet.Cells[currentRow, range.StartCol].Style.WrapText = true;
            }
        }
        
        // Style header row 2 - Green background
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 11; // Larger font
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180)); // Light green
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        worksheet.Row(currentRow).Height = 40; // Taller row
        currentRow++;

        // Header Row 3: GHG codes (merged for multi-fuel categories)
        worksheet.Cells[currentRow, 1].Value = "Mã\nnguồn phát thải";
        worksheet.Cells[currentRow, 1].Style.WrapText = true;
        if (showTotalColumn)
        {
            worksheet.Cells[currentRow, 2].Value = "";
        }
        
        foreach (var range in categoryColumnRanges)
        {
            if (range.StartCol == range.EndCol)
            {
                // Single column
                worksheet.Cells[currentRow, range.StartCol].Value = range.CategoryCode;
            }
            else
            {
                // Multiple columns - merge
                worksheet.Cells[currentRow, range.StartCol, currentRow, range.EndCol].Merge = true;
                worksheet.Cells[currentRow, range.StartCol].Value = range.CategoryCode;
            }
        }
        
        // Style header row 3 - Green background
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 11; // Larger font
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180)); // Light green
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        worksheet.Row(currentRow).Height = 40; // Taller row
        currentRow++;

        // Header Row 4: Scope names (merged for multi-fuel categories)
        worksheet.Cells[currentRow, 1].Value = "Loại\nPhát thải";
        worksheet.Cells[currentRow, 1].Style.WrapText = true;
        if (showTotalColumn)
        {
            worksheet.Cells[currentRow, 2].Value = "";
        }
        
        foreach (var range in categoryColumnRanges)
        {
            if (range.StartCol == range.EndCol)
            {
                // Single column
                worksheet.Cells[currentRow, range.StartCol].Value = range.ScopeName;
            }
            else
            {
                // Multiple columns - merge
                worksheet.Cells[currentRow, range.StartCol, currentRow, range.EndCol].Merge = true;
                worksheet.Cells[currentRow, range.StartCol].Value = range.ScopeName;
            }
        }
        
        // Style header row 4 - Green background
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 11; // Larger font
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180)); // Light green
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        worksheet.Row(currentRow).Height = 40; // Taller row
        currentRow++;

        // Header Row 5: Individual fuel names (for multi-fuel categories)
        worksheet.Cells[currentRow, 1].Value = "";
        if (showTotalColumn)
        {
            worksheet.Cells[currentRow, 2].Value = "";
        }
        
        int col = dataStartCol;
        foreach (var column in columnStructure)
        {
            // Show individual fuel name only for multi-fuel categories
            var categoryRange = categoryColumnRanges.FirstOrDefault(r => 
                col >= r.StartCol && col <= r.EndCol);
            
            if (categoryRange.StartCol != categoryRange.EndCol)
            {
                // Multi-fuel category - show individual fuel name
                worksheet.Cells[currentRow, col].Value = column.FuelName;
            }
            else
            {
                // Single fuel category - leave empty
                worksheet.Cells[currentRow, col].Value = "";
            }
            col++;
        }
        
        // Style header row 5 - Green background
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 11; // Larger font
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180)); // Light green
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        worksheet.Row(currentRow).Height = 35; // Taller row
        currentRow++;

        // Data preparation - based on report type
        // Key: (Month, CategoryId, FuelId) -> Value
        var monthlyData = new Dictionary<(int Month, int CategoryId, int? FuelId), decimal>();
        var monthlyTotals = new Dictionary<int, decimal>();

        foreach (var activity in activities)
        {
            if (!monthlyTotals.ContainsKey(activity.Month))
            {
                monthlyTotals[activity.Month] = 0;
            }

            // Use Quantity for "quantity" report type, CO2eq for others
            decimal valueToAdd = reportType == "quantity" ? activity.Quantity : (activity.CO2eq ?? 0);
            
            var key = (activity.Month, activity.CategoryId, (int?)activity.FuelId);
            if (!monthlyData.ContainsKey(key))
            {
                monthlyData[key] = 0;
            }
            
            monthlyData[key] += valueToAdd;
            monthlyTotals[activity.Month] += valueToAdd;
        }

        // Monthly data rows
        for (int month = 1; month <= 12; month++)
        {
            worksheet.Cells[currentRow, 1].Value = $"Tháng {month}";
            
            // Only show total column for CO2 reports
            if (showTotalColumn)
            {
                decimal monthTotal = monthlyTotals.ContainsKey(month) ? monthlyTotals[month] : 0;
                if (monthTotal > 0)
                {
                    worksheet.Cells[currentRow, 2].Value = monthTotal;
                    worksheet.Cells[currentRow, 2].Style.Numberformat.Format = "#,##0.00";
                }
                else
                {
                    worksheet.Cells[currentRow, 2].Value = "-";
                }
                worksheet.Cells[currentRow, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            }

            col = dataStartCol;
            foreach (var column in columnStructure)
            {
                var key = (month, column.CategoryId, column.FuelId);
                decimal value = monthlyData.ContainsKey(key) ? monthlyData[key] : 0;

                if (value > 0)
                {
                    worksheet.Cells[currentRow, col].Value = value;
                    worksheet.Cells[currentRow, col].Style.Numberformat.Format = "#,##0.00";
                }
                else
                {
                    worksheet.Cells[currentRow, col].Value = "-";
                }
                worksheet.Cells[currentRow, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                col++;
            }

            // Apply borders
            using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
            {
                foreach (var cell in range)
                {
                    cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                }
            }

            currentRow++;
        }

        // Total row with yellow background
        worksheet.Cells[currentRow, 1].Value = "Tổng";
        worksheet.Cells[currentRow, 1].Style.Font.Bold = true;
        
        // Only show total column for CO2 reports
        if (showTotalColumn)
        {
            decimal grandTotal = monthlyTotals.Values.Sum();
            if (grandTotal > 0)
            {
                worksheet.Cells[currentRow, 2].Value = grandTotal;
                worksheet.Cells[currentRow, 2].Style.Numberformat.Format = "#,##0.00";
            }
            else
            {
                worksheet.Cells[currentRow, 2].Value = "-";
            }
            worksheet.Cells[currentRow, 2].Style.Font.Bold = true;
            worksheet.Cells[currentRow, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
        }

        var categoryTotals = new Dictionary<(int CategoryId, int? FuelId), decimal>();
        col = dataStartCol;
        foreach (var column in columnStructure)
        {
            decimal total = 0;
            for (int month = 1; month <= 12; month++)
            {
                var key = (month, column.CategoryId, column.FuelId);
                if (monthlyData.ContainsKey(key))
                {
                    total += monthlyData[key];
                }
            }

            categoryTotals[(column.CategoryId, column.FuelId)] = total;
            
            if (total > 0)
            {
                worksheet.Cells[currentRow, col].Value = total;
                worksheet.Cells[currentRow, col].Style.Numberformat.Format = "#,##0.00";
            }
            else
            {
                worksheet.Cells[currentRow, col].Value = "-";
            }
            
            worksheet.Cells[currentRow, col].Style.Font.Bold = true;
            worksheet.Cells[currentRow, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            col++;
        }

        // Highlight total row with yellow
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 255, 0)); // Yellow
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        currentRow++;

        // Percentage row (only for CO2 reports)
        if (showTotalColumn)
        {
            decimal grandTotal = monthlyTotals.Values.Sum();
            
            worksheet.Cells[currentRow, 1].Value = "Tỉ lệ";
            worksheet.Cells[currentRow, 1].Style.Font.Bold = true;
            worksheet.Cells[currentRow, 2].Value = "";

            col = dataStartCol;
        foreach (var column in columnStructure)
        {
            var key = (column.CategoryId, column.FuelId);
            if (grandTotal > 0 && categoryTotals.ContainsKey(key))
            {
                decimal percentage = (categoryTotals[key] / grandTotal) * 100;
                if (percentage > 0)
                {
                    worksheet.Cells[currentRow, col].Value = percentage / 100; // Excel will format as percentage
                    worksheet.Cells[currentRow, col].Style.Numberformat.Format = "0.00%";
                }
                else
                {
                    worksheet.Cells[currentRow, col].Value = "";
                }
            }
            else
            {
                worksheet.Cells[currentRow, col].Value = "";
            }
            worksheet.Cells[currentRow, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            col++;
        }

        // Apply borders to percentage row
        using (var range = worksheet.Cells[currentRow, 1, currentRow, headerEndCol])
        {
            foreach (var cell in range)
            {
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
        }
        } // End of if (showTotalColumn) for percentage row

        // Set column widths
        worksheet.Column(1).Width = 18; // Nguồn Phát thải - wider
        if (showTotalColumn)
        {
            worksheet.Column(2).Width = 15; // TOTAL column - wider
            for (int i = 3; i <= headerEndCol; i++)
            {
                worksheet.Column(i).Width = 15; // Data columns - wider
            }
        }
        else
        {
            for (int i = 2; i <= headerEndCol; i++)
            {
                worksheet.Column(i).Width = 15; // Data columns - wider
            }
        }

        return package.GetAsByteArray();
    }
}
