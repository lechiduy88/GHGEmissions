namespace GHGEmissions.Core.DTOs;

public class CreateReportDto
{
    public string Title { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string? Scope { get; set; }
    public string Format { get; set; } = "excel";
}
