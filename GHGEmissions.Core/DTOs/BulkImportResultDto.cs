namespace GHGEmissions.Core.DTOs;

public class BulkImportResultDto
{
    public int Success { get; set; }
    public int Failed { get; set; }
    public List<string> Errors { get; set; } = new();
}
