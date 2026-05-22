using GHGEmissions.Application.Constants;
using GHGEmissions.Application.Services;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Core.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;

namespace GHGEmissions.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly ILogger<SyncController> _logger;
    private readonly GHGEmissions.Infrastructure.Data.ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IEmissionCalculationService _emissionCalculationService;
    private readonly IERPSyncService _erpSyncService;

    public SyncController(
        ILogger<SyncController> logger, 
        GHGEmissions.Infrastructure.Data.ApplicationDbContext context,
        IConfiguration configuration,
        IEmissionCalculationService emissionCalculationService,
        IERPSyncService erpSyncService)
    {
        _logger = logger;
        _context = context;
        _configuration = configuration;
        _emissionCalculationService = emissionCalculationService;
        _erpSyncService = erpSyncService;
    }

    public class SyncRequestDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }

    public class SyncResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalActivities { get; set; }
        public IEnumerable<object> Results { get; set; } = new List<object>();
    }

    public class LocationInfo
    {
        public required string Code { get; set; }
        public required string Name { get; set; }
        public int LocationId { get; set; }
        public required string TB012Condition { get; set; }
    }

    // Shared location definitions
    private static bool IsValidTB012Condition(string tb012Condition)
    {
        if (string.IsNullOrWhiteSpace(tb012Condition))
            return false;

        // Only allow specific patterns for TB012 conditions
        var allowedPatterns = new[]
        {
            EmissionConstants.TB012Conditions.KhaiQuangCondition,
            EmissionConstants.TB012Conditions.BaThienCondition
        };

        return allowedPatterns.Contains(tb012Condition.Trim());
    }

    private static readonly LocationInfo[] Locations = new[]
    {
        new LocationInfo { 
            Code = "KQ", 
            Name = "Khai Quang", 
            LocationId = EmissionConstants.LocationIds.KhaiQuang,
            TB012Condition = EmissionConstants.TB012Conditions.KhaiQuangCondition
        },
        new LocationInfo { 
            Code = "BT", 
            Name = "Bá Thiện", 
            LocationId = EmissionConstants.LocationIds.BaThien,
            TB012Condition = EmissionConstants.TB012Conditions.BaThienCondition
        }
    };

    // =========================================================================
    // 1. ĐỒNG BỘ KHÍ LPG
    // =========================================================================
    /// <summary>
    /// Đồng bộ dữ liệu LPG từ ERP cho 2 khu vực
    /// </summary>
    /// <param name="request">Thông tin tháng/năm cần đồng bộ</param>
    /// <returns>Kết quả đồng bộ với thông tin chi tiết cho từng khu vực</returns>
    /// <response code="200">Đồng bộ thành công</response>
    /// <response code="400">Dữ liệu đầu vào không hợp lệ</response>
    /// <response code="500">Lỗi server trong quá trình đồng bộ</response>
    [HttpPost("erp-data")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(object), 400)]
    [ProducesResponseType(typeof(object), 500)]
    public async Task<IActionResult> SyncERPData([FromBody] SyncRequestDto request)
    {
        return await SyncGasData(
            request, 
            "[GHG-1-03] LPG", 
            EmissionConstants.ProductCodes.LPG, 
            EmissionConstants.CategoryIds.LPG, 
            EmissionConstants.FuelIds.LPG, 
            _emissionCalculationService.CalculateLPGEmissions);
    }

    // =========================================================================
    // 2. ĐỒNG BỘ KHÍ C2H2 (Axetilen)
    // =========================================================================
    /// <summary>
    /// Đồng bộ dữ liệu C2H2 từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("c2h2-data")]
    public async Task<IActionResult> SyncC2H2Data([FromBody] SyncRequestDto request)
    {
        return await SyncGasData(
            request, 
            "[GHG-1-04] C2H2", 
            EmissionConstants.ProductCodes.C2H2, 
            EmissionConstants.CategoryIds.C2H2, 
            EmissionConstants.FuelIds.C2H2, 
            _emissionCalculationService.CalculateC2H2Emissions);
    }

    // =========================================================================
    // 2B. ĐỒNG BỘ KHÍ CO2 ([GHG-1-08A] Khí CO2)
    // =========================================================================
    /// <summary>
    /// Đồng bộ dữ liệu Khí CO2 từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("co2-data")]
    public async Task<IActionResult> SyncCO2Data([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Khí CO2 ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryCO2QuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateCO2Emissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-08A] Khí CO2", 
                    EmissionConstants.CategoryIds.CO2, EmissionConstants.FuelIds.CO2, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-08A] Khí CO2",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 3),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Khí CO2 thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Khí CO2.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Khí CO2: " + ex.Message));
        }
    }

    // =========================================================================
    // 3. ĐỒNG BỘ DẦU DIESEL
    // =========================================================================
    /// <summary>
    /// Đồng bộ dữ liệu Diesel Xe Nâng từ ERP
    /// </summary>
    [HttpPost("diesel-nang-data")]
    public async Task<IActionResult> SyncDieselNangData([FromBody] SyncRequestDto request)
    {
        return await SyncDieselNangDataSpecial(request);
    }

    /// <summary>
    /// Đồng bộ dữ liệu Diesel Xe Tải từ ERP
    /// </summary>
    [HttpPost("diesel-tai-data")]
    public async Task<IActionResult> SyncDieselTaiData([FromBody] SyncRequestDto request)
    {
        return await SyncDieselTaiDataSpecial(request);
    }

    // =========================================================================
    // 3.B ĐỒNG BỘ THÉP KHÁC ([GHG-1-16B] Thép khác)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Thép khác từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("thepkhac-data")]
    public async Task<IActionResult> SyncThepKhacData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Thép Khác ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryThepKhacQuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateThepKhacEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                // Use [GHG-1-16B] Thép khác Name
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-16B] Thép khác", 
                    EmissionConstants.CategoryIds.ThepKhac, EmissionConstants.FuelIds.Thep, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-16B] Thép khác",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 2),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Thép khác thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Thép Khác.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Thép Khác: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.B2 ĐỒNG BỘ THÉP NVL ([GHG-1-16A] Thép NVL)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Thép NVL từ ERP cho 2 khu vực (dùng UNION ALL logic)
    /// </summary>
    [HttpPost("thepnvl-data")]
    public async Task<IActionResult> SyncThepNVLData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Thép NVL ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                // Thép NVL dùng TE008 condition (giống Sơn nước/bột)
                // CRITICAL: Replace "NOT IN" first to avoid matching "IN" inside "NOT IN"
                var te008Condition = location.TB012Condition
                    .Replace("CMSMC.MC001 NOT IN", "TE008 NOT IN")
                    .Replace("CMSMC.MC001 IN", "TE008 IN");

                _logger.LogDebug("Thép NVL - Location: {Location}, Original: {Original}, TE008: {TE008}", 
                    location.Name, location.TB012Condition, te008Condition);

                var quantity = await _erpSyncService.QueryThepNVLQuantityAsync(startDate, endDate, te008Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateThepNVLEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-16A] Thép NVL", 
                    EmissionConstants.CategoryIds.ThepNVL, EmissionConstants.FuelIds.ThepNVL, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-16A] Thép NVL",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 3),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Thép NVL thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Thép NVL.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Thép NVL: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.B3 ĐỒNG BỘ NHÔM ([GHG-1-17] Nhôm)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Nhôm từ ERP (dùng CTE và UNION ALL logic, phân biệt theo khu vực)
    /// </summary>
    [HttpPost("nhom-data")]
    public async Task<IActionResult> SyncNhomData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Nhôm ERP cho tháng {request.Month}/{request.Year}");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            // Nhôm phân biệt theo khu vực
            foreach (var location in Locations)
            {
                // Convert TB012 condition to TE008 condition for MOCTE queries
                // CRITICAL: Replace "NOT IN" first to avoid matching "IN" inside "NOT IN"
                var te008Condition = location.TB012Condition
                    .Replace("CMSMC.MC001 NOT IN", "TE008 NOT IN")
                    .Replace("CMSMC.MC001 IN", "TE008 IN");

                _logger.LogDebug("Nhôm - Location: {Location}, Original: {Original}, TE008: {TE008}", 
                    location.Name, location.TB012Condition, te008Condition);

                var quantity = await _erpSyncService.QueryNhomQuantityAsync(startDate, endDate, te008Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateNhomEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-17] Nhôm", 
                    EmissionConstants.CategoryIds.Nhom, EmissionConstants.FuelIds.Nhom, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-17] Nhôm",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 3),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Nhôm thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Nhôm.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Nhôm: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.C ĐỒNG BỘ NHỰA PE ([GHG-1-18A3] Nhựa PE)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Nhựa PE từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("nhuape-data")]
    public async Task<IActionResult> SyncNhuaPEData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Nhựa PE ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryNhuaPEQuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateNhuaPEEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-18A3] Nhựa PE", 
                    EmissionConstants.CategoryIds.NhuaPE, EmissionConstants.FuelIds.NhuaPE, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-18A3] Nhựa PE",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 2),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Nhựa PE thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Nhựa PE.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Nhựa PE: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.C2 ĐỒNG BỘ NHỰA PVC ([GHG-1-18] Nhựa PVC)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Nhựa PVC từ ERP cho 2 khu vực (dùng bảng MOCTE/MOCTC)
    /// </summary>
    [HttpPost("nhuapvc-data")]
    public async Task<IActionResult> SyncNhuaPVCData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Nhựa PVC ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                // Nhựa PVC dùng cả 2 bảng: MOCTE/MOCTC (TE008) + INVTB/INVTA (TB012)
                var te008Condition = location.TB012Condition
                    .Replace("CMSMC.MC001", "TE008");

                var quantity = await _erpSyncService.QueryNhuaPVCQuantityAsync(startDate, endDate, te008Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateNhuaPVCEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-18] Nhựa PVC", 
                    EmissionConstants.CategoryIds.NhuaPVC, EmissionConstants.FuelIds.NhuaPVC, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-18] Nhựa PVC",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 3),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Nhựa PVC thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Nhựa PVC.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Nhựa PVC: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.D ĐỒNG BỘ AXIT H2SO4 ([GHG-1-21] Axit H2SO4)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Axit H2SO4 từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("axith2so4-data")]
    public async Task<IActionResult> SyncAxitH2SO4Data([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Axit H2SO4 ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryAxitH2SO4QuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateAxitH2SO4Emissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-21] Axit H2SO4", 
                    EmissionConstants.CategoryIds.AxitH2SO4, EmissionConstants.FuelIds.AxitH2SO4, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-21] Axit H2SO4",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 2),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Axit H2SO4 thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Axit H2SO4.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Axit H2SO4: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.E ĐỒNG BỘ PHÂN BÓN ([GHG-1-19] Phân bón)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Phân bón từ ERP cho 2 khu vực
    /// </summary>
    [HttpPost("phanbon-data")]
    public async Task<IActionResult> SyncPhanBonData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Phân Bón ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryPhanBonQuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculatePhanBonEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-19] Phân bón", 
                    EmissionConstants.CategoryIds.PhanBon, EmissionConstants.FuelIds.PhanBon, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-19] Phân bón",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 4), // 4 decimal places for N2O
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Phân bón thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Phân bón.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Phân bón: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.F ĐỒNG BỘ SƠN NƯỚC ([GHG-1-20A] Sơn nước)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Sơn nước từ ERP cho 2 khu vực (dùng bảng MOCTE/MOCTC)
    /// </summary>
    [HttpPost("sonnuoc-data")]
    public async Task<IActionResult> SyncSonNuocData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Sơn nước ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                // Sơn nước dùng cả 2 bảng: MOCTE/MOCTC (TE008) + INVTB/INVTA (TB012)
                var te008Condition = location.TB012Condition
                    .Replace("CMSMC.MC001", "TE008");

                var quantity = await _erpSyncService.QuerySonNuocQuantityAsync(startDate, endDate, te008Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateSonNuocEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-20A] Sơn nước", 
                    EmissionConstants.CategoryIds.SonNuoc, EmissionConstants.FuelIds.SonNuoc, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-20A] Sơn nước",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 4),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Sơn nước thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Sơn nước.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Sơn nước: " + ex.Message));
        }
    }

    // =========================================================================
    // 3.G ĐỒNG BỘ SƠN BỘT ([GHG-1-20B] Sơn bột)
    // =========================================================================
    /// <summary>
    /// Đồng bộ Sơn bột từ ERP cho 2 khu vực (dùng bảng MOCTE/MOCTC)
    /// </summary>
    [HttpPost("sonbot-data")]
    public async Task<IActionResult> SyncSonBotData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Sơn bột ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                // Sơn bột dùng cả 2 bảng: MOCTE/MOCTC (TE008) + INVTB/INVTA (TB012)
                var te008Condition = location.TB012Condition
                    .Replace("CMSMC.MC001", "TE008");

                var quantity = await _erpSyncService.QuerySonBotQuantityAsync(startDate, endDate, te008Condition);
                var (co2e, calculationMethod) = _emissionCalculationService.CalculateSonBotEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-20B] Sơn bột", 
                    EmissionConstants.CategoryIds.SonBot, EmissionConstants.FuelIds.SonBot, 
                    quantity, co2e, calculationMethod, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-20B] Sơn bột",
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, 4),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ Sơn bột thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Sơn bột.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Sơn bột: " + ex.Message));
        }
    }

    // =========================================================================
    // =========================================================================
    // 4. ĐỒNG BỘ TẤT CẢ (ALL DATA)
    // =========================================================================
    [HttpPost("all-data")]
    public async Task<IActionResult> SyncAllData([FromBody] SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ tất cả dữ liệu ERP cho tháng {request.Month}/{request.Year}");
            
            var results = new List<object>();
            int totalActivities = 0;

            // Sync LPG
            var lpgResponse = await SyncERPData(request);
            if (lpgResponse is OkObjectResult lpgOk && lpgOk.Value != null)
            {
                results.Add(new { type = "[GHG-1-03] LPG", result = ExtractInnerResult(lpgOk.Value) });
                totalActivities += ExtractTotalActivities(lpgOk.Value);
            }

            // Sync C2H2
            var c2h2Response = await SyncC2H2Data(request);
            if (c2h2Response is OkObjectResult c2h2Ok && c2h2Ok.Value != null)
            {
                results.Add(new { type = "[GHG-1-04] C2H2", result = ExtractInnerResult(c2h2Ok.Value) });
                totalActivities += ExtractTotalActivities(c2h2Ok.Value);
            }

            // Sync CO2
            var co2Response = await SyncCO2Data(request);
            if (co2Response is OkObjectResult co2Ok && co2Ok.Value != null)
            {
                results.Add(new { type = "CO2", result = ExtractInnerResult(co2Ok.Value) });
                totalActivities += ExtractTotalActivities(co2Ok.Value);
            }

            // Sync Diesel Nâng
            var dieselNangResponse = await SyncDieselNangData(request);
            if (dieselNangResponse is OkObjectResult dieselNangOk && dieselNangOk.Value != null)
            {
                results.Add(new { type = "DIESEL_NANG", result = ExtractInnerResult(dieselNangOk.Value) });
                totalActivities += ExtractTotalActivities(dieselNangOk.Value);
            }

            // Sync Diesel Tải
            var dieselTaiResponse = await SyncDieselTaiData(request);
            if (dieselTaiResponse is OkObjectResult dieselTaiOk && dieselTaiOk.Value != null)
            {
                results.Add(new { type = "DIESEL_TAI", result = ExtractInnerResult(dieselTaiOk.Value) });
                totalActivities += ExtractTotalActivities(dieselTaiOk.Value);
            }

            // Sync Thép Khác
            var thepKhacResponse = await SyncThepKhacData(request);
            if (thepKhacResponse is OkObjectResult thepKhacOk && thepKhacOk.Value != null)
            {
                results.Add(new { type = "THEPKHAC", result = ExtractInnerResult(thepKhacOk.Value) });
                totalActivities += ExtractTotalActivities(thepKhacOk.Value);
            }

            // Sync Thép NVL
            var thepNVLResponse = await SyncThepNVLData(request);
            if (thepNVLResponse is OkObjectResult thepNVLOk && thepNVLOk.Value != null)
            {
                results.Add(new { type = "THEPNVL", result = ExtractInnerResult(thepNVLOk.Value) });
                totalActivities += ExtractTotalActivities(thepNVLOk.Value);
            }

            // Sync Nhôm
            var nhomResponse = await SyncNhomData(request);
            if (nhomResponse is OkObjectResult nhomOk && nhomOk.Value != null)
            {
                results.Add(new { type = "NHOM", result = ExtractInnerResult(nhomOk.Value) });
                totalActivities += ExtractTotalActivities(nhomOk.Value);
            }

            // Sync Nhựa PE
            var nhuaPEResponse = await SyncNhuaPEData(request);
            if (nhuaPEResponse is OkObjectResult nhuaPEOk && nhuaPEOk.Value != null)
            {
                results.Add(new { type = "NHUAPE", result = ExtractInnerResult(nhuaPEOk.Value) });
                totalActivities += ExtractTotalActivities(nhuaPEOk.Value);
            }

            // Sync Nhựa PVC
            var nhuaPVCResponse = await SyncNhuaPVCData(request);
            if (nhuaPVCResponse is OkObjectResult nhuaPVCOk && nhuaPVCOk.Value != null)
            {
                results.Add(new { type = "NHUAPVC", result = ExtractInnerResult(nhuaPVCOk.Value) });
                totalActivities += ExtractTotalActivities(nhuaPVCOk.Value);
            }

            // Sync Axit H2SO4
            var axitH2SO4Response = await SyncAxitH2SO4Data(request);
            if (axitH2SO4Response is OkObjectResult axitH2SO4Ok && axitH2SO4Ok.Value != null)
            {
                results.Add(new { type = "AXITH2SO4", result = ExtractInnerResult(axitH2SO4Ok.Value) });
                totalActivities += ExtractTotalActivities(axitH2SO4Ok.Value);
            }

            // Sync Phân bón
            var phanBonResponse = await SyncPhanBonData(request);
            if (phanBonResponse is OkObjectResult phanBonOk && phanBonOk.Value != null)
            {
                results.Add(new { type = "PHANBON", result = ExtractInnerResult(phanBonOk.Value) });
                totalActivities += ExtractTotalActivities(phanBonOk.Value);
            }

            // Sync Sơn nước
            var sonNuocResponse = await SyncSonNuocData(request);
            if (sonNuocResponse is OkObjectResult sonNuocOk && sonNuocOk.Value != null)
            {
                results.Add(new { type = "SONNUOC", result = ExtractInnerResult(sonNuocOk.Value) });
                totalActivities += ExtractTotalActivities(sonNuocOk.Value);
            }

            // Sync Sơn bột
            var sonBotResponse = await SyncSonBotData(request);
            if (sonBotResponse is OkObjectResult sonBotOk && sonBotOk.Value != null)
            {
                results.Add(new { type = "SONBOT", result = ExtractInnerResult(sonBotOk.Value) });
                totalActivities += ExtractTotalActivities(sonBotOk.Value);
            }

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ tất cả dữ liệu ERP cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalActivities,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ tất cả dữ liệu ERP.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ tất cả dữ liệu ERP: " + ex.Message));
        }
    }

    // Generic sync method for gas data using services
    private async Task<IActionResult> SyncGasData(
        SyncRequestDto request, 
        string gasType, 
        string productCode, 
        int categoryId, 
        int fuelId,
        Func<decimal, (decimal co2e, string method)> calculateEmissions)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu {gasType} ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            int totalAffectedRows = 0;
            var results = new List<object>();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            foreach (var location in Locations)
            {
                var quantity = await _erpSyncService.QueryGasQuantityAsync(startDate, endDate, productCode, location.TB012Condition);
                var (co2e, calculationMethod) = calculateEmissions(quantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);
                
                await _erpSyncService.UpsertActivityAsync(syncRequest, locationInfo, gasType, categoryId, fuelId, quantity, co2e, calculationMethod, userId);
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = gasType,
                    quantity = Math.Round(quantity, 2),
                    co2e = Math.Round(co2e, gasType.Contains("C2H2") ? 3 : 2),
                    status = quantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ dữ liệu {gasType} ERP thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Lỗi khi đồng bộ dữ liệu {gasType} ERP.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse($"Lỗi khi đồng bộ dữ liệu {gasType} ERP: " + ex.Message));
        }
    }

    // Helper methods
    private int GetCurrentUserId()
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrEmpty(userIdString) ? 1 : int.Parse(userIdString);
    }

    // Removed QueryDieselQuantity logic, moved to ERPSyncService

    // =========================================================================
    // IMPLEMENTATION CHI TIẾT DIESEL (Vì truy vấn SQL khác biệt)
    // =========================================================================
    // Special method for Diesel Nâng sync (different query structure, 2 locations)
    private async Task<IActionResult> SyncDieselNangDataSpecial(SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Diesel Xe Nâng ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            int totalAffectedRows = 0;
            var results = new List<object>();

            // Xử lý từng khu vực
            foreach (var location in Locations)
            {
                var dieselNangQuantity = await _erpSyncService.QueryDieselNangQuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2eNang, calcMethodNang) = _emissionCalculationService.CalculateDieselForkliftEmissions(dieselNangQuantity);
                
                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);

                // Diesel Xe Nâng: CategoryId = 6 (GHG-1-07), FuelId = 1 (Diesel)
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-07] Xe nâng (Diesel)", 
                    6, 1, dieselNangQuantity, co2eNang, calcMethodNang, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-07] Xe nâng",
                    quantity = Math.Round(dieselNangQuantity, 2),
                    co2e = Math.Round(co2eNang, 2),
                    status = dieselNangQuantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ dữ liệu Diesel Xe Nâng ERP thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Diesel Xe Nâng ERP.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Diesel Xe Nâng ERP: " + ex.Message));
        }
    }

    private async Task<IActionResult> SyncDieselTaiDataSpecial(SyncRequestDto request)
    {
        try
        {
            _logger.LogInformation($"Khởi chạy đồng bộ dữ liệu Diesel Xe Tải ERP cho tháng {request.Month}/{request.Year} - Cả 2 khu vực");
            
            var userId = GetCurrentUserId();
            var (startDate, endDate) = _erpSyncService.GetDateRange(request.Year, request.Month);

            int totalAffectedRows = 0;
            var results = new List<object>();

            // Xử lý từng khu vực
            foreach (var location in Locations)
            {
                var dieselTaiQuantity = await _erpSyncService.QueryDieselTaiQuantityAsync(startDate, endDate, location.TB012Condition);
                var (co2eTai, calcMethodTai) = _emissionCalculationService.CalculateDieselTruckEmissions(dieselTaiQuantity);

                var syncRequest = new Application.Services.SyncRequest(request.Year, request.Month);
                var locationInfo = new Application.Services.LocationInfo(location.Code, location.Name, location.LocationId, location.TB012Condition);

                // Diesel Xe Tải: CategoryId = 5 (GHG-1-06), FuelId = 1 (Diesel)
                await _erpSyncService.UpsertActivityAsync(
                    syncRequest, locationInfo, "[GHG-1-06] Xe tải (Diesel)", 
                    5, 1, dieselTaiQuantity, co2eTai, calcMethodTai, userId
                );
                
                totalAffectedRows++;

                results.Add(new {
                    locationCode = location.Code,
                    locationName = location.Name,
                    type = "[GHG-1-06] Xe tải",
                    quantity = Math.Round(dieselTaiQuantity, 2),
                    co2e = Math.Round(co2eTai, 2),
                    status = dieselTaiQuantity > 0 ? "success" : "no_data"
                });
            }

            await _context.SaveChangesAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            var syncResult = new SyncResultDto
            {
                Success = true,
                Message = $"Đã đồng bộ dữ liệu Diesel Xe Tải ERP thành công cho tháng {request.Month}/{request.Year}",
                TotalActivities = totalAffectedRows,
                Results = results
            };

            return Ok(ApiResponseDto<SyncResultDto>.SuccessResponse(syncResult, syncResult.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đồng bộ dữ liệu Diesel Xe Tải ERP.");
            return StatusCode(500, ApiResponseDto<SyncResultDto>.ErrorResponse("Lỗi khi đồng bộ dữ liệu Diesel Xe Tải ERP: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed LPG emission calculation to Excel
    /// </summary>
    [HttpGet("export-lpg-detail")]
    public async Task<IActionResult> ExportLPGDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            // Validate parameters
            if (year < 2000 || year > 2100)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            }
            
            if (month < 1 || month > 12)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            }
            
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));
            }
            
            // Get ERP connection string
            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
            {
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));
            }
            
            // Create export service
            var exportService = new ERPDetailExportService(erpConnectionString);
            
            // Generate Excel
            var excelBytes = await exportService.ExportLPGDetailAsync(year, month, locationId);
            
            // Get location code for filename
            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_LPG_Thang_{month}_{year}_{locationCode}.xlsx";
            
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting LPG detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed C2H2 emission calculation to Excel
    /// </summary>
    [HttpGet("export-c2h2-detail")]
    public async Task<IActionResult> ExportC2H2Detail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            // Validate parameters
            if (year < 2000 || year > 2100)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            }
            
            if (month < 1 || month > 12)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            }
            
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));
            }
            
            // Get ERP connection string
            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
            {
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));
            }
            
            // Create export service
            var exportService = new ERPDetailExportService(erpConnectionString);
            
            // Generate Excel
            var excelBytes = await exportService.ExportC2H2DetailAsync(year, month, locationId);
            
            // Get location code for filename
            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_C2H2_Thang_{month}_{year}_{locationCode}.xlsx";
            
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting C2H2 detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Diesel Xe Tải (GHG-1-06) emission calculation to Excel
    /// </summary>
    [HttpGet("export-diesel-tai-detail")]
    public async Task<IActionResult> ExportDieselTaiDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportDieselTaiDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Diesel_Xe_Tai_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Diesel Xe Tải detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Diesel Xe Nâng (GHG-1-07) emission calculation to Excel
    /// </summary>
    [HttpGet("export-diesel-nang-detail")]
    public async Task<IActionResult> ExportDieselNangDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportDieselNangDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Diesel_Xe_Nang_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Diesel Xe Nâng detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Sơn bột (GHG-1-20B) emission calculation to Excel
    /// </summary>
    [HttpGet("export-son-bot-detail")]
    public async Task<IActionResult> ExportSonBotDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportSonBotDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Son_Bot_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Sơn bột detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Khí CO2 (GHG-1-08A) emission calculation to Excel
    /// </summary>
    [HttpGet("export-co2-detail")]
    public async Task<IActionResult> ExportKhiCO2Detail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportKhiCO2DetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Khi_CO2_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Khí CO2 detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Axit H2SO4 (GHG-1-21) emission calculation to Excel
    /// </summary>
    [HttpGet("export-axith2so4-detail")]
    public async Task<IActionResult> ExportAxitH2SO4Detail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportAxitH2SO4DetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Axit_H2SO4_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Axit H2SO4 detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Phân bón (GHG-1-19) emission calculation to Excel
    /// </summary>
    [HttpGet("export-phan-bon-detail")]
    public async Task<IActionResult> ExportPhanBonDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportPhanBonDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Phan_Bon_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Phân bón detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Sơn nước (GHG-1-20A) emission calculation to Excel
    /// </summary>
    [HttpGet("export-son-nuoc-detail")]
    public async Task<IActionResult> ExportSonNuocDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportSonNuocDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Son_Nuoc_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Sơn nước detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Nhựa PE (GHG-1-18A3) emission calculation to Excel
    /// </summary>
    [HttpGet("export-nhua-pe-detail")]
    public async Task<IActionResult> ExportNhuaPEDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportNhuaPEDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Nhua_PE_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Nhựa PE detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Nhựa PVC (GHG-1-18A1) emission calculation to Excel
    /// </summary>
    [HttpGet("export-nhua-pvc-detail")]
    public async Task<IActionResult> ExportNhuaPVCDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportNhuaPVCDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Nhua_PVC_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Nhựa PVC detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Nhôm (GHG-1-17) emission calculation to Excel
    /// </summary>
    [HttpGet("export-nhom-detail")]
    public async Task<IActionResult> ExportNhomDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportNhomDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_Nhom_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Nhôm detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Thép khác (GHG-1-16B) emission calculation to Excel
    /// </summary>
    [HttpGet("export-thepkhac-detail")]
    public async Task<IActionResult> ExportThepKhacDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportThepKhacDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_ThepKhac_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Thép khác detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    /// <summary>
    /// Export detailed Thép NVL (GHG-1-16A) emission calculation to Excel
    /// </summary>
    [HttpGet("export-thepnvl-detail")]
    public async Task<IActionResult> ExportThepNVLDetail([FromQuery] int year, [FromQuery] int month, [FromQuery] int locationId)
    {
        try
        {
            if (year < 2000 || year > 2100)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Năm không hợp lệ"));
            if (month < 1 || month > 12)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Tháng không hợp lệ"));
            if (locationId != EmissionConstants.LocationIds.KhaiQuang && 
                locationId != EmissionConstants.LocationIds.BaThien)
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Khu vực không hợp lệ"));

            var erpConnectionString = _configuration.GetConnectionString("ERPConnect");
            if (string.IsNullOrEmpty(erpConnectionString))
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Không tìm thấy cấu hình kết nối ERP"));

            var exportService = new ERPDetailExportService(erpConnectionString);
            var excelBytes = await exportService.ExportThepNVLDetailAsync(year, month, locationId);

            string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
            string fileName = $"Chi_tiet_phat_thai_ThepNVL_Thang_{month}_{year}_{locationCode}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting Thép NVL detail to Excel");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xuất file Excel: " + ex.Message));
        }
    }

    private static int ExtractTotalActivities(object response)
    {
        if (response is ApiResponseDto<SyncResultDto> apiResponse && apiResponse.Data != null)
        {
            return apiResponse.Data.TotalActivities;
        }

        var dataProp = response.GetType().GetProperty("Data");
        if (dataProp != null)
        {
            var dataValue = dataProp.GetValue(response);
            if (dataValue != null)
            {
                var totalProp = dataValue.GetType().GetProperty("TotalActivities");
                if (totalProp != null)
                {
                    return (int?)totalProp.GetValue(dataValue) ?? 0;
                }
            }
        }

        var totalActivitiesProp = response.GetType().GetProperty("totalActivities");
        return totalActivitiesProp != null ? ((int?)totalActivitiesProp.GetValue(response) ?? 0) : 0;
    }

    private static object ExtractInnerResult(object okValue)
    {
        if (okValue is ApiResponseDto<SyncResultDto> apiRes && apiRes.Data != null)
        {
            return apiRes.Data;
        }
        return okValue;
    }
}
