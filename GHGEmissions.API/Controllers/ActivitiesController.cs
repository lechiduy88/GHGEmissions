using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Application.Services;
using GHGEmissions.Application.Constants;
using GHGEmissions.Application.Strategies;
using Mapster;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public partial class ActivitiesController : ControllerBase
{
    private readonly IActivityRepository _activityRepository;
    private readonly IFuelRepository _fuelRepository;
    private readonly IEmissionCategoryRepository _emissionCategoryRepository;
    private readonly IEmissionCalculationService _emissionCalculationService;
    private readonly EmissionCalculationStrategyFactory _strategyFactory;
    private readonly ILogger<ActivitiesController> _logger;

    public ActivitiesController(
        IActivityRepository activityRepository,
        IFuelRepository fuelRepository,
        IEmissionCategoryRepository emissionCategoryRepository,
        IEmissionCalculationService emissionCalculationService,
        EmissionCalculationStrategyFactory strategyFactory,
        ILogger<ActivitiesController> logger)
    {
        _activityRepository = activityRepository;
        _fuelRepository = fuelRepository;
        _emissionCategoryRepository = emissionCategoryRepository;
        _emissionCalculationService = emissionCalculationService;
        _strategyFactory = strategyFactory;
        _logger = logger;
    }

    /// <summary>
    /// Helper method to calculate emissions using Strategy Pattern
    /// Replaces 400+ lines of if-else chains
    /// </summary>
    private (decimal co2eq, string calculationMethod, decimal? updatedQuantity) CalculateEmissions(
        CreateActivityDto dto,
        Core.Entities.Fuel fuel,
        EmissionCategory category)
    {
        // Build context for strategy
        var context = new EmissionCalculationContext
        {
            FuelId = dto.FuelId,
            CategoryId = dto.CategoryId,
            CategoryName = category.CategoryName,
            Quantity = dto.Quantity,
            EmissionFactor = fuel.EmissionFactor,
            PreCalculatedCO2eq = dto.CO2eq,
            
            // Fire extinguisher specific
            TotalBottles = dto.TotalBottles,
            UsedBottles = dto.UsedBottles,
            
            // Wastewater specific
            NvKhongKTX = dto.NvKhongKTX,
            NvOKTX = dto.NvOKTX,
            NgayLamViec = dto.NgayLamViec,
            NgayOKTX = dto.NgayOKTX
        };

        // Calculate using strategy
        var (co2eq, calculationMethod) = _strategyFactory.Calculate(context);

        // Determine updated quantity (for special cases)
        decimal? updatedQuantity = null;
        
        // Fire extinguisher: store total bottles
        if (dto.FuelId == EmissionConstants.FuelIds.BinhCC_MT3 ||
            dto.FuelId == EmissionConstants.FuelIds.BinhCC_NCF24 ||
            dto.FuelId == EmissionConstants.FuelIds.BinhCC_45kg)
        {
            updatedQuantity = dto.TotalBottles ?? (int)dto.Quantity;
        }
        // Wastewater: store total employees
        else if (dto.FuelId == EmissionConstants.FuelIds.NuocThaiSH)
        {
            updatedQuantity = (dto.NvKhongKTX ?? 0) + (dto.NvOKTX ?? 0);
        }

        _logger.LogInformation("Emission calculation: FuelId={FuelId}, CO2e={CO2e:F4} tCO2e, Method={Method}", 
            dto.FuelId, co2eq, calculationMethod);

        return (co2eq, calculationMethod, updatedQuantity);
    }

    /// <summary>
    /// Create a new activity
    /// </summary>
    /// <param name="createDto">Activity creation data</param>
    /// <returns>Created activity with calculated CO2eq</returns>
    [HttpPost]
    [Authorize]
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

            // Validate emission category exists
            var category = await _emissionCategoryRepository.GetByIdAsync(createDto.CategoryId);
            if (category == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Danh mục phát thải không tồn tại",
                    new List<string> { $"Danh mục phát thải với ID {createDto.CategoryId} không tồn tại" }
                ));
            }

            // Check for duplicate activity (same CategoryId, FuelId, Year, Month, LocationId)
            var existingActivities = await _activityRepository.GetAllAsync();
            var existingActivity = existingActivities.FirstOrDefault(a => 
                a.CategoryId == createDto.CategoryId
                && a.FuelId == createDto.FuelId
                && a.Year == createDto.Year
                && a.Month == createDto.Month
                && a.LocationId == createDto.LocationId);

            if (existingActivity != null)
            {
                // Update existing activity instead of creating new one
                existingActivity.SourceName = createDto.SourceName;
                existingActivity.Quantity = createDto.Quantity;
                existingActivity.EquipmentName = createDto.EquipmentName;
                existingActivity.DataSourceId = createDto.DataSourceId;
                existingActivity.UpdatedAt = DateTime.UtcNow;
                existingActivity.UpdatedBy = userId;
                existingActivity.AttachmentsJson = createDto.Attachments != null && createDto.Attachments.Any()
                    ? System.Text.Json.JsonSerializer.Serialize(createDto.Attachments)
                    : null;

                // Calculate CO2eq using Strategy Pattern
                var (existingCo2eq, existingCalculationMethod, existingUpdatedQuantity) = CalculateEmissions(createDto, fuel, category);
                
                existingActivity.CO2eq = existingCo2eq;
                existingActivity.CalculationMethod = existingCalculationMethod;
                
                // Update quantity if needed (fire extinguisher, wastewater)
                if (existingUpdatedQuantity.HasValue)
                {
                    existingActivity.Quantity = existingUpdatedQuantity.Value;
                }

                await _activityRepository.UpdateAsync(existingActivity);
                GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

                var updatedActivityDto = MapToActivityDto(existingActivity);

                return Ok(ApiResponseDto<ActivityDto>.SuccessResponse(
                    updatedActivityDto,
                    "Đã cập nhật hoạt động trùng lặp"
                ));
            }

            // Create activity
            var activity = new Activity
            {
                SourceName = createDto.SourceName,
                CategoryId = createDto.CategoryId,
                FuelId = createDto.FuelId,
                Quantity = createDto.Quantity,
                EquipmentName = createDto.EquipmentName,
                DataSourceId = createDto.DataSourceId,
                Year = createDto.Year,
                Month = createDto.Month,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                LocationId = createDto.LocationId,
                AttachmentsJson = createDto.Attachments != null && createDto.Attachments.Any()
                    ? System.Text.Json.JsonSerializer.Serialize(createDto.Attachments)
                    : null
            };

            var createdActivity = await _activityRepository.AddAsync(activity);

            // Calculate CO2eq using Strategy Pattern (replaces 400+ lines of if-else)
            var (co2eq, calculationMethod, updatedQuantity) = CalculateEmissions(createDto, fuel, category);

            // Update activity with calculated values
            createdActivity.CO2eq = co2eq;
            createdActivity.CalculationMethod = calculationMethod;
            
            // Update quantity if needed (fire extinguisher, wastewater)
            if (updatedQuantity.HasValue)
            {
                createdActivity.Quantity = updatedQuantity.Value;
            }
            
            await _activityRepository.UpdateAsync(createdActivity);
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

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
    [AllowAnonymous]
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
    /// Maps Activity entity to ActivityDto using Mapster.
    /// Custom mapping logic (navigation properties, JSON deserialization) is
    /// configured centrally in <see cref="GHGEmissions.Application.Mappings.MappingProfile"/>.
    /// </summary>
    private static ActivityDto MapToActivityDto(Activity activity)
        => activity.Adapt<ActivityDto>();

    /// <summary>
    /// Get all activities with filtering, sorting, and pagination
    /// </summary>
    /// <param name="filter">Filter parameters</param>
    /// <returns>Paged list of activities</returns>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<ActivityDto>>>> GetActivities([FromQuery] ActivityFilterDto filter)
    {
        try
        {
            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                .Include(a => a.Fuel)
                .Include(a => a.DataSource)
                .Include(a => a.Location)
                .Include(a => a.CreatedByNavigation)
                .Include(a => a.UpdatedByNavigation)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(filter.Scope))
            {
                query = query.Where(a => a.EmissionCategory.ScopeName == filter.Scope);
            }

            if (filter.CategoryId.HasValue)
            {
                query = query.Where(a => a.CategoryId == filter.CategoryId.Value);
            }

            if (!string.IsNullOrEmpty(filter.SourceName))
            {
                query = query.Where(a => a.SourceName.Contains(filter.SourceName));
            }

            if (filter.FuelId.HasValue)
            {
                query = query.Where(a => a.FuelId == filter.FuelId.Value);
            }

            if (filter.LocationId.HasValue)
            {
                query = query.Where(a => a.LocationId == filter.LocationId.Value);
            }

            // Apply period filters
            if (filter.YearFrom.HasValue)
            {
                query = query.Where(a => a.Year >= filter.YearFrom.Value);
            }

            if (filter.YearTo.HasValue)
            {
                query = query.Where(a => a.Year <= filter.YearTo.Value);
            }

            if (filter.MonthFrom.HasValue && filter.YearFrom.HasValue)
            {
                query = query.Where(a => a.Year > filter.YearFrom.Value || (a.Year == filter.YearFrom.Value && a.Month >= filter.MonthFrom.Value));
            }

            if (filter.MonthTo.HasValue && filter.YearTo.HasValue)
            {
                query = query.Where(a => a.Year < filter.YearTo.Value || (a.Year == filter.YearTo.Value && a.Month <= filter.MonthTo.Value));
            }

            if (filter.CreatedBy.HasValue)
            {
                query = query.Where(a => a.CreatedBy == filter.CreatedBy.Value);
            }

            if (filter.DataSourceId.HasValue)
            {
                query = query.Where(a => a.DataSourceId == filter.DataSourceId.Value);
            }

            // Apply sorting
            query = filter.SortBy?.ToLower() switch
            {
                "year" => filter.SortOrder?.ToLower() == "asc" 
                    ? query.OrderBy(a => a.Year).ThenBy(a => a.Month)
                    : query.OrderByDescending(a => a.Year).ThenByDescending(a => a.Month),
                "co2eq" => filter.SortOrder?.ToLower() == "asc"
                    ? query.OrderBy(a => a.CO2eq)
                    : query.OrderByDescending(a => a.CO2eq),
                "scope" => filter.SortOrder?.ToLower() == "asc"
                    ? query.OrderBy(a => a.EmissionCategory.ScopeName)
                    : query.OrderByDescending(a => a.EmissionCategory.ScopeName),
                _ => query.OrderByDescending(a => a.Year).ThenByDescending(a => a.Month)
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
    [Authorize]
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

            // Validate fuel exists
            var fuel = await _fuelRepository.GetByIdAsync(updateDto.FuelId);
            if (fuel == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Nhiên liệu không tồn tại",
                    new List<string> { $"Nhiên liệu với ID {updateDto.FuelId} không tồn tại" }
                ));
            }

            // Validate emission category exists
            var category = await _emissionCategoryRepository.GetByIdAsync(updateDto.CategoryId);
            if (category == null)
            {
                return BadRequest(ApiResponseDto<ActivityDto>.ErrorResponse(
                    "Danh mục phát thải không tồn tại",
                    new List<string> { $"Danh mục phát thải với ID {updateDto.CategoryId} không tồn tại" }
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

            // Update activity
            activity.SourceName = updateDto.SourceName;
            activity.CategoryId = updateDto.CategoryId;
            activity.FuelId = updateDto.FuelId;
            activity.Quantity = updateDto.Quantity;
            activity.EquipmentName = updateDto.EquipmentName;
            activity.DataSourceId = updateDto.DataSourceId;
            activity.Year = updateDto.Year;
            activity.Month = updateDto.Month;
            activity.LocationId = updateDto.LocationId;
            activity.UpdatedAt = DateTime.UtcNow;
            activity.UpdatedBy = userId;
            activity.AttachmentsJson = updateDto.Attachments != null && updateDto.Attachments.Any()
                ? System.Text.Json.JsonSerializer.Serialize(updateDto.Attachments)
                : null;

            // Recalculate CO2eq based on fuel type
            decimal co2eq;
            string calculationMethod;

            // Check if this is Fire Extinguisher (Bình chữa cháy) - GHG-1-12
            if (updateDto.FuelId == EmissionConstants.FuelIds.BinhCC_MT3 ||
                updateDto.FuelId == EmissionConstants.FuelIds.BinhCC_NCF24 ||
                updateDto.FuelId == EmissionConstants.FuelIds.BinhCC_45kg)
            {
                // Default to 0 if not provided
                // Fallback: If TotalBottles not provided, use Quantity field
                int totalBottles = updateDto.TotalBottles ?? (int)updateDto.Quantity;
                int usedBottles = updateDto.UsedBottles ?? 0;

                _logger.LogInformation("=== BÌNH CHỮA CHÁY DEBUG ===");
                _logger.LogInformation("FuelId: {FuelId}", updateDto.FuelId);
                _logger.LogInformation("TotalBottles: {TotalBottles}", totalBottles);
                _logger.LogInformation("UsedBottles: {UsedBottles}", usedBottles);

                // Get bottle mass and leakage rate based on fuel type
                decimal bottleMass = updateDto.FuelId switch
                {
                    EmissionConstants.FuelIds.BinhCC_MT3 => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_3kg,
                    EmissionConstants.FuelIds.BinhCC_NCF24 => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_24kg,
                    EmissionConstants.FuelIds.BinhCC_45kg => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_45kg,
                    _ => 0
                };

                decimal leakageRate = updateDto.FuelId switch
                {
                    EmissionConstants.FuelIds.BinhCC_MT3 => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_3kg,
                    EmissionConstants.FuelIds.BinhCC_NCF24 => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_24kg,
                    EmissionConstants.FuelIds.BinhCC_45kg => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_45kg,
                    _ => 0
                };

                _logger.LogInformation("BottleMass: {BottleMass}", bottleMass);
                _logger.LogInformation("LeakageRate: {LeakageRate}", leakageRate);

                // Calculate using fire extinguisher formula
                (co2eq, calculationMethod) = _emissionCalculationService.CalculateFireExtinguisherEmissions(
                    totalBottles,
                    usedBottles,
                    bottleMass,
                    leakageRate
                );

                _logger.LogInformation("Kết quả: CO2eq = {CO2eq}, Method = {Method}", co2eq, calculationMethod);
                _logger.LogInformation("=== KẾT THÚC DEBUG ===");
                // Store only TotalBottles in Quantity field
                activity.Quantity = totalBottles;
            }
            // Check if this is Wastewater (Nước thải sinh hoạt) - GHG-1-09
            else if (updateDto.FuelId == EmissionConstants.FuelIds.NuocThaiSH)
            {
                // Default to 0 if not provided
                int nvKhongKTX = updateDto.NvKhongKTX ?? 0;
                int nvOKTX = updateDto.NvOKTX ?? 0;
                int ngayLamViec = updateDto.NgayLamViec ?? 0;
                int ngayOKTX = updateDto.NgayOKTX ?? 0;

                (co2eq, calculationMethod) = _emissionCalculationService.CalculateNuocThaiSinhHoatEmissions(
                    nvKhongKTX,
                    nvOKTX,
                    ngayLamViec,
                    ngayOKTX
                );

                activity.Quantity = nvKhongKTX + nvOKTX;
            }
            // Check if this is Gasoline (Xăng)
            else if (category.CategoryName.Contains("[GHG-1-05]") || category.CategoryName.Contains("Xăng"))
            {
                (co2eq, calculationMethod) = _emissionCalculationService.CalculateGasolineEmissions(updateDto.Quantity);
            }
            else
            {
                // Use standard emission factor calculation
                co2eq = (updateDto.Quantity * fuel.EmissionFactor) / 1000m;
                calculationMethod = "emission_factor";
            }

            activity.CO2eq = co2eq;
            activity.CalculationMethod = calculationMethod;

            await _activityRepository.UpdateAsync(activity);
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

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
    [Authorize]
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

            // Delete activity
            await _activityRepository.DeleteAsync(activity);
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null!,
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
    /// <param name="yearFrom">Start year</param>
    /// <param name="monthFrom">Start month</param>
    /// <param name="yearTo">End year</param>
    /// <param name="monthTo">End month</param>
    /// <returns>Activity summary</returns>
    [HttpGet("summary")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<ActivitySummaryResponseDto>>> GetActivitySummary(
        [FromQuery] int? yearFrom,
        [FromQuery] int? monthFrom,
        [FromQuery] int? yearTo,
        [FromQuery] int? monthTo)
    {
        try
        {
            var query = _activityRepository.GetQueryable()
                .Include(a => a.EmissionCategory)
                .Where(a => !a.EmissionCategory.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                .AsQueryable();

            if (yearFrom.HasValue)
            {
                query = query.Where(a => a.Year >= yearFrom.Value);
                if (monthFrom.HasValue)
                {
                    query = query.Where(a => a.Year > yearFrom.Value || (a.Year == yearFrom.Value && a.Month >= monthFrom.Value));
                }
            }

            if (yearTo.HasValue)
            {
                query = query.Where(a => a.Year <= yearTo.Value);
                if (monthTo.HasValue)
                {
                    query = query.Where(a => a.Year < yearTo.Value || (a.Year == yearTo.Value && a.Month <= monthTo.Value));
                }
            }

            var activities = await query.ToListAsync();

            var byScope = activities
                .GroupBy(a => a.EmissionCategory.ScopeName)
                .Select(g => new ActivitySummaryDto
                {
                    Scope = g.Key,
                    Category = "All",
                    TotalCO2eq = g.Sum(a => a.CO2eq ?? 0),
                    ActivityCount = g.Count()
                })
                .ToList();

            var byCategory = activities
                .GroupBy(a => new { Scope = a.EmissionCategory.ScopeName, Category = a.EmissionCategory.CategoryName })
                .Select(g => new ActivitySummaryDto
                {
                    Scope = g.Key.Scope,
                    Category = g.Key.Category,
                    TotalCO2eq = g.Sum(a => a.CO2eq ?? 0),
                    ActivityCount = g.Count()
                })
                .ToList();

            var summary = new ActivitySummaryResponseDto
            {
                TotalCO2eq = activities.Sum(a => a.CO2eq ?? 0),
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
            await Task.CompletedTask;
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

    /// <summary>
    /// Import activities from Excel file (GHG-1-05, GHG-1-14, GHG-1-15)
    /// </summary>
    /// <param name="importDto">Excel import data</param>
    /// <returns>Import result with created activity</returns>
    [HttpPost("import-excel")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<ImportExcelResponse>>> ImportExcelActivities([FromBody] ImportExcelActivityDto importDto)
    {
        try
        {
            _logger.LogInformation("=== IMPORT EXCEL ACTIVITIES ===");
            _logger.LogInformation("CategoryId: {CategoryId}, Year: {Year}, Month: {Month}", 
                importDto.CategoryId, importDto.Year, importDto.Month);
            _logger.LogInformation("Total sheets: {SheetCount}", importDto.Sheets.Count);

            // Validate input
            if (importDto.Sheets == null || importDto.Sheets.Count == 0)
            {
                return BadRequest(ApiResponseDto<ImportExcelResponse>.ErrorResponse(
                    "Không có dữ liệu Excel",
                    new List<string> { "Vui lòng chọn file Excel hợp lệ" }
                ));
            }

            // Get category
            var category = await _emissionCategoryRepository.GetByIdAsync(importDto.CategoryId);
            if (category == null)
            {
                return NotFound(ApiResponseDto<ImportExcelResponse>.ErrorResponse(
                    "Không tìm thấy danh mục phát thải",
                    new List<string> { $"CategoryId {importDto.CategoryId} không tồn tại" }
                ));
            }

            // Validate category supports Excel import
            bool isGasoline = category.CategoryName.Contains("[GHG-1-05]");
            bool isTransportOutbound = category.CategoryName.Contains("[GHG-1-14]");
            bool isTransportInbound = category.CategoryName.Contains("[GHG-1-15]");

            if (!isGasoline && !isTransportOutbound && !isTransportInbound)
            {
                return BadRequest(ApiResponseDto<ImportExcelResponse>.ErrorResponse(
                    "Danh mục này không hỗ trợ import Excel",
                    new List<string> { "Chỉ hỗ trợ GHG-1-05, GHG-1-14, GHG-1-15" }
                ));
            }

            // Process all sheets and sum quantities
            decimal totalQuantity = 0;
            int totalRows = 0;
            var errors = new List<string>();

            foreach (var sheet in importDto.Sheets)
            {
                _logger.LogInformation("Processing sheet: {SheetName} with {RowCount} rows", 
                    sheet.SheetName, sheet.Rows.Count);

                foreach (var row in sheet.Rows)
                {
                    // Validate row data
                    if (row.Quantity <= 0)
                    {
                        errors.Add($"Sheet '{sheet.SheetName}': Số lượng không hợp lệ ({row.Quantity})");
                        continue;
                    }

                    // For gasoline, validate fuel type
                    if (isGasoline && row.FuelType != "A95")
                    {
                        errors.Add($"Sheet '{sheet.SheetName}': Chỉ chấp nhận xăng A95, nhận được '{row.FuelType}'");
                        continue;
                    }

                    totalQuantity += row.Quantity;
                    totalRows++;
                }
            }

            if (totalRows == 0)
            {
                return BadRequest(ApiResponseDto<ImportExcelResponse>.ErrorResponse(
                    "Không có dữ liệu hợp lệ",
                    errors.Count > 0 ? errors : new List<string> { "Không tìm thấy dữ liệu hợp lệ trong file Excel" }
                ));
            }

            _logger.LogInformation("Total quantity from Excel: {TotalQuantity} from {TotalRows} rows", 
                totalQuantity, totalRows);

            // Calculate CO2eq based on category
            decimal co2eq = 0;
            string calculationMethod = "";

            if (isGasoline)
            {
                // GHG-1-05: Gasoline
                (co2eq, calculationMethod) = _emissionCalculationService.CalculateGasolineEmissions(totalQuantity);
                _logger.LogInformation("Gasoline calculation: {Quantity} liters → {CO2eq} tCO2e", 
                    totalQuantity, co2eq);
            }
            else if (isTransportOutbound)
            {
                // GHG-1-14: Transport outbound (km)
                co2eq = totalQuantity * 0.25561m / 1000;
                calculationMethod = $"[VẬN CHUYỂN XUẤT HÀNG] {totalQuantity:F2}km | Hệ số=0.25561 | CO₂={totalQuantity:F2}×0.25561/1000 = {co2eq:F4}tCO₂e";
                _logger.LogInformation("Transport outbound: {Distance} km → {CO2eq} tCO2e", 
                    totalQuantity, co2eq);
            }
            else if (isTransportInbound)
            {
                // GHG-1-15: Transport inbound (km)
                co2eq = totalQuantity * 0.70603m / 1000;
                calculationMethod = $"[VẬN CHUYỂN NHẬP HÀNG] {totalQuantity:F2}km | Hệ số=0.70603 | CO₂={totalQuantity:F2}×0.70603/1000 = {co2eq:F4}tCO₂e";
                _logger.LogInformation("Transport inbound: {Distance} km → {CO2eq} tCO2e", 
                    totalQuantity, co2eq);
            }

            // Get fuel ID based on category
            int fuelId = isGasoline ? 4 : 16; // 4=Gasoline (A95), 16=KM

            // Get user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int userId = int.TryParse(userIdClaim, out int parsedUserId) ? parsedUserId : 1; // Default to 1 if not found

            // Check if activity already exists for this month (same category, location, month, year)
            var existingActivity = await _activityRepository.GetAllAsync();
            var existing = existingActivity.FirstOrDefault(a => 
                a.CategoryId == importDto.CategoryId &&
                a.LocationId == importDto.LocationId &&
                a.Month == importDto.Month &&
                a.Year == importDto.Year &&
                a.DataSourceId == importDto.DataSourceId);

            if (existing != null)
            {
                // UPDATE existing activity
                _logger.LogInformation("Updating existing activity: ID={ActivityId}", existing.ActivityId);
                
                existing.Quantity = totalQuantity;
                existing.CO2eq = co2eq;
                existing.EquipmentName = isGasoline ? "Hóa đơn mua hàng" : 
                                        (isTransportOutbound || isTransportInbound) ? "XNK thống kê" : 
                                        $"Tổng hợp {totalRows} dòng từ {importDto.Sheets.Count} sheet(s)";
                existing.CalculationMethod = calculationMethod;
                existing.DataSourceId = importDto.DataSourceId;
                existing.UpdatedAt = DateTime.UtcNow;
                
                await _activityRepository.UpdateAsync(existing);
                GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();
                
                _logger.LogInformation("Activity updated: ID={ActivityId}, CO2eq={CO2eq}", 
                    existing.ActivityId, existing.CO2eq);

                // Prepare response
                var updateResponse = new ImportExcelResponse
                {
                    Success = true,
                    TotalSheets = importDto.Sheets.Count,
                    TotalRows = totalRows,
                    TotalQuantity = totalQuantity,
                    CO2eq = co2eq,
                    Message = $"Đã cập nhật {totalRows} dòng từ {importDto.Sheets.Count} sheet(s) (ghi đè dữ liệu cũ)",
                    Errors = errors,
                    CreatedActivity = new ActivityDto
                    {
                        ActivityId = existing.ActivityId,
                        CategoryId = existing.CategoryId,
                        CategoryName = category.CategoryName,
                        FuelId = existing.FuelId,
                        Quantity = existing.Quantity,
                        CO2eq = existing.CO2eq,
                        Month = existing.Month,
                        Year = existing.Year,
                        LocationId = existing.LocationId,
                        DataSourceId = existing.DataSourceId,
                        SourceName = existing.SourceName,
                        EquipmentName = existing.EquipmentName,
                        CalculationMethod = existing.CalculationMethod
                    }
                };

                return Ok(ApiResponseDto<ImportExcelResponse>.SuccessResponse(
                    updateResponse,
                    $"Cập nhật thành công {totalRows} dòng dữ liệu"
                ));
            }

            // Create NEW activity
            var activity = new Activity
            {
                CategoryId = importDto.CategoryId,
                FuelId = fuelId,
                Quantity = totalQuantity,
                CO2eq = co2eq,
                Month = importDto.Month,
                Year = importDto.Year,
                LocationId = importDto.LocationId,
                DataSourceId = importDto.DataSourceId,
                SourceName = $"{category.CategoryName}",
                EquipmentName = isGasoline ? "Hóa đơn mua hàng" : 
                               (isTransportOutbound || isTransportInbound) ? "XNK thống kê" : 
                               $"Tổng hợp {totalRows} dòng từ {importDto.Sheets.Count} sheet(s)",
                CalculationMethod = calculationMethod,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _activityRepository.AddAsync(activity);
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            _logger.LogInformation("Activity created: ID={ActivityId}, CO2eq={CO2eq}", 
                activity.ActivityId, activity.CO2eq);
            
            // Save Excel file as attachment if provided
            if (!string.IsNullOrEmpty(importDto.ExcelFileBase64) && !string.IsNullOrEmpty(importDto.ExcelFileName))
            {
                try
                {
                    // Create upload directory
                    var uploadPath = Path.Combine("wwwroot", "uploads", "excel", importDto.Year.ToString(), importDto.Month.ToString());
                    Directory.CreateDirectory(uploadPath);
                    
                    // Generate unique filename
                    var fileExtension = Path.GetExtension(importDto.ExcelFileName);
                    var uniqueFileName = $"{activity.ActivityId}_{DateTime.UtcNow:yyyyMMddHHmmss}{fileExtension}";
                    var filePath = Path.Combine(uploadPath, uniqueFileName);
                    
                    // Decode and save file
                    var fileBytes = Convert.FromBase64String(importDto.ExcelFileBase64);
                    await System.IO.File.WriteAllBytesAsync(filePath, fileBytes);
                    
                    // Save attachment info to AttachmentsJson field
                    var attachmentInfo = new AttachmentInfo
                    {
                        FileName = importDto.ExcelFileName,
                        FilePath = $"/uploads/excel/{importDto.Year}/{importDto.Month}/{uniqueFileName}",
                        FileType = fileExtension,
                        FileSize = fileBytes.Length,
                        UploadedAt = DateTime.UtcNow
                    };
                    
                    var attachmentsList = new List<AttachmentInfo> { attachmentInfo };
                    activity.AttachmentsJson = System.Text.Json.JsonSerializer.Serialize(attachmentsList);
                    await _activityRepository.UpdateAsync(activity);
                    GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();
                    
                    _logger.LogInformation("Excel file saved as attachment: {FileName}", uniqueFileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save Excel file as attachment");
                    // Don't fail the whole operation if attachment save fails
                }
            }

            // Prepare response
            var response = new ImportExcelResponse
            {
                Success = true,
                TotalSheets = importDto.Sheets.Count,
                TotalRows = totalRows,
                TotalQuantity = totalQuantity,
                CO2eq = co2eq,
                Message = $"Đã import thành công {totalRows} dòng từ {importDto.Sheets.Count} sheet(s)",
                Errors = errors,
                CreatedActivity = new ActivityDto
                {
                    ActivityId = activity.ActivityId,
                    CategoryId = activity.CategoryId,
                    CategoryName = category.CategoryName,
                    FuelId = activity.FuelId,
                    Quantity = activity.Quantity,
                    CO2eq = activity.CO2eq,
                    Month = activity.Month,
                    Year = activity.Year,
                    LocationId = activity.LocationId,
                    DataSourceId = activity.DataSourceId,
                    SourceName = activity.SourceName,
                    EquipmentName = activity.EquipmentName,
                    CalculationMethod = activity.CalculationMethod
                }
            };

            return Ok(ApiResponseDto<ImportExcelResponse>.SuccessResponse(
                response,
                $"Import thành công {totalRows} dòng dữ liệu"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while importing Excel activities");
            return StatusCode(500, ApiResponseDto<ImportExcelResponse>.ErrorResponse(
                "Đã xảy ra lỗi khi import dữ liệu Excel",
                new List<string> { ex.Message }
            ));
        }
    }
}
