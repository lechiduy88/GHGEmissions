namespace GHGEmissions.Core.DTOs;

public class DashboardSummaryDto
{
    public decimal TotalCO2eq { get; set; }
    public decimal Scope1 { get; set; }
    public decimal Scope2 { get; set; }
    public decimal Scope3 { get; set; }
    public decimal Scope1Percentage { get; set; }
    public decimal Scope2Percentage { get; set; }
    public decimal Scope3Percentage { get; set; }
    public PeriodDto Period { get; set; } = new();
}

public class PeriodDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
