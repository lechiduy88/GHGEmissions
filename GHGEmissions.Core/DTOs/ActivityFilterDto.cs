namespace GHGEmissions.Core.DTOs;

public class ActivityFilterDto
{
    public string? Scope { get; set; }
    public int? CategoryId { get; set; }
    public string? SourceName { get; set; }
    public int? FuelId { get; set; }
    public int? LocationId { get; set; }
    public string? Location { get; set; }
    public int? YearFrom { get; set; }
    public int? MonthFrom { get; set; }
    public int? YearTo { get; set; }
    public int? MonthTo { get; set; }
    public int? CreatedBy { get; set; }
    public int? DataSourceId { get; set; }
    public string? VerificationStatus { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SortBy { get; set; }
    public string? SortOrder { get; set; } = "desc";
}
