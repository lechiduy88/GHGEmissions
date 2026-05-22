using GHGEmissions.Application.Constants;
using GHGEmissions.Application.Exceptions;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GHGEmissions.Application.Services;

// DTOs for sync operations
public record SyncRequest(int Year, int Month);
public record LocationInfo(string Code, string Name, int LocationId, string TB012Condition);

/// <summary>
/// Service for ERP data synchronization operations
/// </summary>
public interface IERPSyncService
{
    /// <summary>
    /// Query gas quantity from ERP database
    /// </summary>
    Task<decimal> QueryGasQuantityAsync(string startDate, string endDate, string productCode, string tb012Condition);

    /// <summary>
    /// Query CO2 gas quantity from ERP using multiple product codes
    /// </summary>
    Task<decimal> QueryCO2QuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Thép Khác quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryThepKhacQuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Thép NVL quantity from ERP using UNION ALL logic (MOCTE/MOCTC + INVTB/INVTA)
    /// </summary>
    Task<decimal> QueryThepNVLQuantityAsync(string startDate, string endDate, string te008Condition);

    /// <summary>
    /// Query Nhôm quantity from ERP using UNION ALL logic with CTE (INVTB/INVTA + MOCTE/MOCTC)
    /// </summary>
    Task<decimal> QueryNhomQuantityAsync(string startDate, string endDate, string te008Condition);

    /// <summary>
    /// Query Nhựa PE quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryNhuaPEQuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Nhựa PVC quantity from ERP using MOCTE/MOCTC tables
    /// </summary>
    Task<decimal> QueryNhuaPVCQuantityAsync(string startDate, string endDate, string te008Condition);

    /// <summary>
    /// Query Axit H2SO4 quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryAxitH2SO4QuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Diesel Xe Nâng quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryDieselNangQuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Diesel Xe Tải quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryDieselTaiQuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Phân bón quantity from ERP using special pattern logic
    /// </summary>
    Task<decimal> QueryPhanBonQuantityAsync(string startDate, string endDate, string tb012Condition);

    /// <summary>
    /// Query Sơn nước quantity from ERP using MOCTE/MOCTC tables (Lệnh sản xuất)
    /// </summary>
    Task<decimal> QuerySonNuocQuantityAsync(string startDate, string endDate, string te008Condition);

    /// <summary>
    /// Query Sơn bột quantity from ERP using MOCTE/MOCTC tables (Lệnh sản xuất)
    /// </summary>
    Task<decimal> QuerySonBotQuantityAsync(string startDate, string endDate, string te008Condition);

    /// <summary>
    /// Upsert activity data for sync operations
    /// </summary>
    Task UpsertActivityAsync(SyncRequest request, LocationInfo location, string gasType, 
        int categoryId, int fuelId, decimal quantity, decimal co2e, string calculationMethod, int userId);

    /// <summary>
    /// Get date range for sync operations
    /// </summary>
    (string startDate, string endDate) GetDateRange(int year, int month);

    /// <summary>
    /// Validate TB012 condition for security
    /// </summary>
    bool IsValidTB012Condition(string tb012Condition);
}

public class ERPSyncService : IERPSyncService
{
    private readonly IApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ERPSyncService> _logger;

    public ERPSyncService(
        IApplicationDbContext context,
        IConfiguration configuration,
        ILogger<ERPSyncService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<decimal> QueryGasQuantityAsync(string startDate, string endDate, string productCode, string tb012Condition)
    {
        try
        {
            // Validate tb012Condition to prevent SQL injection
            if (!IsValidTB012Condition(tb012Condition))
            {
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });
            }

            var connString = GetERPConnectionString();
            var query = BuildGasQuery();

            _logger.LogDebug("Executing ERP gas query for product {ProductCode} with condition {TB012Condition}", 
                productCode, tb012Condition);

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();
            using var command = new SqlCommand(query.Replace("{tb012Condition}", tb012Condition), connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);
            command.Parameters.AddWithValue("@ProductCode", productCode);
            
            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed. Product: {ProductCode}, Quantity: {Quantity}", 
                productCode, quantity);

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP gas query for product {ProductCode}", productCode);
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP gas query for product {ProductCode}", productCode);
            throw new ERPSyncException($"Unexpected error during ERP sync: {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task<decimal> QueryCO2QuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });

            var connString = GetERPConnectionString();
            var query = BuildCO2Query();

            _logger.LogDebug("Executing ERP CO2 gas query");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP CO2 gas query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
    }

