namespace GHGEmissions.Application.Constants;

/// <summary>
/// Constants for emission calculations and ERP sync operations
/// </summary>
public static class EmissionConstants
{
    /// <summary>
    /// Location identifiers
    /// </summary>
    public static class LocationIds
    {
        public const int KhaiQuang = 15;
        public const int BaThien = 16;
    }

    /// <summary>
    /// Emission category identifiers - MUST match database EmissionCategories table CategoryId
    /// WARNING: CategoryName trong database có thể khác với mã GHG logic!
    /// </summary>
    public static class CategoryIds
    {
        public const int LPG = 3;           // [GHG-1-03] LPG
        public const int Diesel = 6;        // [GHG-1-06] Xe tải (Diesel)
        public const int C2H2 = 7;          // [GHG-1-04] Hàn C2H2
        public const int CO2 = 8;           // [GHG-1-08A] Khí CO2
        public const int ThepNVL = 16;      // [GHG-1-16A] Thép NVL
        public const int ThepKhac = 17;     // [GHG-1-16B] Thép khác
        public const int Nhom = 18;         // [GHG-1-17] Nhôm - THEO DATABASE CategoryId=18
        public const int NhuaPVC = 19;      // [GHG-1-18] Nhựa PVC - THEO DATABASE CategoryId=19
        public const int NhuaPE = 20;       // [GHG-1-18A3] Nhựa PE
        public const int PhanBon = 21;      // [GHG-1-19] Phân bón
        public const int SonNuoc = 22;      // [GHG-1-20A] Sơn nước
        public const int SonBot = 23;       // [GHG-1-20B] Sơn bột
        public const int AxitH2SO4 = 24;    // [GHG-1-21] Axit H2SO4
    }

    /// <summary>
    /// Fuel type identifiers - MUST match database Fuels table FuelId
    /// WARNING: FuelId KHÁC với CategoryId! Không được nhầm lẫn!
    /// </summary>
    public static class FuelIds
    {
        // Nhiên liệu cơ bản (FuelId 1-5)
        public const int Diesel = 1;        // FuelId=1: Dầu Diesel
        public const int LPG = 2;           // FuelId=2: LPG Gas
        public const int C2H2 = 3;          // FuelId=3: Acetylen (C2H2)
        public const int Xang = 4;          // FuelId=4: Xăng
        public const int CO2 = 5;           // FuelId=5: Khí CO2
        
        // Bình chữa cháy (FuelId 12-14)
        public const int BinhCC_MT3 = 12;   // FuelId=12: Bình CC MT3 (3kg) - theo tài liệu QUY_TAC_TINH_BINH_CHUA_CHAY.md
        public const int BinhCC_NCF24 = 13; // FuelId=13: Bình CC NCF24 (24kg) - theo tài liệu
        public const int BinhCC_45kg = 14;  // FuelId=14: Bình CC 45kg - theo tài liệu
        
        // FuelId 15: Có thể là Điện hoặc nhiên liệu khác trong database (chưa được định nghĩa trong code)
        // FuelId 16: Chưa sử dụng
        
        // Nước thải sinh hoạt (FuelId 26)
        public const int NuocThaiSH = 26;   // FuelId=26: Nước thải sinh hoạt (GHG-1-09) - ĐÚNG theo database
        
        // Nguyên vật liệu (FuelId 17-25)
        public const int Thep = 17;         // FuelId=17: Thép (dùng chung cho Thép NVL và Thép khác)
        public const int ThepNVL = 17;      // FuelId=17: Thép NVL - cùng FuelId với Thép
        public const int Nhom = 18;         // FuelId=18: Nhôm (ĐÚNG theo database!)
        public const int NhuaPVC = 19;      // FuelId=19: Nhựa PVC (ĐÚNG theo database!)
        public const int NhuaPP = 20;       // FuelId=20: Nhựa PP
        public const int NhuaPE = 21;       // FuelId=21: Nhựa PE
        public const int PhanBon = 22;      // FuelId=22: Phân bón
        public const int SonNuoc = 23;      // FuelId=23: Sơn nước
        public const int SonBot = 24;       // FuelId=24: Sơn bột
        public const int AxitH2SO4 = 25;    // FuelId=25: Axit H2SO4
    }

    /// <summary>
    /// Data source identifiers
    /// </summary>
    public static class DataSourceIds
    {
        public const int ERPStatistics = 3;
    }

