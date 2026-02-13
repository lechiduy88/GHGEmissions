namespace GHGEmissions.Core.DTOs;

public class ActivityFilterDto
{
    public string? Scope { get; set; }
    public int? CategoryId { get; set; }
    public int? SourceId { get; set; }
    public int? FuelId { get; set; }
    public DateTime? PeriodFrom { get; set; }
    public DateTime? PeriodTo { get; set; }
    public int? CreatedBy { get; set; }
    public int? DataSourceId { get; set; }
    public string? VerificationStatus { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SortBy { get; set; }
    public string? SortOrder { get; set; } = "desc";
}
