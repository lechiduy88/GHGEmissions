namespace GHGEmissions.Core.DTOs;

public class LocationDto
{
    public int LocationId { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    public int DisplayOrder { get; set; }
}