    /// <summary>
    /// ERP product codes
    /// </summary>
    public static class ProductCodes
    {
        public const string LPG = "CH03FU0001";
        public const string C2H2 = "CH04GA0003";
        public const string CO2Codes = "'CH04GA0001', 'CH04GA0008'"; // Các mã cho Khí CO2
        public const string Diesel = "CH03FU0005";
        public const string NhomPattern = "%MT0[1-8]A%"; // Pattern code cho Nhôm
        public const string ThepKhacPattern = "%MA01IR%"; // Pattern code cho Thép Khác
        public const string ThepNVLPattern = "%MT0[1-7]S%"; // Pattern code cho Thép NVL
        public const string NhuaPEPattern = "%PA01PL%"; // Pattern code cho Nhựa PE
        public const string NhuaPVCPattern = "%MT0[1-9]P%"; // Pattern code cho Nhựa PVC
        public const string AxitH2SO4Codes = "'CH08OT0216', 'CH08OT0016', 'CH07CP0060', 'CH08OT0263'"; // Các mã cho Axit H2SO4
        public const string PhanBonCodes = "'ST11OT0165'"; // Các mã cho Phân bón
        public const string SonNuocPattern = "%MT11L%"; // Pattern code cho Sơn nước
        public const string SonBotPattern = "%MT11D%"; // Pattern code cho Sơn bột
    }

    /// <summary>
    /// TB012 condition patterns for location filtering
    /// DANH SÁCH CHUẨN 27 MÃ KHO - DÙNG CHO TẤT CẢ CÁC QUERY
    /// </summary>
    public static class TB012Conditions
    {
        // Danh sách 27 mã kho chuẩn (Bá Thiện)
        private const string WarehouseList = "'TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6'";
        
        public const string KhaiQuangCondition = "AND CMSMC.MC001 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";
        public const string BaThienCondition = "AND CMSMC.MC001 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";
        
        /// <summary>
        /// Lấy danh sách kho dạng string để dùng trong SQL động
        /// </summary>
        public static string GetWarehouseList() => WarehouseList;
    }


    /// <summary>
    /// Vehicle license plates for diesel consumption tracking
    /// </summary>
    public static class VehicleLicensePlates
    {
        /// <summary>
        /// Danh sách biển số xe tải sử dụng dầu diesel
        /// </summary>
        public static readonly string[] TruckPlates = new[]
        {
            "88B10174", "88B10047", "88B10048", "88LD00031", "88A84590", "88A84182",
            "88B10262", "88LD0354", "88LD01303", "88A75215", "88A83790", "88LD0093",
            "88A84130", "88LD0180", "88LD00047", "88LD0313", "88LD00159", "88LD0187",
            "88LD0150", "88LD0186", "88LD0148", "88LD0149"
        };

        /// <summary>
        /// Tạo SQL IN clause cho danh sách biển số xe tải
        /// </summary>
        public static string GetTruckPlatesInClause()
        {
            var formattedPlates = TruckPlates.Select(plate => $"'{plate}'");
            return string.Join(",", formattedPlates);
        }
    }

    /// <summary>
    /// Emission factors for calculations
    /// </summary>
    public static class EmissionFactors
    {
        /// <summary>
        /// LPG emission factors (IPCC)
        /// </summary>
        public static class LPG
        {
            public const decimal NCV = 47.3m; // Net Calorific Value (TJ/Gg)
            public const decimal EF_CO2 = 63100m; // CO2 emission factor (kg/TJ)
            public const decimal EF_CH4 = 1m; // CH4 emission factor (kg/TJ)
            public const decimal EF_N2O = 0.1m; // N2O emission factor (kg/TJ)
        }

        /// <summary>
        /// C2H2 (Acetylene) emission factors
        /// </summary>
        public static class C2H2
        {
            public const decimal EF_C2H2 = 3.3846m; // kg CO2/kg C2H2
        }

        /// <summary>
        /// CO2 gas emission factors
        /// </summary>
        public static class CO2
        {
            public const decimal PurityFactor = 0.99m; // Độ tinh khiết CO2 (99%)
        }

        /// <summary>
        /// Diesel emission factors for Trucks (GHG-1-06) - IPCC Mobile Combustion
        /// </summary>
        public static class DieselTruck
        {
            public const decimal DensityFactor = 0.84m; // Density factor (kg/L)
            public const decimal NCV = 43m; // Net Calorific Value (TJ/Gg)
            public const decimal EF_CO2 = 74100m; // CO2 emission factor (kg/TJ)
            public const decimal EF_CH4 = 3.9m; // CH4 emission factor (kg/TJ)
            public const decimal EF_N2O = 3.9m; // N2O emission factor (kg/TJ)
        }

