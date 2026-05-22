using GHGEmissions.Application.Constants;
using GHGEmissions.Application.Services;

namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Strategy for calculating wastewater emissions (GHG-1-09)
/// Calculates based on employee count and working days
/// </summary>
public class WastewaterCalculationStrategy : IEmissionCalculationStrategy
{
    private readonly IEmissionCalculationService _emissionCalculationService;

    public WastewaterCalculationStrategy(IEmissionCalculationService emissionCalculationService)
    {
        _emissionCalculationService = emissionCalculationService;
    }

    public bool CanHandle(int fuelId, int categoryId, string? categoryName = null)
    {
        return fuelId == EmissionConstants.FuelIds.NuocThaiSH;
    }

    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        int nvKhongKTX = context.NvKhongKTX ?? 0;
        int nvOKTX = context.NvOKTX ?? 0;
        int ngayLamViec = context.NgayLamViec ?? 0;
        int ngayOKTX = context.NgayOKTX ?? 0;

        var result = _emissionCalculationService.CalculateNuocThaiSinhHoatEmissions(
            nvKhongKTX,
            nvOKTX,
            ngayLamViec,
            ngayOKTX
        );

        // Update quantity to reflect total employees
        // Note: This is a side effect, consider refactoring if needed
        return result;
    }
}
