using GHGEmissions.Application.Constants;
using Microsoft.Extensions.Logging;

namespace GHGEmissions.Application.Services;

/// <summary>
/// Service for calculating emissions based on IPCC guidelines and emission factors
/// </summary>
public interface IEmissionCalculationService
{
    /// <summary>
    /// Calculate LPG emissions using IPCC methodology
    /// </summary>
    (decimal co2e, string method) CalculateLPGEmissions(decimal quantity);

    /// <summary>
    /// Calculate C2H2 (Acetylene) emissions using direct emission factor
    /// </summary>
    (decimal co2e, string method) CalculateC2H2Emissions(decimal quantity);

    /// <summary>
    /// Calculate CO2 gas emissions using purity factor
    /// </summary>
    (decimal co2e, string method) CalculateCO2Emissions(decimal quantity);

    /// <summary>
    /// Calculate Diesel Truck (GHG-1-06) emissions using IPCC methodology
    /// </summary>
    (decimal co2e, string method) CalculateDieselTruckEmissions(decimal quantity);

    /// <summary>
    /// Calculate Diesel Forklift (GHG-1-07) emissions using IPCC methodology
    /// </summary>
    (decimal co2e, string method) CalculateDieselForkliftEmissions(decimal quantity);

    /// <summary>
    /// Calculate Gasoline (Xăng) emissions using IPCC methodology
    /// </summary>
    (decimal co2e, string method) CalculateGasolineEmissions(decimal quantity);

    /// <summary>
    /// Calculate Thép Khác emissions
    /// </summary>
    (decimal co2e, string method) CalculateThepKhacEmissions(decimal quantity);

    /// <summary>
    /// Calculate Thép NVL emissions
    /// </summary>
    (decimal co2e, string method) CalculateThepNVLEmissions(decimal quantity);

    /// <summary>
    /// Calculate Nhôm emissions
    /// </summary>
    (decimal co2e, string method) CalculateNhomEmissions(decimal quantity);

    /// <summary>
    /// Calculate Nhựa PE emissions
    /// </summary>
    (decimal co2e, string method) CalculateNhuaPEEmissions(decimal quantity);

    /// <summary>
    /// Calculate Nhựa PVC emissions
    /// </summary>
    (decimal co2e, string method) CalculateNhuaPVCEmissions(decimal quantity);

    /// <summary>
    /// Calculate Axit H2SO4 emissions
    /// </summary>
    (decimal co2e, string method) CalculateAxitH2SO4Emissions(decimal quantity);

    /// <summary>
    /// Calculate Phân bón emissions
    /// </summary>
    (decimal co2e, string method) CalculatePhanBonEmissions(decimal quantity);

    /// <summary>
    /// Calculate Sơn nước emissions
    /// </summary>
    (decimal co2e, string method) CalculateSonNuocEmissions(decimal quantity);

    /// <summary>
    /// Calculate Sơn bột emissions
    /// </summary>
    (decimal co2e, string method) CalculateSonBotEmissions(decimal quantity);

    /// <summary>
    /// Calculate Nước thải sinh hoạt emissions (GHG-1-09)
    /// </summary>
    /// <param name="nvKhongKTX">Số nhân viên không ở KTX</param>
    /// <param name="nvOKTX">Số nhân viên ở KTX</param>
    /// <param name="ngayLamViec">Số ngày làm việc trong tháng</param>
    /// <param name="ngayOKTX">Số ngày ở KTX trong tháng</param>
    (decimal co2e, string method) CalculateNuocThaiSinhHoatEmissions(
        int nvKhongKTX, int nvOKTX, int ngayLamViec, int ngayOKTX);

