using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityRepository _activityRepository;
    private readonly IFuelRepository _fuelRepository;
    private readonly IEmissionSourceRepository _emissionSourceRepository;
    private readonly IEmissionRepository _emissionRepository;
    private readonly ICalculationService _calculationService;
    private readonly ILogger<ActivitiesController> _logger;

    public ActivitiesController(
        IActivityRepository activityRepository,
        IFuelRepository fuelRepository,
        IEmissionSourceRepository emissionSourceRepository,
        IEmissionRepository emissionRepository,
        ICalculationService calculationService,
        ILogger<ActivitiesController> logger)
    {
        _activityRepository = activityRepository;
        _fuelRepository = fuelRepository;
        _emissionSourceRepository = emissionSourceRepository;
        _emissionRepository = emissionRepository;
        _calculationService = calculationService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new activity
    /// </summary>
    /// <param name="createDto">Activity creation data</param>
    /// <returns>Created activity with calculated CO2eq</returns>
    [HttpPost]
    [Authorize(Roles = "Admin,DataEntry")]
    public async Task<ActionResult<ApiResponseDto<ActivityDto>>> CreateActivity([FromBody] CreateActivityDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Không thể xác định người dùng",
                    new List<string> { "Vui lòng đăng nhập lại" }
                ));
            }

            // Validate fuel exists
            var fuel = await _fuelRepository.GetByIdAsync(createDto.FuelId);
            if (fuel == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Nhiên liệu không tồn tại",
                    new List<string> { $"Nhiên liệu với ID {createDto.FuelId} không tồn tại" }
                ));
            }

            // Validate emission source exists
            var source = await _emissionSourceRepository.GetByIdAsync(createDto.SourceId);
            if (source == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Nguồn phát thải không tồn tại",
                    new List<string> { $"Nguồn phát thải với ID {createDto.SourceId} không tồn tại" }
                ));
            }

            // Create activity with auto-filled unit from fuel
            var activity = new Activity
            {
                SourceId = createDto.SourceId,
                FuelId = createDto.FuelId,
                Quantity = createDto.Quantity,
                Unit = fuel.Unit, // Auto-fill unit based on fuel type
                EquipmentName = createDto.EquipmentName,
                DataSourceId = createDto.DataSourceId,
                Period = createDto.Period,
                InputMode = createDto.InputMode,
                IsYearlyTotal = createDto.IsYearlyTotal,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdActivity = await _activityRepository.AddAsync(activity);

            // Calculate CO2eq
            var co2eq = _calculationService.CalculateCO2eq(createDto.Quantity, fuel.EmissionFactor);

            // Create emission record
            var emission = new Emission
            {
                ActivityId = createdActivity.ActivityId,
                CO2eq = co2eq,
                Scope = source.Scope,
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            };

            await _emissionRepository.AddAsync(emission);

            // Get activity with details for response
            var activityWithDetails = await _activityRepository.GetWithDetailsAsync(createdActivity.ActivityId);
            
            if (activityWithDetails == null)
            {
                return StatusCode(500, ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Lỗi khi tạo hoạt động",
                    new List<string> { "Không thể lấy thông tin hoạt động sau khi tạo" }
                ));
            }

            var activityDto = MapToActivityDto(activityWithDetails);

            return CreatedAtAction(
                nameof(GetActivity),
                new { id = activityDto.ActivityId },
                ApiResponseDto<ActivityDto>.SuccessResponse(
                    activityDto,
                    "Tạo hoạt động thành công"
                )
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating activity");
            return StatusCode(500, ApiResponseDto<ActivityDto>.ErrorResponse(
                "Đã xảy ra lỗi khi tạo hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get activity by ID
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <returns>Activity details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<ActivityDto>>> GetActivity(int id)
    {
        try
        {
            var activity = await _activityRepository.GetWithDetailsAsync(id);
            
            if (activity == null)
            {
                return NotFound(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {id} không tồn tại" }
                ));
            }

            var activityDto = MapToActivityDto(activity);

            return Ok(ApiResponseDto<ActivityDto>.SuccessResponse(
                activityDto,
                "Lấy thông tin hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<ActivityDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Helper method to map Activity entity to ActivityDto
    /// </summary>
    private ActivityDto MapToActivityDto(Activity activity)
    {
        var emission = activity.Emissions.FirstOrDefault();
        var verification = activity.Verifications.OrderByDescending(v => v.VerificationDate).FirstOrDefault();

        return new ActivityDto
        {
            ActivityId = activity.ActivityId,
            SourceId = activity.SourceId,
            SourceName = activity.Source?.SourceName ?? string.Empty,
            Scope = activity.Source?.Scope ?? string.Empty,
            Category = activity.Source?.Category?.CategoryName ?? string.Empty,
            FuelId = activity.FuelId,
            FuelName = activity.Fuel?.FuelName ?? string.Empty,
            Quantity = activity.Quantity,
            Unit = activity.Unit,
            EquipmentName = activity.EquipmentName,
            DataSourceId = activity.DataSourceId,
            DataSourceName = activity.DataSource?.SourceName ?? string.Empty,
            Period = activity.Period,
            InputMode = activity.InputMode,
            IsYearlyTotal = activity.IsYearlyTotal,
            CO2eq = emission?.CO2eq ?? 0,
            VerificationStatus = verification?.Status ?? "pending",
            CreatedBy = activity.CreatedBy,
            CreatedByName = activity.Creator?.UserName ?? string.Empty,
            CreatedAt = activity.CreatedAt,
            UpdatedAt = activity.UpdatedAt
        };
    }

    /// <summary>
    /// Get all activities with filtering, sorting, and pagination
    /// </summary>
    /// <param name="filter">Filter parameters</param>
    /// <returns>Paged list of activities</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<ActivityDto>>>> GetActivities([FromQuery] ActivityFilterDto filter)
    {
        try
        {
            var query = _activityRepository.GetQueryable()
                .Include(a => a.Source)
                    .ThenInclude(s => s.Category)
                .Include(a => a.Fuel)
                .Include(a => a.DataSource)
                .Include(a => a.Creator)
                .Include(a => a.Emissions)
                .Include(a => a.Verifications)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(filter.Scope))
            {
                query = query.Where(a => a.Source.Scope == filter.Scope);
            }

            if (filter.CategoryId.HasValue)
            {
                query = query.Where(a => a.Source.CategoryId == filter.CategoryId.Value);
            }

            if (filter.SourceId.HasValue)
            {
                query = query.Where(a => a.SourceId == filter.SourceId.Value);
            }

            if (filter.FuelId.HasValue)
            {
                query = query.Where(a => a.FuelId == filter.FuelId.Value);
            }

            if (filter.PeriodFrom.HasValue)
            {
                query = query.Where(a => a.Period >= filter.PeriodFrom.Value);
            }

            if (filter.PeriodTo.HasValue)
            {
                query = query.Where(a => a.Period <= filter.PeriodTo.Value);
            }

            if (filter.CreatedBy.HasValue)
            {
                query = query.Where(a => a.CreatedBy == filter.CreatedBy.Value);
            }

            if (filter.DataSourceId.HasValue)
            {
                query = query.Where(a => a.DataSourceId == filter.DataSourceId.Value);
            }

            if (!string.IsNullOrEmpty(filter.VerificationStatus))
            {
                query = query.Where(a => a.Verifications.Any(v => v.Status == filter.VerificationStatus));
            }

            // Apply sorting
            query = filter.SortBy?.ToLower() switch
            {
                "period" => filter.SortOrder?.ToLower() == "asc" 
                    ? query.OrderBy(a => a.Period) 
                    : query.OrderByDescending(a => a.Period),
                "co2eq" => filter.SortOrder?.ToLower() == "asc"
                    ? query.OrderBy(a => a.Emissions.Sum(e => e.CO2eq))
                    : query.OrderByDescending(a => a.Emissions.Sum(e => e.CO2eq)),
                "scope" => filter.SortOrder?.ToLower() == "asc"
                    ? query.OrderBy(a => a.Source.Scope)
                    : query.OrderByDescending(a => a.Source.Scope),
                "createdat" => filter.SortOrder?.ToLower() == "asc"
                    ? query.OrderBy(a => a.CreatedAt)
                    : query.OrderByDescending(a => a.CreatedAt),
                _ => query.OrderByDescending(a => a.CreatedAt)
            };

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply pagination
            var activities = await query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var activityDtos = activities.Select(MapToActivityDto).ToList();

            var pagedResult = new PagedResultDto<ActivityDto>
            {
                Items = activityDtos,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };

            return Ok(ApiResponseDto<PagedResultDto<ActivityDto>>.SuccessResponse(
                pagedResult,
                "Lấy danh sách hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting activities");
            return StatusCode(500, ApiResponseDto<PagedResultDto<ActivityDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Update an existing activity
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <param name="updateDto">Activity update data</param>
    /// <returns>Updated activity</returns>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,DataEntry")]
    public async Task<ActionResult<ApiResponseDto<ActivityDto>>> UpdateActivity(
        int id, 
        [FromBody] UpdateActivityDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            var activity = await _activityRepository.GetWithDetailsAsync(id);
            
            if (activity == null)
            {
                return NotFound(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {id} không tồn tại" }
                ));
            }

            // Check if activity is verified - verified activities cannot be edited
            var latestVerification = activity.Verifications
                .OrderByDescending(v => v.VerificationDate)
                .FirstOrDefault();

            if (latestVerification?.Status == "verified")
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Không thể chỉnh sửa hoạt động đã kiểm định",
                    new List<string> { "Hoạt động đã được kiểm định không thể chỉnh sửa" }
                ));
            }

            // Validate fuel exists
            var fuel = await _fuelRepository.GetByIdAsync(updateDto.FuelId);
            if (fuel == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Nhiên liệu không tồn tại",
                    new List<string> { $"Nhiên liệu với ID {updateDto.FuelId} không tồn tại" }
                ));
            }

            // Validate emission source exists
            var source = await _emissionSourceRepository.GetByIdAsync(updateDto.SourceId);
            if (source == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Nguồn phát thải không tồn tại",
                    new List<string> { $"Nguồn phát thải với ID {updateDto.SourceId} không tồn tại" }
                ));
            }

            // Update activity with auto-filled unit from fuel
            activity.SourceId = updateDto.SourceId;
            activity.FuelId = updateDto.FuelId;
            activity.Quantity = updateDto.Quantity;
            activity.Unit = fuel.Unit; // Auto-fill unit based on fuel type
            activity.EquipmentName = updateDto.EquipmentName;
            activity.DataSourceId = updateDto.DataSourceId;
            activity.Period = updateDto.Period;
            activity.InputMode = updateDto.InputMode;
            activity.IsYearlyTotal = updateDto.IsYearlyTotal;
            activity.UpdatedAt = DateTime.UtcNow;

            await _activityRepository.UpdateAsync(activity);

            // Recalculate CO2eq
            var co2eq = _calculationService.CalculateCO2eq(updateDto.Quantity, fuel.EmissionFactor);

            // Update emission record
            var emission = activity.Emissions.FirstOrDefault();
            if (emission != null)
            {
                emission.CO2eq = co2eq;
                emission.Scope = source.Scope;
                await _emissionRepository.UpdateAsync(emission);
            }
            else
            {
                // Create new emission if it doesn't exist
                emission = new Emission
                {
                    ActivityId = activity.ActivityId,
                    CO2eq = co2eq,
                    Scope = source.Scope,
                    CalculationMethod = "emission_factor",
                    CreatedAt = DateTime.UtcNow
                };
                await _emissionRepository.AddAsync(emission);
            }

            // Get updated activity with details
            var updatedActivity = await _activityRepository.GetWithDetailsAsync(id);
            
            if (updatedActivity == null)
            {
                return StatusCode(500, ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Lỗi khi cập nhật hoạt động",
                    new List<string> { "Không thể lấy thông tin hoạt động sau khi cập nhật" }
                ));
            }

            var activityDto = MapToActivityDto(updatedActivity);

            return Ok(ApiResponseDto<ActivityDto>.SuccessResponse(
                activityDto,
                "Cập nhật hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<ActivityDto>.ErrorResponse(
                "Đã xảy ra lỗi khi cập nhật hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Delete an activity
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteActivity(int id)
    {
        try
        {
            var activity = await _activityRepository.GetWithDetailsAsync(id);
            
            if (activity == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {id} không tồn tại" }
                ));
            }

            // Check if activity is verified
            var latestVerification = activity.Verifications
                .OrderByDescending(v => v.VerificationDate)
                .FirstOrDefault();

            if (latestVerification?.Status == "verified")
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(
                    "Không thể xóa hoạt động đã kiểm định",
                    new List<string> { "Hoạt động đã được kiểm định không thể xóa" }
                ));
            }

            // Delete associated emissions
            foreach (var emission in activity.Emissions)
            {
                await _emissionRepository.DeleteAsync(emission);
            }

            // Delete activity
            await _activityRepository.DeleteAsync(activity);

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null,
                "Xóa hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get activity summary by scope and category
    /// </summary>
    /// <param name="periodFrom">Start period</param>
    /// <param name="periodTo">End period</param>
    /// <returns>Activity summary</returns>
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponseDto<ActivitySummaryResponseDto>>> GetActivitySummary(
        [FromQuery] DateTime? periodFrom,
        [FromQuery] DateTime? periodTo)
    {
        try
        {
            var query = _activityRepository.GetQueryable()
                .Include(a => a.Source)
                    .ThenInclude(s => s.Category)
                .Include(a => a.Emissions)
                .AsQueryable();

            if (periodFrom.HasValue)
            {
                query = query.Where(a => a.Period >= periodFrom.Value);
            }

            if (periodTo.HasValue)
            {
                query = query.Where(a => a.Period <= periodTo.Value);
            }

            var activities = await query.ToListAsync();

            var byScope = activities
                .GroupBy(a => a.Source.Scope)
                .Select(g => new ActivitySummaryDto
                {
                    Scope = g.Key,
                    Category = "All",
                    TotalCO2eq = g.Sum(a => a.Emissions.Sum(e => e.CO2eq)),
                    ActivityCount = g.Count()
                })
                .ToList();

            var byCategory = activities
                .GroupBy(a => new { a.Source.Scope, Category = a.Source.Category.CategoryName })
                .Select(g => new ActivitySummaryDto
                {
                    Scope = g.Key.Scope,
                    Category = g.Key.Category,
                    TotalCO2eq = g.Sum(a => a.Emissions.Sum(e => e.CO2eq)),
                    ActivityCount = g.Count()
                })
                .ToList();

            var summary = new ActivitySummaryResponseDto
            {
                TotalCO2eq = activities.Sum(a => a.Emissions.Sum(e => e.CO2eq)),
                ByScope = byScope,
                ByCategory = byCategory
            };

            return Ok(ApiResponseDto<ActivitySummaryResponseDto>.SuccessResponse(
                summary,
                "Lấy tổng hợp hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting activity summary");
            return StatusCode(500, ApiResponseDto<ActivitySummaryResponseDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy tổng hợp hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Export activities to Excel
    /// </summary>
    /// <param name="filter">Filter parameters</param>
    /// <returns>Excel file</returns>
    [HttpGet("export")]
    public async Task<IActionResult> ExportActivities([FromQuery] ActivityFilterDto filter)
    {
        try
        {
            // For now, return a placeholder response
            // Full Excel export implementation will be added in Phase 3
            return Ok(ApiResponseDto<object>.SuccessResponse(
                new { message = "Excel export feature will be implemented in Phase 3" },
                "Export endpoint is ready"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while exporting activities");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xuất dữ liệu",
                new List<string> { ex.Message }
            ));
        }
    }
}