        /// <summary>
        /// Diesel emission factors for Forklifts (GHG-1-07) - IPCC Mobile Combustion
        /// </summary>
        public static class DieselForklift
        {
            public const decimal DensityFactor = 0.84m; // Density factor (kg/L)
            public const decimal NCV = 43m; // Net Calorific Value (TJ/Gg)
            public const decimal EF_CO2 = 74100m; // CO2 emission factor (kg/TJ)
            public const decimal EF_CH4 = 4.15m; // CH4 emission factor (kg/TJ)
            public const decimal EF_N2O = 28.6m; // N2O emission factor (kg/TJ)
        }

        /// <summary>
        /// Gasoline (Xăng) emission factors (IPCC 2006)
        /// </summary>
        public static class Gasoline
        {
            public const decimal DensityFactor = 0.73m; // kg/L - Tỷ trọng xăng
            public const decimal NCV = 44.3m; // TJ/Gg - Net Calorific Value
            public const decimal EF_CO2 = 69300m; // kg CO2/TJ
            public const decimal EF_CH4 = 33m; // kg CH4/TJ
            public const decimal EF_N2O = 3.2m; // kg N2O/TJ
        }

        /// <summary>
        /// Thép khác emission factors
        /// </summary>
        public static class ThepKhac
        {
            public const decimal EF_CO2 = 2.47m; // tấn CO2/tấn NL
        }

        /// <summary>
        /// Thép NVL emission factors
        /// </summary>
        public static class ThepNVL
        {
            public const decimal EF_CO2 = 2.219m; // tấn CO2/tấn NL
        }

        /// <summary>
        /// Nhôm emission factors
        /// </summary>
        public static class Nhom
        {
            public const decimal EF_CO2 = 14.4m; // tấn CO2/tấn NL
        }

        /// <summary>
        /// Nhựa PE emission factors
        /// </summary>
        public static class NhuaPE
        {
            public const decimal EF_CO2 = 1.26m; // tấn CO2/tấn Nhựa PE
        }

        /// <summary>
        /// Nhựa PVC emission factors
        /// </summary>
        public static class NhuaPVC
        {
            public const decimal EF_CO2 = 1.66m; // tấn CO2/tấn Nhựa PVC
        }

        /// <summary>
        /// Axit H2SO4 emission factors
        /// </summary>
        public static class AxitH2SO4
        {
            public const decimal EF_CO2 = 88.92m; // kg CO2/tấn NL
        }

        /// <summary>
        /// Phân bón emission factors
        /// </summary>
        public static class PhanBon
        {
            public const decimal NiToRatio = 0.05m; // Tỷ lệ Nitơ (5%)
            public const decimal EF4 = 0.01m; // Hệ số phát thải EF4
            public const decimal N2OToCO2eFactor = 44m / 28m; // Factor chuyển đổi sang N2O (1.5714...)
        }

        /// <summary>
        /// Sơn nước emission factors
        /// </summary>
        public static class SonNuoc
        {
            public const decimal EF_CO2 = 1.757m; // tấn CO2/tấn sơn (= kg CO2/kg sơn)
        }

        /// <summary>
        /// Sơn bột emission factors
        /// </summary>
        public static class SonBot
        {
            public const decimal EF_CO2 = 4.11m; // kg CO2/tấn NL
        }

        /// <summary>
        /// Fire Extinguisher (Bình chữa cháy) emission factors
        /// </summary>
        public static class FireExtinguisher
        {
            // Khối lượng CO2 trong mỗi loại bình
            public const decimal Mass_3kg = 3m; // kg CO2 trong bình 3kg
            public const decimal Mass_24kg = 24m; // kg CO2 trong bình 24kg
            public const decimal Mass_45kg = 45m; // kg CO2 trong bình 45kg

            // Hệ số rò rỉ hàng năm (%)
            public const decimal LeakageRate_3kg = 3.5m; // 3.5% rò rỉ/năm
            public const decimal LeakageRate_24kg = 3.5m; // 3.5% rò rỉ/năm
            public const decimal LeakageRate_45kg = 2.5m; // 2.5% rò rỉ/năm
        }

        /// <summary>
        /// Global Warming Potential factors
        /// </summary>
        public static class GWP
        {
            public const decimal CH4 = 27.9m; // GWP for CH4
            public const decimal N2O = 273m; // GWP for N2O
        }
    }
}