using GHGEmissions.Application.Services;

namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Strategy for calculating emissions based on category name patterns
/// Handles gasoline, LPG, C2H2, CO2, diesel, and material emissions
/// </summary>
public class CategoryBasedCalculationStrategy : IEmissionCalculationStrategy
{
    private readonly IEmissionCalculationService _emissionCalculationService;
    private readonly string _categoryPattern;
    private readonly Func<IEmissionCalculationService, decimal, (decimal, string)> _calculationFunc;

    public CategoryBasedCalculationStrategy(
        IEmissionCalculationService emissionCalculationService,
        string categoryPattern,
        Func<IEmissionCalculationService, decimal, (decimal, string)> calculationFunc)
    {
        _emissionCalculationService = emissionCalculationService;
        _categoryPattern = categoryPattern;
        _calculationFunc = calculationFunc;
    }

    public bool CanHandle(int fuelId, int categoryId, string? categoryName = null)
    {
        if (string.IsNullOrEmpty(categoryName))
            return false;

        return categoryName.Contains(_categoryPattern, StringComparison.OrdinalIgnoreCase);
    }

    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        return _calculationFunc(_emissionCalculationService, context.Quantity);
    }

    // Factory methods for common categories
    public static CategoryBasedCalculationStrategy ForGasoline(IEmissionCalculationService service)
        => new(service, "[GHG-1-05]", (s, q) => s.CalculateGasolineEmissions(q));

    public static CategoryBasedCalculationStrategy ForLPG(IEmissionCalculationService service)
        => new(service, "[GHG-1-01]", (s, q) => s.CalculateLPGEmissions(q));

    public static CategoryBasedCalculationStrategy ForC2H2(IEmissionCalculationService service)
        => new(service, "[GHG-1-03]", (s, q) => s.CalculateC2H2Emissions(q));

    public static CategoryBasedCalculationStrategy ForCO2(IEmissionCalculationService service)
        => new(service, "[GHG-1-08A]", (s, q) => s.CalculateCO2Emissions(q));

    public static CategoryBasedCalculationStrategy ForDieselTruck(IEmissionCalculationService service)
        => new(service, "[GHG-1-06]", (s, q) => s.CalculateDieselTruckEmissions(q));

    public static CategoryBasedCalculationStrategy ForDieselForklift(IEmissionCalculationService service)
        => new(service, "[GHG-1-07]", (s, q) => s.CalculateDieselForkliftEmissions(q));

    public static CategoryBasedCalculationStrategy ForThepNVL(IEmissionCalculationService service)
        => new(service, "[GHG-1-16A]", (s, q) => s.CalculateThepNVLEmissions(q));

    public static CategoryBasedCalculationStrategy ForThepKhac(IEmissionCalculationService service)
        => new(service, "[GHG-1-16B]", (s, q) => s.CalculateThepKhacEmissions(q));

    public static CategoryBasedCalculationStrategy ForNhom(IEmissionCalculationService service)
        => new(service, "[GHG-1-17]", (s, q) => s.CalculateNhomEmissions(q));

    public static CategoryBasedCalculationStrategy ForNhuaPVC(IEmissionCalculationService service)
        => new(service, "[GHG-1-18]", (s, q) => s.CalculateNhuaPVCEmissions(q));

    public static CategoryBasedCalculationStrategy ForNhuaPE(IEmissionCalculationService service)
        => new(service, "[GHG-1-18A3]", (s, q) => s.CalculateNhuaPEEmissions(q));

    public static CategoryBasedCalculationStrategy ForPhanBon(IEmissionCalculationService service)
        => new(service, "[GHG-1-19]", (s, q) => s.CalculatePhanBonEmissions(q));

    public static CategoryBasedCalculationStrategy ForSonNuoc(IEmissionCalculationService service)
        => new(service, "[GHG-1-20A]", (s, q) => s.CalculateSonNuocEmissions(q));

    public static CategoryBasedCalculationStrategy ForSonBot(IEmissionCalculationService service)
        => new(service, "[GHG-1-20B]", (s, q) => s.CalculateSonBotEmissions(q));

    public static CategoryBasedCalculationStrategy ForAxitH2SO4(IEmissionCalculationService service)
        => new(service, "[GHG-1-21]", (s, q) => s.CalculateAxitH2SO4Emissions(q));
}
