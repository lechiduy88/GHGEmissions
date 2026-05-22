using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.API.Helpers;
using Microsoft.Extensions.Primitives;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class DashboardController : ControllerBase
{
    private readonly IActivityRepository _activityRepository;
    private readonly ILogger<DashboardController> _logger;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);

    public DashboardController(
        IActivityRepository activityRepository,
        ILogger<DashboardController> logger,
        IMemoryCache cache)
    {
        _activityRepository = activityRepository;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Get dashboard summary with total CO2eq by scope
    /// </summary>
    /// <param name="yearFrom">Start year (optional)</param>
    /// <param name="monthFrom">Start month (optional)</param>
    /// <param name="yearTo">End year (optional)</param>
    /// <param name="monthTo">End month (optional)</param>
    /// <param name="locationId">Location ID filter (optional)</param>
    /// <returns>Dashboard summary data</returns>
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponseDto<DashboardSummaryDto>>> GetSummary(
        [FromQuery] int? yearFrom,
        [FromQuery] int? monthFrom,
        [FromQuery] int? yearTo,
        [FromQuery] int? monthTo,
        [FromQuery] int? locationId)
    {
        try
        {
            // Generate cache key based on parameters
            var cacheKey = $"dashboard_summary_{yearFrom}_{monthFrom}_{yearTo}_{monthTo}_{locationId?.ToString() ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out DashboardSummaryDto? cachedSummary) && cachedSummary != null)
            {
                _logger.LogInformation("Dashboard summary retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<DashboardSummaryDto>.SuccessResponse(
                    cachedSummary,
                    "Lấy tổng quan dashboard thành công (từ cache)"
                ));
            }

            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                    
                .Include(a => a.Location)
                .Where(a => a.CO2eq.HasValue)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            // Apply period filters (Year/Month based) - Fixed logic
            if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value; // e.g., 202502 for Feb 2025
                var toDate = yearTo.Value * 100 + monthTo.Value; // e.g., 202603 for Mar 2026
                
                query = query.Where(a => 
                    (a.Year * 100 + a.Month) >= fromDate &&
                    (a.Year * 100 + a.Month) <= toDate
                );
            }
            else if (yearFrom.HasValue && monthFrom.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) >= fromDate);
            }
            else if (yearTo.HasValue && monthTo.HasValue)
            {
                var toDate = yearTo.Value * 100 + monthTo.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) <= toDate);
            }

            // Apply location filter
            if (locationId.HasValue)
            {
                query = query.Where(a => a.LocationId == locationId.Value);
            }

            var activities = await query.ToListAsync();

            // Calculate totals by scope
            var scope1Total = activities
                .Where(a => a.EmissionCategory.ScopeName == "Phạm vi 1")
                .Sum(a => a.CO2eq!.Value);

            var scope2Total = activities
                .Where(a => a.EmissionCategory.ScopeName == "Phạm vi 2")
                .Sum(a => a.CO2eq!.Value);

            var scope3Total = activities
                .Where(a => a.EmissionCategory.ScopeName == "Phạm vi 3")
                .Sum(a => a.CO2eq!.Value);

            var totalCO2eq = scope1Total + scope2Total + scope3Total;

            // Calculate percentages
            var scope1Percentage = totalCO2eq > 0
                ? Math.Round((scope1Total / totalCO2eq) * 100, 2)
                : 0;

            var scope2Percentage = totalCO2eq > 0
                ? Math.Round((scope2Total / totalCO2eq) * 100, 2)
                : 0;

            var scope3Percentage = totalCO2eq > 0
                ? Math.Round((scope3Total / totalCO2eq) * 100, 2)
                : 0;

            var summary = new DashboardSummaryDto
            {
                TotalCO2eq = totalCO2eq,
                Scope1 = scope1Total,
                Scope2 = scope2Total,
                Scope3 = scope3Total,
                Scope1Percentage = scope1Percentage,
                Scope2Percentage = scope2Percentage,
                Scope3Percentage = scope3Percentage,
                Period = new PeriodDto
                {
                    From = yearFrom.HasValue && monthFrom.HasValue 
                        ? new DateTime(yearFrom.Value, monthFrom.Value, 1) 
                        : null,
                    To = yearTo.HasValue && monthTo.HasValue 
                        ? new DateTime(yearTo.Value, monthTo.Value, DateTime.DaysInMonth(yearTo.Value, monthTo.Value)) 
                        : null
                }
            };

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration)
                .AddExpirationToken(new CancellationChangeToken(DashboardCacheSignal.Token));

            _cache.Set(cacheKey, summary, cacheOptions);
            _logger.LogInformation("Dashboard summary cached with key: {CacheKey}", cacheKey);

            return Ok(ApiResponseDto<DashboardSummaryDto>.SuccessResponse(
                summary,
                "Lấy tổng quan dashboard thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting dashboard summary");
            return StatusCode(500, ApiResponseDto<DashboardSummaryDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy tổng quan dashboard",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emissions data grouped by scope
    /// </summary>
    /// <param name="yearFrom">Start year (optional)</param>
    /// <param name="monthFrom">Start month (optional)</param>
    /// <param name="yearTo">End year (optional)</param>
    /// <param name="monthTo">End month (optional)</param>
    /// <param name="locationId">Location ID filter (optional)</param>
    /// <returns>List of emissions grouped by scope</returns>
    [HttpGet("by-scope")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>> GetByScope(
        [FromQuery] int? yearFrom,
        [FromQuery] int? monthFrom,
        [FromQuery] int? yearTo,
        [FromQuery] int? monthTo,
        [FromQuery] int? locationId)
    {
        try
        {
            // Generate cache key based on parameters
            var cacheKey = $"dashboard_by_scope_{yearFrom}_{monthFrom}_{yearTo}_{monthTo}_{locationId?.ToString() ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out IEnumerable<ScopeEmissionDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard by-scope data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<ScopeEmissionDto>>.SuccessResponse(
                    cachedData,
                    "Lấy dữ liệu phát thải theo phạm vi thành công (từ cache)"
                ));
            }

            // Get all unique scope names from activities
            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                .Include(a => a.Location)
                .Where(a => a.CO2eq.HasValue)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            // Apply period filters (Year/Month based) - Fixed logic
            if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                var toDate = yearTo.Value * 100 + monthTo.Value;
                
                query = query.Where(a => 
                    (a.Year * 100 + a.Month) >= fromDate &&
                    (a.Year * 100 + a.Month) <= toDate
                );
            }
            else if (yearFrom.HasValue && monthFrom.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) >= fromDate);
            }
            else if (yearTo.HasValue && monthTo.HasValue)
            {
                var toDate = yearTo.Value * 100 + monthTo.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) <= toDate);
            }

            if (locationId.HasValue)
            {
                query = query.Where(a => a.LocationId == locationId.Value);
            }

            var activities = await query.ToListAsync();

            // Calculate total for percentage calculation
            var totalCO2eq = activities.Sum(a => a.CO2eq!.Value);

            // Group activities by scope and create DTOs
            var scopeEmissions = activities
                .GroupBy(a => a.EmissionCategory.ScopeName)
                .Select(g => new
                {
                    ScopeName = g.Key,
                    Activities = g.ToList()
                })
                .OrderBy(s => s.ScopeName) // Order by scope name
                .Select(s =>
                {
                    var scopeTotal = s.Activities.Sum(a => a.CO2eq!.Value);
                    var percentage = totalCO2eq > 0
                        ? Math.Round((scopeTotal / totalCO2eq) * 100, 2)
                        : 0;

                    // Extract scope number from "Phạm vi X" format
                    var scopeId = s.ScopeName.Contains("1") ? 1 : s.ScopeName.Contains("2") ? 2 : 3;

                    return new ScopeEmissionDto
                    {
                        ScopeId = scopeId,
                        ScopeName = s.ScopeName,
                        Description = s.Activities.FirstOrDefault()?.EmissionCategory.Description,
                        TotalCO2eq = scopeTotal,
                        Percentage = percentage,
                        ActivityCount = s.Activities.Count
                    };
                })
                .ToList();

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration)
                .AddExpirationToken(new CancellationChangeToken(DashboardCacheSignal.Token));

            _cache.Set(cacheKey, scopeEmissions, cacheOptions);
            _logger.LogInformation("Dashboard by-scope data cached with key: {CacheKey}", cacheKey);

            return Ok(ApiResponseDto<IEnumerable<ScopeEmissionDto>>.SuccessResponse(
                scopeEmissions,
                "Lấy dữ liệu phát thải theo phạm vi thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emissions by scope");
            return StatusCode(500, ApiResponseDto<IEnumerable<ScopeEmissionDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy dữ liệu phát thải theo phạm vi",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emissions data grouped by time periods (month/quarter/year)
    /// </summary>
    /// <param name="yearFrom">Start year (optional)</param>
    /// <param name="monthFrom">Start month (optional)</param>
    /// <param name="yearTo">End year (optional)</param>
    /// <param name="monthTo">End month (optional)</param>
    /// <param name="groupBy">Grouping type: month, quarter, or year (default: month)</param>
    /// <param name="locationId">Location ID filter (optional)</param>
    /// <returns>List of emissions grouped by time period</returns>
    [HttpGet("by-time")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>> GetByTime(
        [FromQuery] int? yearFrom,
        [FromQuery] int? monthFrom,
        [FromQuery] int? yearTo,
        [FromQuery] int? monthTo,
        [FromQuery] int? locationId,
        [FromQuery] string groupBy = "month")
    {
        try
        {
            // Validate groupBy parameter
            var validGroupByValues = new[] { "month", "quarter", "year" };
            if (!validGroupByValues.Contains(groupBy.ToLower()))
            {
                return BadRequest(ApiResponseDto<IEnumerable<TimeSeriesDataDto>>.ErrorResponse(
                    "Tham số groupBy không hợp lệ",
                    new List<string> { "groupBy phải là 'month', 'quarter', hoặc 'year'" }
                ));
            }

            // Generate cache key based on parameters
            var cacheKey = $"dashboard_by_time_{yearFrom}_{monthFrom}_{yearTo}_{monthTo}_{groupBy.ToLower()}_{locationId?.ToString() ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out IEnumerable<TimeSeriesDataDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard by-time data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<TimeSeriesDataDto>>.SuccessResponse(
                    cachedData,
                    "Lấy dữ liệu phát thải theo thời gian thành công (từ cache)"
                ));
            }

            // Get activities with filters
            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                    
                .Include(a => a.Location)
                .Where(a => a.CO2eq.HasValue)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            // Apply period filters (Year/Month based) - Fixed logic
            if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                var toDate = yearTo.Value * 100 + monthTo.Value;
                
                query = query.Where(a => 
                    (a.Year * 100 + a.Month) >= fromDate &&
                    (a.Year * 100 + a.Month) <= toDate
                );
            }
            else if (yearFrom.HasValue && monthFrom.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) >= fromDate);
            }
            else if (yearTo.HasValue && monthTo.HasValue)
            {
                var toDate = yearTo.Value * 100 + monthTo.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) <= toDate);
            }

            if (locationId.HasValue)
            {
                query = query.Where(a => a.LocationId == locationId.Value);
            }

            var activities = await query.ToListAsync();

            // Group activities by time period
            var timeSeriesData = activities
                .GroupBy(a => GetPeriodKey(a.Year, a.Month, groupBy.ToLower()))
                .Select(g => new TimeSeriesDataDto
                {
                    Period = g.Key,
                    Scope1 = g.Where(a => a.EmissionCategory.ScopeName == "Phạm vi 1").Sum(a => a.CO2eq!.Value),
                    Scope2 = g.Where(a => a.EmissionCategory.ScopeName == "Phạm vi 2").Sum(a => a.CO2eq!.Value),
                    Scope3 = g.Where(a => a.EmissionCategory.ScopeName == "Phạm vi 3").Sum(a => a.CO2eq!.Value),
                    Total = g.Sum(a => a.CO2eq!.Value)
                })
                .OrderBy(t => t.Period)
                .ToList();

            // Fill missing periods with zero values
            if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
            {
                var allPeriods = new List<string>();
                
                if (groupBy.ToLower() == "month")
                {
                    // Generate all months in range
                    var currentYear = yearFrom.Value;
                    var currentMonth = monthFrom.Value;
                    var endYear = yearTo.Value;
                    var endMonth = monthTo.Value;
                    
                    while (currentYear < endYear || (currentYear == endYear && currentMonth <= endMonth))
                    {
                        allPeriods.Add($"{currentYear:D4}-{currentMonth:D2}");
                        currentMonth++;
                        if (currentMonth > 12)
                        {
                            currentMonth = 1;
                            currentYear++;
                        }
                    }
                }
                else if (groupBy.ToLower() == "quarter")
                {
                    // Generate all quarters in range
                    var startQuarter = (monthFrom.Value - 1) / 3 + 1;
                    var endQuarter = (monthTo.Value - 1) / 3 + 1;
                    
                    for (int year = yearFrom.Value; year <= yearTo.Value; year++)
                    {
                        var firstQ = (year == yearFrom.Value) ? startQuarter : 1;
                        var lastQ = (year == yearTo.Value) ? endQuarter : 4;
                        
                        for (int q = firstQ; q <= lastQ; q++)
                        {
                            allPeriods.Add($"{year}-Q{q}");
                        }
                    }
                }
                else if (groupBy.ToLower() == "year")
                {
                    // Generate all years in range
                    for (int year = yearFrom.Value; year <= yearTo.Value; year++)
                    {
                        allPeriods.Add(year.ToString());
                    }
                }
                
                // Create complete list with zeros for missing periods
                var completeData = allPeriods.Select(period =>
                {
                    var existing = timeSeriesData.FirstOrDefault(t => t.Period == period);
                    return existing ?? new TimeSeriesDataDto
                    {
                        Period = period,
                        Scope1 = 0,
                        Scope2 = 0,
                        Scope3 = 0,
                        Total = 0
                    };
                }).ToList();
                
                timeSeriesData = completeData;
            }

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration)
                .AddExpirationToken(new CancellationChangeToken(DashboardCacheSignal.Token));

            _cache.Set(cacheKey, timeSeriesData, cacheOptions);
            _logger.LogInformation("Dashboard by-time data cached with key: {CacheKey}", cacheKey);

            return Ok(ApiResponseDto<IEnumerable<TimeSeriesDataDto>>.SuccessResponse(
                timeSeriesData,
                "Lấy dữ liệu phát thải theo thời gian thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emissions by time");
            return StatusCode(500, ApiResponseDto<IEnumerable<TimeSeriesDataDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy dữ liệu phát thải theo thời gian",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get top emission sources
    /// </summary>
    /// <param name="yearFrom">Start year (optional)</param>
    /// <param name="monthFrom">Start month (optional)</param>
    /// <param name="yearTo">End year (optional)</param>
    /// <param name="monthTo">End month (optional)</param>
    /// <param name="top">Number of top sources to return (default: 5)</param>
    /// <param name="locationId">Location ID filter (optional)</param>
    /// <returns>List of top emission sources</returns>
    [HttpGet("top-sources")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<TopSourceDto>>>> GetTopSources(
        [FromQuery] int? yearFrom,
        [FromQuery] int? monthFrom,
        [FromQuery] int? yearTo,
        [FromQuery] int? monthTo,
        [FromQuery] int? locationId,
        [FromQuery] int top = 5)
    {
        try
        {
            // Validate top parameter
            if (top <= 0)
            {
                return BadRequest(ApiResponseDto<IEnumerable<TopSourceDto>>.ErrorResponse(
                    "Tham số top không hợp lệ",
                    new List<string> { "top phải là số dương" }
                ));
            }

            // Generate cache key based on parameters
            var cacheKey = $"dashboard_top_sources_{yearFrom}_{monthFrom}_{yearTo}_{monthTo}_{top}_{locationId?.ToString() ?? "all"}";

            // Try to get from cache - TEMPORARILY DISABLED FOR DEBUGGING
            /*
            if (_cache.TryGetValue(cacheKey, out IEnumerable<TopSourceDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard top-sources data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<TopSourceDto>>.SuccessResponse(
                    cachedData,
                    "Lấy danh sách nguồn phát thải hàng đầu thành công (từ cache)"
                ));
            }
            */

            // Get activities with filters
            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                    
                .Include(a => a.Location)
                .Where(a => a.CO2eq.HasValue)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            // Apply period filters (Year/Month based) - Fixed logic
            if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                var toDate = yearTo.Value * 100 + monthTo.Value;
                
                query = query.Where(a => 
                    (a.Year * 100 + a.Month) >= fromDate &&
                    (a.Year * 100 + a.Month) <= toDate
                );
            }
            else if (yearFrom.HasValue && monthFrom.HasValue)
            {
                var fromDate = yearFrom.Value * 100 + monthFrom.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) >= fromDate);
            }
            else if (yearTo.HasValue && monthTo.HasValue)
            {
                var toDate = yearTo.Value * 100 + monthTo.Value;
                query = query.Where(a => (a.Year * 100 + a.Month) <= toDate);
            }

            if (locationId.HasValue)
            {
                query = query.Where(a => a.LocationId == locationId.Value);
            }

            var activities = await query.ToListAsync();

            // Calculate total for percentage calculation
            var totalCO2eq = activities.Sum(a => a.CO2eq!.Value);

            // Group by source and calculate totals
            var topSources = activities
                .GroupBy(a => new
                {
                    SourceName = a.EquipmentName ?? a.SourceName, // Use EquipmentName as source name
                    ScopeName = a.EmissionCategory.ScopeName,
                    CategoryName = a.EmissionCategory.CategoryName
                })
                .Select(g => new
                {
                    SourceName = g.Key.SourceName,
                    ScopeName = g.Key.ScopeName,
                    Category = g.Key.CategoryName,
                    CO2eq = g.Sum(a => a.CO2eq!.Value)
                })
                .OrderByDescending(s => s.CO2eq)
                .Take(top)
                .Select(s => new TopSourceDto
                {
                    SourceName = s.SourceName,
                    Scope = s.ScopeName.Contains("1") ? "1" : s.ScopeName.Contains("2") ? "2" : "3", // Extract scope number
                    Category = s.Category,
                    CO2eq = s.CO2eq,
                    Percentage = totalCO2eq > 0
                        ? Math.Round((s.CO2eq / totalCO2eq) * 100, 2)
                        : 0
                })
                .ToList();

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration)
                .AddExpirationToken(new CancellationChangeToken(DashboardCacheSignal.Token));

            _cache.Set(cacheKey, topSources, cacheOptions);
            _logger.LogInformation("Dashboard top-sources data cached with key: {CacheKey}", cacheKey);

            return Ok(ApiResponseDto<IEnumerable<TopSourceDto>>.SuccessResponse(
                topSources,
                "Lấy danh sách nguồn phát thải hàng đầu thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting top emission sources");
            return StatusCode(500, ApiResponseDto<IEnumerable<TopSourceDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách nguồn phát thải hàng đầu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Helper method to generate period key based on grouping type
    /// </summary>
    /// <param name="year">Activity year</param>
    /// <param name="month">Activity month</param>
    /// <param name="groupBy">Grouping type (month, quarter, year)</param>
    /// <returns>Period key string</returns>
    private string GetPeriodKey(int year, int month, string groupBy)
    {
        return groupBy switch
        {
            "month" => $"{year:D4}-{month:D2}",
            "quarter" => $"{year}-Q{(month - 1) / 3 + 1}",
            "year" => year.ToString(),
            _ => $"{year:D4}-{month:D2}"
        };
    }
    /// <summary>
    /// Helper method to apply date range filter to activity query
    /// </summary>
    private IQueryable<GHGEmissions.Core.Entities.Activity> ApplyDateFilter(
        IQueryable<GHGEmissions.Core.Entities.Activity> query,
        int? yearFrom, int? monthFrom, int? yearTo, int? monthTo)
    {
        if (yearFrom.HasValue && monthFrom.HasValue && yearTo.HasValue && monthTo.HasValue)
        {
            // Create date range for comparison (e.g., 202502 for Feb 2025)
            var fromDate = yearFrom.Value * 100 + monthFrom.Value;
            var toDate = yearTo.Value * 100 + monthTo.Value;

            query = query.Where(a =>
                (a.Year * 100 + a.Month) >= fromDate &&
                (a.Year * 100 + a.Month) <= toDate
            );
        }
        else if (yearFrom.HasValue && monthFrom.HasValue)
        {
            var fromDate = yearFrom.Value * 100 + monthFrom.Value;
            query = query.Where(a => (a.Year * 100 + a.Month) >= fromDate);
        }
        else if (yearTo.HasValue && monthTo.HasValue)
        {
            var toDate = yearTo.Value * 100 + monthTo.Value;
            query = query.Where(a => (a.Year * 100 + a.Month) <= toDate);
        }

        return query;
    }

}