    /// <summary>
    /// Calculate Fire Extinguisher emissions (GHG-1-12) - Bình chữa cháy
    /// </summary>
    /// <param name="totalBottles">Số bình đang có</param>
    /// <param name="usedBottles">Số bình đã sử dụng/diễn tập</param>
    /// <param name="bottleMass">Khối lượng CO2 trong 1 bình (kg)</param>
    /// <param name="leakageRate">Hệ số rò rỉ (%)</param>
    (decimal co2e, string method) CalculateFireExtinguisherEmissions(
        int totalBottles, int usedBottles, decimal bottleMass, decimal leakageRate);
}

public class EmissionCalculationService : IEmissionCalculationService
{
    private readonly ILogger<EmissionCalculationService> _logger;

    public EmissionCalculationService(ILogger<EmissionCalculationService> logger)
    {
        _logger = logger;
    }

    public (decimal co2e, string method) CalculateLPGEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        _logger.LogInformation("=== TÍNH TOÁN LPG ===");
        _logger.LogInformation("Lượng tiêu thụ: {Quantity:F2} kg", quantity);

        // IPCC calculation for LPG using constants
        decimal heatTJ = quantity * EmissionConstants.EmissionFactors.LPG.NCV / 1_000_000m;
        _logger.LogInformation("Nhiệt lượng (TJ) = {Quantity:F2} × {NCV} / 1,000,000 = {Result:F6} TJ", 
            quantity, EmissionConstants.EmissionFactors.LPG.NCV, heatTJ);

