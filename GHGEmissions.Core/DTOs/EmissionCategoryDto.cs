namespace GHGEmissions.Core.DTOs;

public class EmissionCategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public string ScopeName { get; set; } = string.Empty;
}
