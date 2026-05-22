namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for importing activities from Excel file
/// </summary>
public class ImportExcelActivityDto
{
    public int CategoryId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int? LocationId { get; set; }
    public int DataSourceId { get; set; }
    
    /// <summary>
    /// Excel data as JSON array (from frontend XLSX parsing)
    /// Each sheet's data will be sent as separate array
    /// </summary>
    public List<ExcelSheetData> Sheets { get; set; } = new();
    
    /// <summary>
    /// Original Excel file (base64 encoded)
    /// </summary>
    public string? ExcelFileBase64 { get; set; }
    
    /// <summary>
    /// Original Excel filename
    /// </summary>
    public string? ExcelFileName { get; set; }
}

/// <summary>
/// Data from one Excel sheet
/// </summary>
public class ExcelSheetData
{
    public string SheetName { get; set; } = string.Empty;
    public List<ExcelRowData> Rows { get; set; } = new();
}

/// <summary>
/// Data from one Excel row
/// </summary>
public class ExcelRowData
{
    public string? Date { get; set; }
    public string? Vehicle { get; set; }
    public string? FuelType { get; set; }
    public decimal Quantity { get; set; }
    public string? InvoiceNumber { get; set; }
}

/// <summary>
/// Response after importing Excel
/// </summary>
public class ImportExcelResponse
{
    public bool Success { get; set; }
    public int TotalSheets { get; set; }
    public int TotalRows { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal CO2eq { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
    public ActivityDto? CreatedActivity { get; set; }
}