    public async Task<decimal> QueryThepKhacQuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
            {
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });
            }

            var connString = GetERPConnectionString();
            var query = BuildThepKhacQuery();

            _logger.LogDebug("Executing ERP Thep Khac query with condition {TB012Condition}", tb012Condition);

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();
            using var command = new SqlCommand(query.Replace("{tb012Condition}", tb012Condition), connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);
            // using parameter for pattern to be safe
            command.Parameters.AddWithValue("@ProductCodePattern", EmissionConstants.ProductCodes.ThepKhacPattern);
            
            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Thép Khác, Quantity: {Quantity}", quantity);

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Thep Khac query");
            throw new ERPSyncException($"Database error during ERP sync (Thép Khác): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Thep Khac query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Thép Khác): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task<decimal> QueryThepNVLQuantityAsync(string startDate, string endDate, string te008Condition)
    {
        try
        {
            var connString = GetERPConnectionString();
            
            // Determine if this is Khai Quang (NOT IN) or Ba Thien (IN)
            bool isKhaiQuang = te008Condition.Contains("NOT IN");
            var query = BuildThepNVLQuery(isKhaiQuang);

            _logger.LogDebug("Executing ERP Thép NVL query for {Location}", isKhaiQuang ? "Khai Quang" : "Bá Thiện");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("Thép NVL Query Result for {Location}: {Quantity} kg", 
                isKhaiQuang ? "Khai Quang" : "Bá Thiện", quantity);

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Thép NVL query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
    }

    public async Task<decimal> QueryNhomQuantityAsync(string startDate, string endDate, string te008Condition)
    {
        try
        {
            var connString = GetERPConnectionString();
            
            // Determine if this is Khai Quang (NOT IN) or Ba Thien (IN)
            bool isKhaiQuang = te008Condition.Contains("NOT IN");
            var query = BuildNhomQuery(isKhaiQuang);

            _logger.LogDebug("Executing ERP Nhôm query for {Location}", isKhaiQuang ? "Khai Quang" : "Bá Thiện");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("Nhôm Query Result for {Location}: {Quantity} kg", 
                isKhaiQuang ? "Khai Quang" : "Bá Thiện", quantity);

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Nhôm query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
    }

    public async Task<decimal> QueryNhuaPEQuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
            {
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });
            }

            var connString = GetERPConnectionString();
            var query = BuildNhuaPEQuery();

            _logger.LogDebug("Executing ERP Nhựa PE query for pattern {Pattern}", EmissionConstants.ProductCodes.NhuaPEPattern);

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);
            command.Parameters.AddWithValue("@ProductCodePattern", EmissionConstants.ProductCodes.NhuaPEPattern);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Nhựa PE, Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Nhựa PE query");
            throw new ERPSyncException($"Database error during ERP sync (Nhựa PE): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Nhựa PE query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Nhựa PE): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task<decimal> QueryNhuaPVCQuantityAsync(string startDate, string endDate, string te008Condition)
    {
        try
        {
            if (!IsValidTB012Condition(te008Condition))
                throw new ValidationException("Invalid TE008 condition format", new { te008Condition });

            var connString = GetERPConnectionString();
            var query = BuildNhuaPVCQuery();

            _logger.LogDebug("Executing ERP Nhựa PVC query (MOCTE/MOCTC + INVTB/INVTA + COPTH/COPTG)");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            // Chuyển đổi điều kiện cho cả 3 bảng
            var te008SqlSafe = string.IsNullOrEmpty(te008Condition) ? "" : te008Condition;
            var tb012SqlSafe = te008SqlSafe.Replace("TE008", "TB012");
            var th007SqlSafe = te008SqlSafe.Replace("TE008", "TH007");
            
            var finalQuery = query
                .Replace("{te008Condition}", te008SqlSafe)
                .Replace("{tb012Condition}", tb012SqlSafe)
                .Replace("{th007Condition}", th007SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Nhựa PVC (MOC + INV + COP), Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Nhựa PVC query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Nhựa PVC query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Nhựa PVC): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task<decimal> QueryAxitH2SO4QuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
            {
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });
            }

            var connString = GetERPConnectionString();
            var query = BuildAxitH2SO4Query();

            _logger.LogDebug("Executing ERP Axit H2SO4 query for codes {Codes}", EmissionConstants.ProductCodes.AxitH2SO4Codes);

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe)
                                  .Replace("{AxitH2SO4Codes}", EmissionConstants.ProductCodes.AxitH2SO4Codes);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Axit H2SO4, Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Axit H2SO4 query");
            throw new ERPSyncException($"Database error during ERP sync (Axit H2SO4): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Axit H2SO4 query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Axit H2SO4): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task<decimal> QueryDieselNangQuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });

            var connString = GetERPConnectionString();
            var query = BuildDieselNangQuery();

            _logger.LogDebug("Executing ERP Diesel Xe Nâng query");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Diesel Xe Nâng query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
    }

    public async Task<decimal> QueryDieselTaiQuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });

            var connString = GetERPConnectionString();
            var query = BuildDieselTaiQuery();

            _logger.LogDebug("Executing ERP Diesel Xe Tải query");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Diesel Xe Tải query");
            throw new ERPSyncException($"Database error during ERP sync: {ex.Message}", "SQL_ERROR", ex);
        }
    }

    public async Task<decimal> QueryPhanBonQuantityAsync(string startDate, string endDate, string tb012Condition)
    {
        try
        {
            if (!IsValidTB012Condition(tb012Condition))
            {
                throw new ValidationException("Invalid TB012 condition format", new { tb012Condition });
            }

            var connString = GetERPConnectionString();
            var query = BuildPhanBonQuery();

            _logger.LogDebug("Executing ERP Phân bón query for codes {Codes}", EmissionConstants.ProductCodes.PhanBonCodes);

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            var tb012SqlSafe = string.IsNullOrEmpty(tb012Condition) ? "" : tb012Condition;
            var finalQuery = query.Replace("{tb012Condition}", tb012SqlSafe)
                                  .Replace("{PhanBonCodes}", EmissionConstants.ProductCodes.PhanBonCodes);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Phân bón, Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Phân bón query");
            throw new ERPSyncException($"Database error during ERP sync (Phân bón): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Phân bón query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Phân bón): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    public async Task UpsertActivityAsync(SyncRequest request, LocationInfo location, string gasType, 
        int categoryId, int fuelId, decimal quantity, decimal co2e, string calculationMethod, int userId)
    {
        try
        {
            var existingActivity = await _context.Activities
                .FirstOrDefaultAsync(a => 
                    a.Year == request.Year && 
                    a.Month == request.Month && 
                    a.LocationId == location.LocationId && 
                    a.CategoryId == categoryId && 
                    a.FuelId == fuelId);

            if (existingActivity != null)
            {
                // Update existing activity
                existingActivity.Quantity = quantity;
                existingActivity.DataSourceId = EmissionConstants.DataSourceIds.ERPStatistics;
                existingActivity.EquipmentName = "Tổng hợp từ ERP";
                existingActivity.SourceName = gasType;
                existingActivity.CO2eq = co2e;
                existingActivity.CalculationMethod = calculationMethod;
            }
            else
            {
                // Create new activity
                var newActivity = new Activity
                {
                    CategoryId = categoryId,
                    FuelId = fuelId,
                    LocationId = location.LocationId,
                    DataSourceId = EmissionConstants.DataSourceIds.ERPStatistics,
                    Quantity = quantity,
                    Year = request.Year,
                    Month = request.Month,
                    EquipmentName = "Tổng hợp từ ERP",
                    SourceName = gasType,
                    CO2eq = co2e,
                    CalculationMethod = calculationMethod,
                    CreatedBy = userId,
                    CreatedAt = DateTime.UtcNow.AddHours(7) // UTC+7 for Vietnam
                };

                await _context.Activities.AddAsync(newActivity);
            }

            _logger.LogInformation("Activity upserted successfully for {GasType} at {LocationName}", gasType, location.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting activity for {GasType} at {LocationName}", gasType, location.Name);
            throw new ERPSyncException($"Failed to upsert activity: {ex.Message}", "UPSERT_ERROR", ex);
        }
    }

    public (string startDate, string endDate) GetDateRange(int year, int month)
    {
        var startDate = new DateTime(year, month, 1).ToString("yyyyMMdd");
        var endDate = new DateTime(year, month, DateTime.DaysInMonth(year, month)).ToString("yyyyMMdd");
        return (startDate, endDate);
    }

    public bool IsValidTB012Condition(string tb012Condition)
    {
        if (string.IsNullOrWhiteSpace(tb012Condition))
            return false;

        // Allow original TB012 patterns for INVTB-based queries
        var allowedPatterns = new[]
        {
            EmissionConstants.TB012Conditions.KhaiQuangCondition,
            EmissionConstants.TB012Conditions.BaThienCondition
        };

        // Also allow TE008 variants (for MOCTE-based queries like Sơn nước)
        var te008Variants = allowedPatterns.Select(p => p
            .Replace("CMSMC.MC001 NOT IN", "TE008 NOT IN")
            .Replace("CMSMC.MC001 IN", "TE008 IN")
        );

        var allAllowed = allowedPatterns.Concat(te008Variants);
        return allAllowed.Contains(tb012Condition.Trim());
    }

    private string GetERPConnectionString()
    {
        var connString = _configuration.GetConnectionString("ERPConnect");
        if (string.IsNullOrEmpty(connString))
        {
            throw new ConfigurationException("ERP connection string not configured");
        }
        return connString;
    }

    private static string BuildGasQuery()
    {
        return @"
            SELECT ISNULL(SUM(
                CASE 
                    WHEN UPPER(TB008) NOT LIKE '%KG%' THEN TB022
                    WHEN UPPER(TB008) LIKE '%KG%' THEN TB007
                    ELSE 0
                END
            ), 0) AS [TongSL]
            FROM VPIC1_NEW.dbo.INVTB 
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (TB001 = TA001 AND TB002 = TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (TB004 = MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (TB012 = MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (TA001 = MQ001)
            WHERE INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
            AND INVTB.TB004 = @ProductCode
            AND INVTA.TA006 = 'Y'
            {tb012Condition}
            AND INVTB.TB001 <> '1108'
            AND CMSMQ.MQ008 = '3'";
    }

    private static string BuildThepKhacQuery()
    {
        return @"
            SELECT SUM(
                CASE 
                    WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN ISNULL(INVTB.TB007, 0)
                    ELSE ISNULL(INVTB.TB022, 0)
                END
            ) AS [TongSLThucLanh]
            FROM VPIC1_NEW.dbo.INVTB
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
            WHERE 
            INVTB.TB004 LIKE @ProductCodePattern
            AND INVTA.TA006 = 'Y'
            AND INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
            {tb012Condition}
            AND CMSMQ.MQ008 = '3'";
    }

    private static string BuildNhuaPEQuery()
    {
        return @"
            SELECT ISNULL(SUM(
                CASE 
                    WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN INVTB.TB022
                    WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN INVTB.TB007
                    ELSE 0
                END
            ), 0) AS [TongSLThucLanh]
            FROM VPIC1_NEW.dbo.INVTB
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
            WHERE 
            INVTB.TB004 LIKE @ProductCodePattern
            AND INVTA.TA006 = 'Y'
            AND INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
            {tb012Condition}
            AND CMSMQ.MQ008 = '3'";
    }

    private static string BuildAxitH2SO4Query()
    {
        return @"
            SELECT ISNULL(SUM(
                CASE 
                    WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN INVTB.TB022
                    WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN INVTB.TB007
                    ELSE 0
                END
            ), 0) AS [TongSLThucLanh]
            FROM VPIC1_NEW.dbo.INVTB
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
            WHERE 
            INVTB.TB004 IN ({AxitH2SO4Codes})
            AND INVTA.TA006 = 'Y'
            AND INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
            {tb012Condition}
            AND CMSMQ.MQ008 = '3'";
    }

    private static string BuildDieselNangQuery()
    {
        return @"
            SELECT ISNULL(SUM(TB007), 0) AS [TongSL]
            FROM VPIC1_NEW.dbo.INVTB 
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (TB001 = TA001 AND TB002 = TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (TB004 = MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (TB012 = MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (TA001 = MQ001)
            WHERE INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
            AND INVTB.TB004 = 'CH03FU0005'
            {tb012Condition}
            AND INVTA.TA006 = 'Y' 
            AND CMSMQ.MQ008 = '3'
            AND (
                LOWER(REPLACE(REPLACE(INVTA.TA005,' ',''),'-','')) COLLATE Latin1_General_CI_AI LIKE '%xn%'
                OR 
                LOWER(REPLACE(REPLACE(INVTA.TA005,' ',''),'-','')) COLLATE Latin1_General_CI_AI LIKE '%xenang%'
            )";
    }

    private static string BuildDieselTaiQuery()
    {
        var truckPlatesInClause = EmissionConstants.VehicleLicensePlates.GetTruckPlatesInClause();
        
        return $@"
            SELECT ISNULL(SUM(TB007), 0) AS [TongSL]
            FROM VPIC1_NEW.dbo.INVTB 
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (TB001 = TA001 AND TB002 = TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (TB004 = MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (TB012 = MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (TA001 = MQ001)
            WHERE INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
            AND INVTB.TB004 = 'CH03FU0005'
            {{tb012Condition}}
            AND INVTA.TA006 = 'Y' 
            AND CMSMQ.MQ008 = '3'
            AND REPLACE(REPLACE(INVTA.TA005, ' ', ''), '-', '') IN ({truckPlatesInClause})";
    }

    private static string BuildPhanBonQuery()
    {
        return @"
            SELECT ISNULL(SUM(
                CASE 
                    WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN INVTB.TB022
                    WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN INVTB.TB007
                    ELSE 0
                END
            ), 0) AS [TongSLThucLanh]
            FROM VPIC1_NEW.dbo.INVTB
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
            WHERE 
            INVTB.TB004 IN ({PhanBonCodes})
            AND INVTA.TA006 = 'Y'
            AND INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
            {tb012Condition}
            AND CMSMQ.MQ008 = '3'";
    }

    public async Task<decimal> QuerySonNuocQuantityAsync(string startDate, string endDate, string te008Condition)
    {
        try
        {
            if (!IsValidTB012Condition(te008Condition))
                throw new ValidationException("Invalid TE008 condition format", new { te008Condition });

            var connString = GetERPConnectionString();
            var query = BuildSonNuocQuery();

            _logger.LogDebug("Executing ERP Sơn nước query (MOCTE/MOCTC + INVTB/INVTA + COPTH/COPTG)");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            // Chuyển đổi điều kiện cho cả 3 bảng
            var te008SqlSafe = string.IsNullOrEmpty(te008Condition) ? "" : te008Condition;
            var tb012SqlSafe = te008SqlSafe.Replace("TE008", "TB012");
            var th007SqlSafe = te008SqlSafe.Replace("TE008", "TH007");
            
            var finalQuery = query
                .Replace("{te008Condition}", te008SqlSafe)
                .Replace("{tb012Condition}", tb012SqlSafe)
                .Replace("{th007Condition}", th007SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Sơn nước (MOC + INV + COP), Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Sơn nước query");
            throw new ERPSyncException($"Database error during ERP sync (Sơn nước): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Sơn nước query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Sơn nước): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    private static string BuildSonNuocQuery()
    {
        // Sơn nước: Cộng cả 3 nguồn (MOC + INV + COP) vì ghi nhận khác nhau
        // Sử dụng UNION ALL để gộp dữ liệu từ 3 nguồn với GROUP BY
        // MOC: Lãnh (54/55) = +1, Trả (56/57) = -1
        // INV: Giảm kho (MQ010='-1') = +1, Tăng kho (MQ010='1') = -1
        // COP: Giảm kho (MQ010='-1') = +1, Tăng kho (MQ010='1') = -1
        return @"
            SELECT SUM(Tong_So_Luong) AS [TongSL]
            FROM (
                SELECT 
                    Ma_NVL,
                    Ten_NVL,
                    Ma_Kho,
                    SUM(So_Luong) AS Tong_So_Luong
                FROM (
                    -- Phần A: MOCTE/MOCTC - Lãnh/Trả (Lệnh sản xuất)
                    SELECT 
                        MB.MB001 AS Ma_NVL,
                        MB.MB002 AS Ten_NVL,
                        TE.TE008 AS Ma_Kho,
                        CASE 
                            WHEN UPPER(TE.TE006) NOT LIKE '%KG%' THEN TE.TE021
                            WHEN UPPER(TE.TE006) LIKE '%KG%' THEN TE.TE005
                            ELSE 0
                        END *
                        CASE 
                            WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1  -- Trả liệu
                            ELSE 1  -- Lãnh liệu (54%, 55%)
                        END AS So_Luong
                    FROM VPIC1_NEW.dbo.MOCTE TE
                    LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
                    LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
                    LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
                    WHERE 
                        TE.TE004 LIKE '%MT11L%'
                        AND TC.TC009 = 'Y'
                        AND TC.TC014 BETWEEN @StartDate AND @EndDate
                        AND MB.MB025 = 'P'
                        AND MC.MC007 NOT LIKE '%NCC%'
                        AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                        {te008Condition}
                    
                    UNION ALL
                    
                    -- Phần B: INVTB/INVTA - Giảm/Tăng (Đơn xuất kho)
                    SELECT 
                        MB.MB001 AS Ma_NVL,
                        MB.MB002 AS Ten_NVL,
                        TB.TB012 AS Ma_Kho,
                        CASE 
                            WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TB.TB022
                            WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TB.TB007
                            ELSE 0
                        END *
                        CASE 
                            WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                            WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                            ELSE 0
                        END AS So_Luong
                    FROM VPIC1_NEW.dbo.INVTB TB
                    LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
                    LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
                    LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
                    LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
                    WHERE 
                        TB.TB004 LIKE '%MT11L%'
                        AND TA.TA006 = 'Y'
                        AND TA.TA014 BETWEEN @StartDate AND @EndDate
                        AND MB.MB025 = 'P'
                        AND MC.MC007 NOT LIKE '%NCC%'
                        AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                        {tb012Condition}
                        AND MQ.MQ008 = '3'
                    
                    UNION ALL
                    
                    -- Phần C: COPTH/COPTG - Đơn bán hàng
                    SELECT 
                        MB.MB001 AS Ma_NVL,
                        MB.MB002 AS Ten_NVL,
                        TH.TH007 AS Ma_Kho,
                        CASE 
                            WHEN UPPER(TH.TH009) NOT LIKE '%KG%' THEN TH.TH039
                            WHEN UPPER(TH.TH009) LIKE '%KG%' THEN TH.TH008
                            ELSE 0
                        END *
                        CASE 
                            WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                            WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                            ELSE 0
                        END AS So_Luong
                    FROM VPIC1_NEW.dbo.COPTH TH
                    LEFT JOIN VPIC1_NEW.dbo.COPTG TG ON (TH.TH001 = TG.TG001 AND TH.TH002 = TG.TG002)
                    LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TH.TH004 = MB.MB001)
                    LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TH.TH007 = MC.MC001)
                    LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TG.TG001 = MQ.MQ001)
                    WHERE 
                        TH.TH004 LIKE '%MT11L%'
                        AND TG.TG023 = 'Y'
                        AND TG.TG003 BETWEEN @StartDate AND @EndDate
                        AND MB.MB025 = 'P'
                        AND MC.MC007 NOT LIKE '%NCC%'
                        AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                        {th007Condition}
                ) AS T
                GROUP BY Ma_NVL, Ten_NVL, Ma_Kho
                HAVING SUM(So_Luong) <> 0
            ) AS Grouped";
    }

    public async Task<decimal> QuerySonBotQuantityAsync(string startDate, string endDate, string te008Condition)
    {
        try
        {
            if (!IsValidTB012Condition(te008Condition))
                throw new ValidationException("Invalid TE008 condition format", new { te008Condition });

            var connString = GetERPConnectionString();
            var query = BuildSonBotQuery();

            _logger.LogDebug("Executing ERP Sơn bột query (MOCTE/MOCTC + INVTB/INVTA + COPTH/COPTG)");

            using var connection = new SqlConnection(connString);
            await connection.OpenAsync();

            // Chuyển đổi điều kiện cho cả 3 bảng
            var te008SqlSafe = string.IsNullOrEmpty(te008Condition) ? "" : te008Condition;
            var tb012SqlSafe = te008SqlSafe.Replace("TE008", "TB012");
            var th007SqlSafe = te008SqlSafe.Replace("TE008", "TH007");
            
            var finalQuery = query
                .Replace("{te008Condition}", te008SqlSafe)
                .Replace("{tb012Condition}", tb012SqlSafe)
                .Replace("{th007Condition}", th007SqlSafe);

            using var command = new SqlCommand(finalQuery, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            var result = await command.ExecuteScalarAsync();
            var quantity = result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0;

            _logger.LogInformation("ERP query completed for Sơn bột (MOC + INV + COP), Quantity: {Quantity}", quantity);
            return quantity;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error during ERP Sơn bột query");
            throw new ERPSyncException($"Database error during ERP sync (Sơn bột): {ex.Message}", "SQL_ERROR", ex);
        }
        catch (Exception ex) when (!(ex is ERPSyncException))
        {
            _logger.LogError(ex, "Unexpected error during ERP Sơn bột query");
            throw new ERPSyncException($"Unexpected error during ERP sync (Sơn bột): {ex.Message}", "UNEXPECTED_ERROR", ex);
        }
    }

    private static string BuildSonBotQuery()
    {
        // Sơn bột: Cộng cả 3 nguồn (MOC + INV + COP) giống Sơn nước, chỉ khác pattern %MT11D%
        // Sử dụng UNION ALL để gộp dữ liệu từ 3 nguồn
        return @"
            SELECT SUM(So_Luong) AS [TongSL]
            FROM (
                -- Phần A: MOCTE/MOCTC - Lãnh/Trả (Lệnh sản xuất)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TE.TE021
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TE.TE005
                        ELSE 0
                    END *
                    CASE 
                        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1  -- Trả liệu
                        ELSE 1  -- Lãnh liệu (54%, 55%)
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.MOCTE TE
                LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
                WHERE 
                    TE.TE004 LIKE '%MT11D%'
                    AND TC.TC009 = 'Y'
                    AND TC.TC014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {te008Condition}
                
                UNION ALL
                
                -- Phần B: INVTB/INVTA - Giảm/Tăng (Đơn xuất kho)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TB.TB022
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TB.TB007
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.INVTB TB
                LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
                WHERE 
                    TB.TB004 LIKE '%MT11D%'
                    AND TA.TA006 = 'Y'
                    AND TA.TA014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {tb012Condition}
                    AND MQ.MQ008 = '3'
                
                UNION ALL
                
                -- Phần C: COPTH/COPTG - Đơn bán hàng
                SELECT 
                    CASE 
                        WHEN UPPER(TH.TH009) NOT LIKE '%KG%' THEN TH.TH039
                        WHEN UPPER(TH.TH009) LIKE '%KG%' THEN TH.TH008
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.COPTH TH
                LEFT JOIN VPIC1_NEW.dbo.COPTG TG ON (TH.TH001 = TG.TG001 AND TH.TH002 = TG.TG002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TH.TH004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TH.TH007 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TG.TG001 = MQ.MQ001)
                WHERE 
                    TH.TH004 LIKE '%MT11D%'
                    AND TG.TG023 = 'Y'
                    AND TG.TG003 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {th007Condition}
            ) AS T";
    }

    private static string BuildNhuaPVCQuery()
    {
        // Nhựa PVC: Cộng cả 3 nguồn (MOC + INV + COP) giống Sơn nước/Sơn bột
        // Sử dụng UNION ALL để gộp dữ liệu từ 3 nguồn
        return @"
            SELECT SUM(So_Luong) AS [TongSL]
            FROM (
                -- Phần A: MOCTE/MOCTC - Lãnh/Trả (Lệnh sản xuất)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TE.TE021
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TE.TE005
                        ELSE 0
                    END *
                    CASE 
                        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1  -- Trả liệu
                        ELSE 1  -- Lãnh liệu (54%, 55%)
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.MOCTE TE
                LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
                WHERE 
                    TE.TE004 LIKE '%MT0[1-9]P%'
                    AND TC.TC009 = 'Y'
                    AND TC.TC014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {te008Condition}
                
                UNION ALL
                
                -- Phần B: INVTB/INVTA - Giảm/Tăng (Đơn xuất kho)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TB.TB022
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TB.TB007
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.INVTB TB
                LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
                WHERE 
                    TB.TB004 LIKE '%MT0[1-9]P%'
                    AND TA.TA006 = 'Y'
                    AND TA.TA014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {tb012Condition}
                    AND MQ.MQ008 = '3'
                
                UNION ALL
                
                -- Phần C: COPTH/COPTG - Đơn bán hàng
                SELECT 
                    CASE 
                        WHEN UPPER(TH.TH009) NOT LIKE '%KG%' THEN TH.TH039
                        WHEN UPPER(TH.TH009) LIKE '%KG%' THEN TH.TH008
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.COPTH TH
                LEFT JOIN VPIC1_NEW.dbo.COPTG TG ON (TH.TH001 = TG.TG001 AND TH.TH002 = TG.TG002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TH.TH004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TH.TH007 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TG.TG001 = MQ.MQ001)
                WHERE 
                    TH.TH004 LIKE '%MT0[1-9]P%'
                    AND TG.TG023 = 'Y'
                    AND TG.TG003 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    {th007Condition}
            ) AS T";
    }

    private static string BuildCO2Query()
    {
        return @"
            SELECT ISNULL(SUM(CASE WHEN UPPER(TB008) NOT LIKE '%KG%' THEN TB022 WHEN UPPER(TB008) LIKE '%KG%' THEN TB007 ELSE 0 END), 0) AS [TongSL]
            FROM VPIC1_NEW.dbo.INVTB 
            LEFT JOIN VPIC1_NEW.dbo.INVTA ON (TB001 = TA001 AND TB002 = TA002)
            LEFT JOIN VPIC1_NEW.dbo.INVMB ON (TB004 = MB001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (TB012 = MC001)
            LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (TA001 = MQ001)
            WHERE INVTB.TB004 IN ('CH04GA0001', 'CH04GA0008')
            AND INVTA.TA006 = 'Y'
            AND INVTA.TA014 >= @StartDate 
            AND INVTA.TA014 <= @EndDate
            AND INVMB.MB025 = 'P'
            AND CMSMC.MC007 NOT LIKE '%NCC%'
            AND CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%'
            {tb012Condition}
            AND CMSMQ.MQ008 = '3'";
    }

    private static string BuildThepNVLQuery(bool isKhaiQuang)
    {
        // Sử dụng danh sách 27 mã kho chuẩn từ EmissionConstants
        var warehouseList = EmissionConstants.TB012Conditions.GetWarehouseList();
        
        string te008Condition, tb012Condition, th007Condition;
        
        if (isKhaiQuang)
        {
            // Khai Quang: NOT IN (27 mã)
            te008Condition = $"AND TE.TE008 NOT IN ({warehouseList})";
            tb012Condition = $"AND TB.TB012 NOT IN ({warehouseList})";
            th007Condition = $"AND TH.TH007 NOT IN ({warehouseList})";
        }
        else
        {
            // Bá Thiện: IN (27 mã)
            te008Condition = $"AND TE.TE008 IN ({warehouseList})";
            tb012Condition = $"AND TB.TB012 IN ({warehouseList})";
            th007Condition = $"AND TH.TH007 IN ({warehouseList})";
        }
        
        // Thép NVL: Query mới với CTE (Common Table Expression) - 3 nguồn: MOC + INV + COP
        // Tính theo MaNVL, MaKho, Thang và tổng hợp cuối cùng
        return @"
            WITH WarehouseList AS (
                SELECT Kho
                FROM (VALUES " + warehouseList.Replace("'", "").Split(',').Select(k => $"('{k.Trim()}')").Aggregate((a, b) => $"{a},{b}") + @") v(Kho)
            ),
            Detail AS (
                -- 🔹 MOC (lãnh & trả NVL sản xuất)
                SELECT
                    TE.TE004 AS MaNVL,
                    TE.TE008 AS MaKho,
                    LEFT(TC.TC014, 6) AS Thang,
                    CASE
                        WHEN TC.TC001 LIKE '54%' OR TC.TC001 LIKE '55%' THEN 1
                        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1
                        ELSE 0
                    END *
                    CASE
                        WHEN UPPER(TE.TE006) LIKE '%KG%' THEN ISNULL(TE.TE005, 0)
                        ELSE ISNULL(TE.TE021, 0)
                    END AS SoLuongKy
                FROM VPIC1_NEW.dbo.MOCTE TE
                JOIN VPIC1_NEW.dbo.MOCTC TC ON TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002
                JOIN VPIC1_NEW.dbo.INVMB MB ON MB.MB001 = TE.TE004
                JOIN VPIC1_NEW.dbo.CMSMC MC ON MC.MC001 = TE.TE008
                WHERE TC.TC009 = 'Y'
                    AND TC.TC014 >= @StartDate
                    AND TC.TC014 <= @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND TE.TE004 LIKE '%MT0[1-7]S%'
                    " + te008Condition.Replace("TE.TE008", "TE.TE008") + @"
                
                UNION ALL
                
                -- 🔹 INV (xuất / nhập kho)
                SELECT
                    TB.TB004 AS MaNVL,
                    TB.TB012 AS MaKho,
                    LEFT(TA.TA014, 6) AS Thang,
                    CASE
                        WHEN MQ.MQ010 = '-1' THEN 1   -- xuất
                        WHEN MQ.MQ010 = '1' THEN -1   -- nhập (trả)
                        ELSE 0
                    END *
                    CASE
                        WHEN UPPER(TB.TB008) LIKE '%KG%' THEN ISNULL(TB.TB007, 0)
                        ELSE ISNULL(TB.TB022, 0)
                    END AS SoLuongKy
                FROM VPIC1_NEW.dbo.INVTB TB
                JOIN VPIC1_NEW.dbo.INVTA TA ON TA.TA001 = TB.TB001 AND TA.TA002 = TB.TB002
                JOIN VPIC1_NEW.dbo.INVMB MB ON MB.MB001 = TB.TB004
                JOIN VPIC1_NEW.dbo.CMSMC MC ON MC.MC001 = TB.TB012
                JOIN VPIC1_NEW.dbo.CMSMQ MQ ON MQ.MQ001 = TA.TA001
                WHERE TA.TA006 = 'Y'
                    AND TA.TA014 >= @StartDate
                    AND TA.TA014 <= @EndDate
                    AND MQ.MQ008 = '3'
                    AND MQ.MQ010 IN ('-1', '1')
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND TB.TB004 LIKE '%MT0[1-7]S%'
                    " + tb012Condition.Replace("TB.TB012", "TB.TB012") + @"
                
                UNION ALL
                
                -- 🔹 COP (đơn bán hàng)
                SELECT
                    TH.TH004 AS MaNVL,
                    TH.TH007 AS MaKho,
                    LEFT(TG.TG003, 6) AS Thang,
                    CASE
                        WHEN MQ.MQ010 = '-1' THEN 1   -- xuất
                        WHEN MQ.MQ010 = '1' THEN -1   -- nhập
                        ELSE 0
                    END *
                    CASE
                        WHEN UPPER(TH.TH009) LIKE '%KG%' THEN ISNULL(TH.TH008, 0)
                        ELSE ISNULL(TH.TH039, 0)
                    END AS SoLuongKy
                FROM VPIC1_NEW.dbo.COPTH TH
                JOIN VPIC1_NEW.dbo.COPTG TG ON TG.TG001 = TH.TH001 AND TG.TG002 = TH.TH002
                JOIN VPIC1_NEW.dbo.INVMB MB ON MB.MB001 = TH.TH004
                JOIN VPIC1_NEW.dbo.CMSMC MC ON MC.MC001 = TH.TH007
                JOIN VPIC1_NEW.dbo.CMSMQ MQ ON MQ.MQ001 = TG.TG001
                WHERE TG.TG023 = 'Y'
                    AND TG.TG003 >= @StartDate
                    AND TG.TG003 <= @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND TH.TH004 LIKE '%MT0[1-7]S%'
                    " + th007Condition.Replace("TH.TH007", "TH.TH007") + @"
            )
            -- 🔥 FINAL: GROUP và tổng hợp
            SELECT
                SUM(SoLuongKy) AS TongSL
            FROM Detail
            HAVING SUM(SoLuongKy) <> 0";
    }
    
    private static string BuildNhomQuery(bool isKhaiQuang)
    {
        // Sử dụng danh sách 27 mã kho chuẩn từ EmissionConstants
        var warehouseList = EmissionConstants.TB012Conditions.GetWarehouseList();
        
        string te008Condition, tb012Condition, th007Condition;
        
        if (isKhaiQuang)
        {
            // Khai Quang: NOT IN (27 mã)
            te008Condition = $"AND TE.TE008 NOT IN ({warehouseList})";
            tb012Condition = $"AND TB.TB012 NOT IN ({warehouseList})";
            th007Condition = $"AND TH.TH007 NOT IN ({warehouseList})";
        }
        else
        {
            // Bá Thiện: IN (27 mã)
            te008Condition = $"AND TE.TE008 IN ({warehouseList})";
            tb012Condition = $"AND TB.TB012 IN ({warehouseList})";
            th007Condition = $"AND TH.TH007 IN ({warehouseList})";
        }
        
        // Nhôm: Cộng cả 3 nguồn (MOC + INV + COP) vì ghi nhận khác nhau
        return @"
            SELECT SUM(So_Luong) AS [TongSL]
            FROM (
                -- Phần A: MOCTE/MOCTC - Lãnh/Trả (Lệnh sản xuất)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TE.TE021
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TE.TE005
                        ELSE 0
                    END *
                    CASE 
                        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1  -- Trả liệu
                        ELSE 1  -- Lãnh liệu (54%, 55%)
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.MOCTE TE
                LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
                WHERE 
                    TE.TE004 LIKE '%MT0[1-8]A%'
                    AND TC.TC009 = 'Y'
                    AND TC.TC014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    " + te008Condition + @"
                
                UNION ALL
                
                -- Phần B: INVTB/INVTA - Giảm/Tăng (Đơn xuất kho)
                SELECT 
                    CASE 
                        WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TB.TB022
                        WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TB.TB007
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.INVTB TB
                LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
                WHERE 
                    TB.TB004 LIKE '%MT0[1-8]A%'
                    AND TA.TA006 = 'Y'
                    AND TA.TA014 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    " + tb012Condition + @"
                    AND MQ.MQ008 = '3'
                
                UNION ALL
                
                -- Phần C: COPTH/COPTG - Đơn bán hàng
                SELECT 
                    CASE 
                        WHEN UPPER(TH.TH009) NOT LIKE '%KG%' THEN TH.TH039
                        WHEN UPPER(TH.TH009) LIKE '%KG%' THEN TH.TH008
                        ELSE 0
                    END *
                    CASE 
                        WHEN MQ.MQ010 = '-1' THEN 1   -- Giảm kho (xuất)
                        WHEN MQ.MQ010 = '1' THEN -1   -- Tăng kho (nhập)
                        ELSE 0
                    END AS So_Luong
                FROM VPIC1_NEW.dbo.COPTH TH
                LEFT JOIN VPIC1_NEW.dbo.COPTG TG ON (TH.TH001 = TG.TG001 AND TH.TH002 = TG.TG002)
                LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TH.TH004 = MB.MB001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TH.TH007 = MC.MC001)
                LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TG.TG001 = MQ.MQ001)
                WHERE 
                    TH.TH004 LIKE '%MT0[1-8]A%'
                    AND TG.TG023 = 'Y'
                    AND TG.TG003 BETWEEN @StartDate AND @EndDate
                    AND MB.MB025 = 'P'
                    AND MC.MC007 NOT LIKE '%NCC%'
                    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
                    " + th007Condition + @"
            ) AS T";
    }
}
