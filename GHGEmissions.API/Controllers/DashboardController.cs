using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IEmissionRepository _emissionRepository;
    private readonly IRepository<Core.Entities.Scope> _scopeRepository;
    private readonly ILogger<DashboardController> _logger;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);

    public DashboardController(
        IEmissionRepository emissionRepository,
        IRepository<Core.Entities.Scope> scopeRepository,
        ILogger<DashboardController> logger,
        IMemoryCache cache)
    {
        _emissionRepository = emissionRepository;
        _scopeRepository = scopeRepository;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Get dashboard summary with total CO2eq by scope
    /// </summary>
    /// <param name="periodFrom">Start period (optional)</param>
    /// <param name="periodTo">End period (optional)</param>
    /// <param name="location">Location filter: VPIC1, VPIC1-X, or empty for all (optional)</param>
    /// <returns>Dashboard summary data</returns>
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponseDto<DashboardSummaryDto>>> GetSummary(
        [FromQuery] DateTime? periodFrom,
        [FromQuery] DateTime? periodTo,
        [FromQuery] string? location)
    {
        try
        {
            // Generate cache key based on parameters
            var cacheKey = $"dashboard_summary_{periodFrom?.ToString("yyyyMMdd") ?? "all"}_{periodTo?.ToString("yyyyMMdd") ?? "all"}_{location ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out DashboardSummaryDto? cachedSummary) && cachedSummary != null)
            {
                _logger.LogInformation("Dashboard summary retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<DashboardSummaryDto>.SuccessResponse(
                    cachedSummary,
                    "Lấy tổng quan dashboard thành công (từ cache)"
                ));
            }

            var query = _emissionRepository.GetQueryable()
                .Include(e => e.Activity)
                .AsQueryable();

            // Apply period filters
            if (periodFrom.HasValue)
            {
                query = query.Where(e => e.Activity.Period >= periodFrom.Value);
            }

            if (periodTo.HasValue)
            {
                query = query.Where(e => e.Activity.Period <= periodTo.Value);
            }

            // Apply location filter
            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Activity.Location == location);
            }

            var emissions = await query.ToListAsync();

            // Calculate totals by scope
            var scope1Total = emissions
                .Where(e => e.Scope == "1")
                .Sum(e => e.CO2eq);

            var scope2Total = emissions
                .Where(e => e.Scope == "2")
                .Sum(e => e.CO2eq);

            var scope3Total = emissions
                .Where(e => e.Scope == "3")
                .Sum(e => e.CO2eq);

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
                    From = periodFrom,
                    To = periodTo
                }
            };

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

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
    /// <param name="periodFrom">Start period (optional)</param>
    /// <param name="periodTo">End period (optional)</param>
    /// <param name="location">Location filter: VPIC1, VPIC1-X, or empty for all (optional)</param>
    /// <returns>List of emissions grouped by scope</returns>
    [HttpGet("by-scope")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>> GetByScope(
        [FromQuery] DateTime? periodFrom,
        [FromQuery] DateTime? periodTo,
        [FromQuery] string? location)
    {
        try
        {
            // Generate cache key based on parameters
            var cacheKey = $"dashboard_by_scope_{periodFrom?.ToString("yyyyMMdd") ?? "all"}_{periodTo?.ToString("yyyyMMdd") ?? "all"}_{location ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out IEnumerable<ScopeEmissionDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard by-scope data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<ScopeEmissionDto>>.SuccessResponse(
                    cachedData,
                    "Lấy dữ liệu phát thải theo phạm vi thành công (từ cache)"
                ));
            }

            // Get all scopes
            var scopes = await _scopeRepository.GetAllAsync();

            // Get emissions with filters
            var query = _emissionRepository.GetQueryable()
                .Include(e => e.Activity)
                .AsQueryable();

            // Apply period filters
            if (periodFrom.HasValue)
            {
                query = query.Where(e => e.Activity.Period >= periodFrom.Value);
            }

            if (periodTo.HasValue)
            {
                query = query.Where(e => e.Activity.Period <= periodTo.Value);
            }

            // Apply location filter
            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Activity.Location == location);
            }

            var emissions = await query.ToListAsync();

            // Calculate total for percentage calculation
            var totalCO2eq = emissions.Sum(e => e.CO2eq);

            // Group emissions by scope and create DTOs
            var scopeEmissions = scopes
                .OrderBy(s => s.DisplayOrder)
                .Select(scope =>
                {
                    var scopeNumber = scope.ScopeId.ToString();
                    var scopeEmissionsList = emissions.Where(e => e.Scope == scopeNumber).ToList();
                    var scopeTotal = scopeEmissionsList.Sum(e => e.CO2eq);
                    var percentage = totalCO2eq > 0
                        ? Math.Round((scopeTotal / totalCO2eq) * 100, 2)
                        : 0;

                    return new ScopeEmissionDto
                    {
                        ScopeId = scope.ScopeId,
                        ScopeName = scope.ScopeName,
                        Description = scope.Description,
                        TotalCO2eq = scopeTotal,
                        Percentage = percentage,
                        ActivityCount = scopeEmissionsList.Select(e => e.ActivityId).Distinct().Count()
                    };
                })
                .ToList();

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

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
    /// <param name="periodFrom">Start period (optional)</param>
    /// <param name="periodTo">End period (optional)</param>
    /// <param name="groupBy">Grouping type: month, quarter, or year (default: month)</param>
    /// <param name="location">Location filter: VPIC1, VPIC1-X, or empty for all (optional)</param>
    /// <returns>List of emissions grouped by time period</returns>
    [HttpGet("by-time")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>> GetByTime(
        [FromQuery] DateTime? periodFrom,
        [FromQuery] DateTime? periodTo,
        [FromQuery] string? location,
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
            var cacheKey = $"dashboard_by_time_{periodFrom?.ToString("yyyyMMdd") ?? "all"}_{periodTo?.ToString("yyyyMMdd") ?? "all"}_{groupBy.ToLower()}_{location ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out IEnumerable<TimeSeriesDataDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard by-time data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<TimeSeriesDataDto>>.SuccessResponse(
                    cachedData,
                    "Lấy dữ liệu phát thải theo thời gian thành công (từ cache)"
                ));
            }

            // Get emissions with filters
            var query = _emissionRepository.GetQueryable()
                .Include(e => e.Activity)
                .AsQueryable();

            // Apply period filters
            if (periodFrom.HasValue)
            {
                query = query.Where(e => e.Activity.Period >= periodFrom.Value);
            }

            if (periodTo.HasValue)
            {
                query = query.Where(e => e.Activity.Period <= periodTo.Value);
            }

            // Apply location filter
            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Activity.Location == location);
            }

            var emissions = await query.ToListAsync();

            // Group emissions by time period
            var timeSeriesData = emissions
                .GroupBy(e => GetPeriodKey(e.Activity.Period, groupBy.ToLower()))
                .Select(g => new TimeSeriesDataDto
                {
                    Period = g.Key,
                    Scope1 = g.Where(e => e.Scope == "1").Sum(e => e.CO2eq),
                    Scope2 = g.Where(e => e.Scope == "2").Sum(e => e.CO2eq),
                    Scope3 = g.Where(e => e.Scope == "3").Sum(e => e.CO2eq),
                    Total = g.Sum(e => e.CO2eq)
                })
                .OrderBy(t => t.Period)
                .ToList();

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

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
    /// <param name="periodFrom">Start period (optional)</param>
    /// <param name="periodTo">End period (optional)</param>
    /// <param name="top">Number of top sources to return (default: 5)</param>
    /// <param name="location">Location filter: VPIC1, VPIC1-X, or empty for all (optional)</param>
    /// <returns>List of top emission sources</returns>
    [HttpGet("top-sources")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<TopSourceDto>>>> GetTopSources(
        [FromQuery] DateTime? periodFrom,
        [FromQuery] DateTime? periodTo,
        [FromQuery] string? location,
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
            var cacheKey = $"dashboard_top_sources_{periodFrom?.ToString("yyyyMMdd") ?? "all"}_{periodTo?.ToString("yyyyMMdd") ?? "all"}_{top}_{location ?? "all"}";

            // Try to get from cache
            if (_cache.TryGetValue(cacheKey, out IEnumerable<TopSourceDto>? cachedData) && cachedData != null)
            {
                _logger.LogInformation("Dashboard top-sources data retrieved from cache with key: {CacheKey}", cacheKey);
                return Ok(ApiResponseDto<IEnumerable<TopSourceDto>>.SuccessResponse(
                    cachedData,
                    "Lấy danh sách nguồn phát thải hàng đầu thành công (từ cache)"
                ));
            }

            // Get emissions with filters
            var query = _emissionRepository.GetQueryable()
                .Include(e => e.Activity)
                    .ThenInclude(a => a.Source)
                        .ThenInclude(s => s.Category)
                .AsQueryable();

            // Apply period filters
            if (periodFrom.HasValue)
            {
                query = query.Where(e => e.Activity.Period >= periodFrom.Value);
            }

            if (periodTo.HasValue)
            {
                query = query.Where(e => e.Activity.Period <= periodTo.Value);
            }

            // Apply location filter
            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Activity.Location == location);
            }

            var emissions = await query.ToListAsync();

            // Calculate total for percentage calculation
            var totalCO2eq = emissions.Sum(e => e.CO2eq);

            // Group by source and calculate totals
            var topSources = emissions
                .GroupBy(e => new
                {
                    e.Activity.SourceId,
                    e.Activity.Source.SourceName,
                    e.Activity.Source.Scope,
                    e.Activity.Source.Category.CategoryName
                })
                .Select(g => new
                {
                    SourceName = g.Key.SourceName,
                    Scope = g.Key.Scope,
                    Category = g.Key.CategoryName,
                    CO2eq = g.Sum(e => e.CO2eq)
                })
                .OrderByDescending(s => s.CO2eq)
                .Take(top)
                .Select(s => new TopSourceDto
                {
                    SourceName = s.SourceName,
                    Scope = s.Scope,
                    Category = s.Category,
                    CO2eq = s.CO2eq,
                    Percentage = totalCO2eq > 0
                        ? Math.Round((s.CO2eq / totalCO2eq) * 100, 2)
                        : 0
                })
                .ToList();

            // Store in cache with 5-minute expiration
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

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
    /// <param name="date">Activity date</param>
    /// <param name="groupBy">Grouping type (month, quarter, year)</param>
    /// <returns>Period key string</returns>
    private string GetPeriodKey(DateTime date, string groupBy)
    {
        return groupBy switch
        {
            "month" => date.ToString("yyyy-MM"),
            "quarter" => $"{date.Year}-Q{(date.Month - 1) / 3 + 1}",
            "year" => date.Year.ToString(),
            _ => date.ToString("yyyy-MM")
        };
    }
}