        decimal co2Tonnes = heatTJ * EmissionConstants.EmissionFactors.LPG.EF_CO2 / 1000m;
        _logger.LogInformation("CO₂ = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F4} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.LPG.EF_CO2, co2Tonnes);

        decimal ch4Tonnes = heatTJ * EmissionConstants.EmissionFactors.LPG.EF_CH4 / 1000m;
        _logger.LogInformation("CH₄ = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F6} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.LPG.EF_CH4, ch4Tonnes);

        decimal n2oTonnes = heatTJ * EmissionConstants.EmissionFactors.LPG.EF_N2O / 1000m;
        _logger.LogInformation("N₂O = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F6} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.LPG.EF_N2O, n2oTonnes);

        decimal co2e = co2Tonnes + (ch4Tonnes * EmissionConstants.EmissionFactors.GWP.CH4) + (n2oTonnes * EmissionConstants.EmissionFactors.GWP.N2O);
        _logger.LogInformation("CO₂e = {CO2:F4} + ({CH4:F6} × {GWPCH4}) + ({N2O:F6} × {GWPN2O}) = {Result:F4} tCO₂e", 
            co2Tonnes, ch4Tonnes, EmissionConstants.EmissionFactors.GWP.CH4, 
            n2oTonnes, EmissionConstants.EmissionFactors.GWP.N2O, co2e);

        return (co2e, $"[LPG] {quantity:F2}kg | Nhiệt lượng={heatTJ:F6}TJ | CO₂={co2Tonnes:F4}t + CH₄={ch4Tonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.CH4} + N₂O={n2oTonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.N2O} = {co2e:F4}tCO₂e");
    }

    public (decimal co2e, string method) CalculateC2H2Emissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        var emissionFactor = EmissionConstants.EmissionFactors.C2H2.EF_C2H2;
        decimal co2e = quantity * emissionFactor / 1000m;
        return (co2e, $"[C2H2] {quantity:F2}kg × {emissionFactor}kgCO₂/kg = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateCO2Emissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG CO2
        // Công thức: CO2 phát thải (tấn) = Số kg CO2 × Độ tinh khiết (0.99) ÷ 1000
        var purityFactor = EmissionConstants.EmissionFactors.CO2.PurityFactor;
        decimal co2e = quantity * purityFactor / 1000m;
        
        return (co2e, $"[KHÍ CO2] {quantity:F2}kg × {purityFactor} (độ tinh khiết) = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateDieselTruckEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // IPCC calculation for Diesel Truck (GHG-1-06) using constants
        // Bước 1: Khối lượng (kg) = Lượng sử dụng (lít) × Tỷ trọng
        decimal massKg = quantity * EmissionConstants.EmissionFactors.DieselTruck.DensityFactor;

        // Bước 2: Nhiệt lượng quy đổi (TJ) = Khối_lượng_kg × NCV × 10⁻⁶
        decimal heatTJ = massKg * EmissionConstants.EmissionFactors.DieselTruck.NCV / 1_000_000m;

        // Bước 3: Phát thải CO2 (tấn) = TJ × EF_CO2 / 1000
        decimal co2Tonnes = heatTJ * EmissionConstants.EmissionFactors.DieselTruck.EF_CO2 / 1000m;

        // Bước 4: Phát thải CH4 (tấn) = TJ × EF_CH4 / 1000
        decimal ch4Tonnes = heatTJ * EmissionConstants.EmissionFactors.DieselTruck.EF_CH4 / 1000m;

        // Bước 5: Phát thải N2O (tấn) = TJ × EF_N2O / 1000
        decimal n2oTonnes = heatTJ * EmissionConstants.EmissionFactors.DieselTruck.EF_N2O / 1000m;

        // Bước 6: Tổng CO2e (tấn) = CO2 + CH4 × GWP_CH4 + N2O × GWP_N2O
        decimal co2e = co2Tonnes + (ch4Tonnes * EmissionConstants.EmissionFactors.GWP.CH4) + (n2oTonnes * EmissionConstants.EmissionFactors.GWP.N2O);

        return (co2e, $"[DIESEL XE TẢI] {quantity:F2}L ({massKg:F2}kg) | Nhiệt lượng={heatTJ:F6}TJ | CO₂={co2Tonnes:F4}t + CH₄={ch4Tonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.CH4} + N₂O={n2oTonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.N2O} = {co2e:F4}tCO₂e");
    }

    public (decimal co2e, string method) CalculateDieselForkliftEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // IPCC calculation for Diesel Forklift (GHG-1-07) using constants
        // Bước 1: Khối lượng (kg) = Lượng sử dụng (lít) × Tỷ trọng
        decimal massKg = quantity * EmissionConstants.EmissionFactors.DieselForklift.DensityFactor;

        // Bước 2: Nhiệt lượng quy đổi (TJ) = Khối_lượng_kg × NCV × 10⁻⁶
        decimal heatTJ = massKg * EmissionConstants.EmissionFactors.DieselForklift.NCV / 1_000_000m;

        // Bước 3: Phát thải CO2 (tấn) = TJ × EF_CO2 / 1000
        decimal co2Tonnes = heatTJ * EmissionConstants.EmissionFactors.DieselForklift.EF_CO2 / 1000m;

        // Bước 4: Phát thải CH4 (tấn) = TJ × EF_CH4 / 1000
        decimal ch4Tonnes = heatTJ * EmissionConstants.EmissionFactors.DieselForklift.EF_CH4 / 1000m;

        // Bước 5: Phát thải N2O (tấn) = TJ × EF_N2O / 1000
        decimal n2oTonnes = heatTJ * EmissionConstants.EmissionFactors.DieselForklift.EF_N2O / 1000m;

        // Bước 6: Tổng CO2e (tấn) = CO2 + CH4 × GWP_CH4 + N2O × GWP_N2O
        decimal co2e = co2Tonnes + (ch4Tonnes * EmissionConstants.EmissionFactors.GWP.CH4) + (n2oTonnes * EmissionConstants.EmissionFactors.GWP.N2O);

        return (co2e, $"[DIESEL XE NÂNG] {quantity:F2}L ({massKg:F2}kg) | Nhiệt lượng={heatTJ:F6}TJ | CO₂={co2Tonnes:F4}t + CH₄={ch4Tonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.CH4} + N₂O={n2oTonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.N2O} = {co2e:F4}tCO₂e");
    }

    public (decimal co2e, string method) CalculateGasolineEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        _logger.LogInformation("=== TÍNH TOÁN XĂNG (GHG-1-05) ===");
        _logger.LogInformation("Lượng tiêu thụ: {Quantity:F2} lít", quantity);

        // IPCC 2006 calculation for Gasoline (Mobile Combustion)
        // Input: quantity in liters
        
        // Bước 1: Khối lượng (kg) = Lượng sử dụng (lít) × Tỷ trọng
        decimal massKg = quantity * EmissionConstants.EmissionFactors.Gasoline.DensityFactor;
        _logger.LogInformation("Khối lượng = {Quantity:F2} lít × {Density} = {Result:F2} kg", 
            quantity, EmissionConstants.EmissionFactors.Gasoline.DensityFactor, massKg);

        // Bước 2: Nhiệt lượng quy đổi (TJ) = Khối_lượng_kg × NCV × 10⁻⁶
        decimal heatTJ = massKg * EmissionConstants.EmissionFactors.Gasoline.NCV / 1_000_000m;
        _logger.LogInformation("Nhiệt lượng (TJ) = {Mass:F2} kg × {NCV} / 1,000,000 = {Result:F6} TJ", 
            massKg, EmissionConstants.EmissionFactors.Gasoline.NCV, heatTJ);

        // Bước 3: Phát thải CO2 (tấn) = TJ × EF_CO2 / 1000
        decimal co2Tonnes = heatTJ * EmissionConstants.EmissionFactors.Gasoline.EF_CO2 / 1000m;
        _logger.LogInformation("CO₂ = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F4} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.Gasoline.EF_CO2, co2Tonnes);

        // Bước 4: Phát thải CH4 (tấn) = TJ × EF_CH4 / 1000
        decimal ch4Tonnes = heatTJ * EmissionConstants.EmissionFactors.Gasoline.EF_CH4 / 1000m;
        _logger.LogInformation("CH₄ = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F6} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.Gasoline.EF_CH4, ch4Tonnes);

        // Bước 5: Phát thải N2O (tấn) = TJ × EF_N2O / 1000
        decimal n2oTonnes = heatTJ * EmissionConstants.EmissionFactors.Gasoline.EF_N2O / 1000m;
        _logger.LogInformation("N₂O = {HeatTJ:F6} TJ × {EF} / 1000 = {Result:F6} tấn", 
            heatTJ, EmissionConstants.EmissionFactors.Gasoline.EF_N2O, n2oTonnes);

        // Bước 6: Tổng CO2e (tấn) = CO2 + CH4 × GWP_CH4 + N2O × GWP_N2O
        decimal co2e = co2Tonnes + (ch4Tonnes * EmissionConstants.EmissionFactors.GWP.CH4) + (n2oTonnes * EmissionConstants.EmissionFactors.GWP.N2O);
        _logger.LogInformation("CO₂e = {CO2:F4} + ({CH4:F6} × {GWPCH4}) + ({N2O:F6} × {GWPN2O}) = {Result:F4} tCO₂e", 
            co2Tonnes, ch4Tonnes, EmissionConstants.EmissionFactors.GWP.CH4, 
            n2oTonnes, EmissionConstants.EmissionFactors.GWP.N2O, co2e);

        return (co2e, $"[XĂNG] {quantity:F2}L ({massKg:F2}kg) | Nhiệt lượng={heatTJ:F6}TJ | CO₂={co2Tonnes:F4}t + CH₄={ch4Tonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.CH4} + N₂O={n2oTonnes:F6}t×{EmissionConstants.EmissionFactors.GWP.N2O} = {co2e:F4}tCO₂e");
    }

    public (decimal co2e, string method) CalculateThepKhacEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG, nhưng EF_CO2 là tấn/tấn NL
        // Do đó cần đổi KG sang Tấn trước
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.ThepKhac.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;
        
        return (co2e, $"[THÉP KHÁC] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateThepNVLEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG, nhưng EF_CO2 là tấn/tấn NL
        // Do đó cần đổi KG sang Tấn trước
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.ThepNVL.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;
        
        return (co2e, $"[THÉP NVL] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateNhomEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG, nhưng EF_CO2 là tấn/tấn NL
        // Do đó cần đổi KG sang Tấn trước
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.Nhom.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;
        
        return (co2e, $"[NHÔM] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateNhuaPEEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG, nhưng hệ số là tấn/tấn
        // Do đó cần đổi KG sang Tấn
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.NhuaPE.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;
        
        return (co2e, $"[NHỰA PE] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateNhuaPVCEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG, nhưng hệ số là tấn/tấn
        // Do đó cần đổi KG sang Tấn
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.NhuaPVC.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;
        
        return (co2e, $"[NHỰA PVC] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateAxitH2SO4Emissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP là KG
        // Hệ số là kg CO2/tấn NL
        // Do đó cần đổi KG sang Tấn
        decimal quantityTonnes = quantity / 1000m;
        
        var emissionFactor = EmissionConstants.EmissionFactors.AxitH2SO4.EF_CO2;
        decimal co2e = quantityTonnes * (emissionFactor / 1000m);
        
        return (co2e, $"[AXIT H2SO4] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}kgCO₂/tNL = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculatePhanBonEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Input ERP là lượng NPK (Kg)
        // N2O (Kg) = NPK (kg) * NiToRatio (5%) * EF4 (0.01) * N2OToCO2eFactor (44/28)
        decimal niToRatio = EmissionConstants.EmissionFactors.PhanBon.NiToRatio;
        var ef4 = EmissionConstants.EmissionFactors.PhanBon.EF4;
        var factor = EmissionConstants.EmissionFactors.PhanBon.N2OToCO2eFactor;

        decimal n2oKg = quantity * niToRatio * ef4 * factor;

        // CO2e = N2O (kg) * GWP (273) / 1000m  => (Tấn CO2)
        var gwp = EmissionConstants.EmissionFactors.GWP.N2O;
        decimal co2eTonnes = (n2oKg * gwp) / 1000m;

        return (co2eTonnes, $"[PHÂN BÓN NPK] {quantity:F2}kg | N2O={n2oKg:F4}kg × GWP({gwp}) = {co2eTonnes:F6}tCO₂e");
    }

    public (decimal co2e, string method) CalculateSonNuocEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP = Lượng sử dụng (KG)
        // Hệ số = 1.757 tấn CO2 / tấn Sơn (= kg CO2 / kg Sơn)
        // => CO2e (tấn) = Kg * 1.757 / 1000
        decimal quantityTonnes = quantity / 1000m;
        var emissionFactor = EmissionConstants.EmissionFactors.SonNuoc.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;

        return (co2e, $"[SƠN NƯỚC] {quantity:F2}kg = {quantityTonnes:F4}t × {emissionFactor}tCO₂/t = {co2e:F6}tCO₂");
    }

    public (decimal co2e, string method) CalculateSonBotEmissions(decimal quantity)
    {
        if (quantity <= 0) return (0, "Không có dữ liệu tiêu thụ");

        // Đầu vào ERP = Lượng sử dụng (KG)
        // Hệ số = 4.11 kg CO2 / tấn NL
        // => CO2e (tấn) = (Kg / 1000) * 4.11
        decimal quantityTonnes = quantity / 1000m;
        var emissionFactor = EmissionConstants.EmissionFactors.SonBot.EF_CO2;
        decimal co2e = quantityTonnes * emissionFactor;

        return (co2e, $"Sơn bột: {quantity:F2}kg = {quantityTonnes:F4}tấn × {emissionFactor} kg CO2/t NL = {co2e:F6}t CO2");
    }

    public (decimal co2e, string method) CalculateNuocThaiSinhHoatEmissions(
        int nvKhongKTX, int nvOKTX, int ngayLamViec, int ngayOKTX)
    {
        if (nvKhongKTX < 0 || nvOKTX < 0 || ngayLamViec <= 0 || ngayOKTX <= 0)
            return (0, "Dữ liệu đầu vào không hợp lệ");

        _logger.LogInformation("=== BẮT ĐẦU TÍNH TOÁN NƯỚC THẢI SINH HOẠT (CH₄ + N₂O) ===");
        _logger.LogInformation("Đầu vào: NV không KTX={NvKhongKTX}, NV ở KTX={NvOKTX}, Ngày làm việc={NgayLamViec}, Ngày ở KTX={NgayOKTX}", 
            nvKhongKTX, nvOKTX, ngayLamViec, ngayOKTX);

        // ========== PHẦN 1: TÍNH CH₄ ==========
        // BOD không KTX
        decimal bodKhongKTX = nvKhongKTX * 40m / 1000m * 9m / 24m * ngayLamViec;
        _logger.LogInformation("BOD không KTX = {NvKhongKTX} × 40 / 1000 × 9 / 24 × {NgayLamViec} = {Result:F4} kg", 
            nvKhongKTX, ngayLamViec, bodKhongKTX);

        // BOD ở KTX
        decimal bodOKTX = nvOKTX * 40m / 1000m * ngayOKTX;
        _logger.LogInformation("BOD ở KTX = {NvOKTX} × 40 / 1000 × {NgayOKTX} = {Result:F4} kg", 
            nvOKTX, ngayOKTX, bodOKTX);

        // Tổng BOD
        decimal tongBOD = bodKhongKTX + bodOKTX;
        _logger.LogInformation("Tổng BOD = {BodKhongKTX:F4} + {BodOKTX:F4} = {Result:F4} kg", 
            bodKhongKTX, bodOKTX, tongBOD);

        // CH₄ = BOD / 2 × 0.6 × 0.5 / 1000
        decimal ch4Tonnes = tongBOD / 2m * 0.6m * 0.5m / 1000m;
        _logger.LogInformation("CH₄ = {TongBOD:F4} / 2 × 0.6 × 0.5 / 1000 = {Result:F6} tấn", 
            tongBOD, ch4Tonnes);

        // CO₂e từ CH₄
        decimal gwpCH4 = EmissionConstants.EmissionFactors.GWP.CH4;
        decimal co2eFromCH4 = ch4Tonnes * gwpCH4;
        _logger.LogInformation("CO₂e từ CH₄ = {CH4:F6} × {GWP} = {Result:F4} tCO₂e", 
            ch4Tonnes, gwpCH4, co2eFromCH4);

        // ========== PHẦN 2: TÍNH N₂O ==========
        // Protein không KTX: 96.9g/người/ngày
        decimal proteinKhongKTX = nvKhongKTX * 96.9m * ngayLamViec * 9m / 24m / 1000m;
        _logger.LogInformation("Protein không KTX = {NvKhongKTX} × 96.9 × {NgayLamViec} × 9 / 24 / 1000 = {Result:F2} kg", 
            nvKhongKTX, ngayLamViec, proteinKhongKTX);

        // Protein ở KTX: 96.9g/người/ngày
        decimal proteinOKTX = nvOKTX * 96.9m * ngayOKTX / 1000m;
        _logger.LogInformation("Protein ở KTX = {NvOKTX} × 96.9 × {NgayOKTX} / 1000 = {Result:F2} kg", 
            nvOKTX, ngayOKTX, proteinOKTX);

        // Tổng Protein
        decimal tongProtein = proteinKhongKTX + proteinOKTX;
        _logger.LogInformation("Tổng Protein = {ProteinKhongKTX:F2} + {ProteinOKTX:F2} = {Result:F2} kg", 
            proteinKhongKTX, proteinOKTX, tongProtein);

        // Tổng lượng Nitơ (kg N) = Tổng Protein × FPC × Tỉ lệ N/Protein
        // FPC = 0.96, Tỉ lệ N/Protein = 0.16
        decimal tongNitơ = tongProtein * 0.96m * 0.16m;
        _logger.LogInformation("Tổng Nitơ = {TongProtein:F2} × 0.96 × 0.16 = {Result:F2} kg N", 
            tongProtein, tongNitơ);

        // N₂O (kg) = Tổng Nitơ × Hệ số phát thải N₂O
        // Hệ số phát thải = 0.016 kg N₂O/kg N
        decimal n2oKg = tongNitơ * 0.016m;
        _logger.LogInformation("N₂O = {TongNitơ:F2} × 0.016 = {Result:F2} kg N₂O", 
            tongNitơ, n2oKg);

        // N₂O (tấn) = N₂O (kg) / 1000
        decimal n2oTonnes = n2oKg / 1000m;
        _logger.LogInformation("N₂O = {N2OKg:F2} / 1000 = {Result:F5} tấn N₂O", 
            n2oKg, n2oTonnes);

        // CO₂e từ N₂O
        decimal gwpN2O = EmissionConstants.EmissionFactors.GWP.N2O;
        decimal co2eFromN2O = n2oTonnes * gwpN2O;
        _logger.LogInformation("CO₂e từ N₂O = {N2O:F6} × {GWP} = {Result:F4} tCO₂e", 
            n2oTonnes, gwpN2O, co2eFromN2O);

        // ========== TỔNG CO₂e ==========
        decimal totalCO2e = co2eFromCH4 + co2eFromN2O;
        _logger.LogInformation("TỔNG CO₂e = {CH4CO2e:F4} + {N2OCO2e:F4} = {Result:F4} tCO₂e", 
            co2eFromCH4, co2eFromN2O, totalCO2e);
        _logger.LogInformation("=== KẾT THÚC TÍNH TOÁN ===");

        string method = $"[NT-SH] NV:{nvKhongKTX}+{nvOKTX}, D:{ngayLamViec}+{ngayOKTX} | BOD={tongBOD:F1}kg, Protein={tongProtein:F1}kg, N={tongNitơ:F1}kgN | CH4={ch4Tonnes:F4}t×{gwpCH4}={co2eFromCH4:F2}t + N2O={n2oTonnes:F5}t×{gwpN2O}={co2eFromN2O:F2}t = {totalCO2e:F2}tCO2e";

        return (totalCO2e, method);
    }

    public (decimal co2e, string method) CalculateFireExtinguisherEmissions(
        int totalBottles, int usedBottles, decimal bottleMass, decimal leakageRate)
    {
        if (totalBottles < 0 || usedBottles < 0 || usedBottles > totalBottles)
            return (0, "Dữ liệu đầu vào không hợp lệ");

        // Công thức chung cho tất cả các loại bình (MT3, NCF24, 45kg)
        // Bước 1: Tính Rò Rỉ CO₂
        // Rò rỉ CO₂ (kg) = (Số bình có - Số bình dùng) × Khối lượng CO₂ × Hệ số rò rỉ / 100
        int unusedBottles = totalBottles - usedBottles;
        decimal leakageCO2 = unusedBottles * bottleMass * leakageRate / 100m;

        // Bước 2: Tính Lượng Nhiên Liệu CO₂
        // Lượng nhiên liệu CO₂ (kg) = Số bình dùng × Khối lượng CO₂
        decimal fuelCO2 = usedBottles * bottleMass;

        // Bước 3: Tổng Phát Thải
        // Tổng CO₂ (kg) = Rò rỉ + Nhiên liệu
        decimal totalCO2Kg = leakageCO2 + fuelCO2;

        // Chuyển đổi sang tấn
        decimal co2eTonnes = totalCO2Kg / 1000m;

        string method = $"[BÌNH CHỮA CHÁY {bottleMass}kg] Có={totalBottles}, Dùng={usedBottles} | Rò rỉ={leakageCO2:F2}kg + Nhiên liệu={fuelCO2:F2}kg = {totalCO2Kg:F2}kg = {co2eTonnes:F6}tCO₂e";

        return (co2eTonnes, method);
    }
}

