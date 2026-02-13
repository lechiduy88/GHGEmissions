using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FuelsController : ControllerBase
{
    private readonly IFuelRepository _fuelRepository;
    private readonly ILogger<FuelsController> _logger;

    public FuelsController(
        IFuelRepository fuelRepository,
        ILogger<FuelsController> logger)
    {
        _fuelRepository = fuelRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all fuels with optional filtering
    /// </summary>
    /// <param name="activeOnly">Filter only active fuels</param>
    /// <returns>List of fuels</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<FuelDto>>>> GetFuels(
        [FromQuery] bool activeOnly = false)
    {
        try
        {
            IEnumerable<Fuel> fuels;

            if (activeOnly)
            {
                fuels = await _fuelRepository.GetActiveFuelsAsync();
            }
            else
            {
                fuels = await _fuelRepository.GetAllAsync();
            }

            var fuelDtos = fuels
                .Select(f => new FuelDto
                {
                    FuelId = f.FuelId,
                    FuelName = f.FuelName,
                    Unit = f.Unit,
                    EmissionFactor = f.EmissionFactor,
                    SourceReference = f.SourceReference,
                    Version = f.Version,
                    EffectiveDate = f.EffectiveDate,
                    IsActive = f.IsActive,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .ToList();

            return Ok(ApiResponseDto<IEnumerable<FuelDto>>.SuccessResponse(
                fuelDtos,
                "Lấy danh sách nhiên liệu thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting fuels");
            return StatusCode(500, ApiResponseDto<IEnumerable<FuelDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách nhiên liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get fuel by ID
    /// </summary>
    /// <param name="id">Fuel ID</param>
    /// <returns>Fuel details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<FuelDto>>> GetFuel(int id)
    {
        try
        {
            var fuel = await _fuelRepository.GetByIdAsync(id);
            
            if (fuel == null)
            {
                return NotFound(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Không tìm thấy nhiên liệu",
                    new List<string> { $"Nhiên liệu với ID {id} không tồn tại" }
                ));
            }

            var fuelDto = new FuelDto
            {
                FuelId = fuel.FuelId,
                FuelName = fuel.FuelName,
                Unit = fuel.Unit,
                EmissionFactor = fuel.EmissionFactor,
                SourceReference = fuel.SourceReference,
                Version = fuel.Version,
                EffectiveDate = fuel.EffectiveDate,
                IsActive = fuel.IsActive,
                CreatedAt = fuel.CreatedAt,
                UpdatedAt = fuel.UpdatedAt
            };

            return Ok(ApiResponseDto<FuelDto>.SuccessResponse(
                fuelDto,
                "Lấy thông tin nhiên liệu thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting fuel {FuelId}", id);
            return StatusCode(500, ApiResponseDto<FuelDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin nhiên liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Create a new fuel
    /// </summary>
    /// <param name="createDto">Fuel creation data</param>
    /// <returns>Created fuel</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<FuelDto>>> CreateFuel([FromBody] CreateFuelDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            // Check if fuel name already exists
            var existingFuel = await _fuelRepository.GetByNameAsync(createDto.FuelName);
            if (existingFuel != null)
            {
                return BadRequest(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Nhiên liệu đã tồn tại",
                    new List<string> { $"Nhiên liệu '{createDto.FuelName}' đã tồn tại" }
                ));
            }

            var fuel = new Fuel
            {
                FuelName = createDto.FuelName,
                Unit = createDto.Unit,
                EmissionFactor = createDto.EmissionFactor,
                SourceReference = createDto.SourceReference,
                Version = 1,
                EffectiveDate = createDto.EffectiveDate ?? DateTime.UtcNow,
                IsActive = createDto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdFuel = await _fuelRepository.AddAsync(fuel);

            var fuelDto = new FuelDto
            {
                FuelId = createdFuel.FuelId,
                FuelName = createdFuel.FuelName,
                Unit = createdFuel.Unit,
                EmissionFactor = createdFuel.EmissionFactor,
                SourceReference = createdFuel.SourceReference,
                Version = createdFuel.Version,
                EffectiveDate = createdFuel.EffectiveDate,
                IsActive = createdFuel.IsActive,
                CreatedAt = createdFuel.CreatedAt,
                UpdatedAt = createdFuel.UpdatedAt
            };

            return CreatedAtAction(
                nameof(GetFuel),
                new { id = fuelDto.FuelId },
                ApiResponseDto<FuelDto>.SuccessResponse(
                    fuelDto,
                    "Tạo nhiên liệu thành công"
                )
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating fuel");
            return StatusCode(500, ApiResponseDto<FuelDto>.ErrorResponse(
                "Đã xảy ra lỗi khi tạo nhiên liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Update an existing fuel
    /// </summary>
    /// <param name="id">Fuel ID</param>
    /// <param name="updateDto">Fuel update data</param>
    /// <returns>Updated fuel</returns>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<FuelDto>>> UpdateFuel(
        int id, 
        [FromBody] UpdateFuelDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            var fuel = await _fuelRepository.GetByIdAsync(id);
            
            if (fuel == null)
            {
                return NotFound(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Không tìm thấy nhiên liệu",
                    new List<string> { $"Nhiên liệu với ID {id} không tồn tại" }
                ));
            }

            // Check if fuel name already exists (excluding current fuel)
            var existingFuel = await _fuelRepository.FirstOrDefaultAsync(
                f => f.FuelName == updateDto.FuelName && f.FuelId != id
            );

            if (existingFuel != null)
            {
                return BadRequest(ApiResponseDto<FuelDto>.ErrorResponse(
                    "Nhiên liệu đã tồn tại",
                    new List<string> { $"Nhiên liệu '{updateDto.FuelName}' đã tồn tại" }
                ));
            }

            // If emission factor changed, increment version
            bool emissionFactorChanged = fuel.EmissionFactor != updateDto.EmissionFactor;
            
            fuel.FuelName = updateDto.FuelName;
            fuel.Unit = updateDto.Unit;
            fuel.EmissionFactor = updateDto.EmissionFactor;
            fuel.SourceReference = updateDto.SourceReference;
            fuel.IsActive = updateDto.IsActive;
            fuel.UpdatedAt = DateTime.UtcNow;

            if (emissionFactorChanged)
            {
                fuel.Version += 1;
                fuel.EffectiveDate = updateDto.EffectiveDate ?? DateTime.UtcNow;
            }

            await _fuelRepository.UpdateAsync(fuel);

            var fuelDto = new FuelDto
            {
                FuelId = fuel.FuelId,
                FuelName = fuel.FuelName,
                Unit = fuel.Unit,
                EmissionFactor = fuel.EmissionFactor,
                SourceReference = fuel.SourceReference,
                Version = fuel.Version,
                EffectiveDate = fuel.EffectiveDate,
                IsActive = fuel.IsActive,
                CreatedAt = fuel.CreatedAt,
                UpdatedAt = fuel.UpdatedAt
            };

            return Ok(ApiResponseDto<FuelDto>.SuccessResponse(
                fuelDto,
                "Cập nhật nhiên liệu thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating fuel {FuelId}", id);
            return StatusCode(500, ApiResponseDto<FuelDto>.ErrorResponse(
                "Đã xảy ra lỗi khi cập nhật nhiên liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Delete a fuel
    /// </summary>
    /// <param name="id">Fuel ID</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteFuel(int id)
    {
        try
        {
            var fuel = await _fuelRepository.GetByIdWithIncludesAsync(id, f => f.Activities);
            
            if (fuel == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy nhiên liệu",
                    new List<string> { $"Nhiên liệu với ID {id} không tồn tại" }
                ));
            }

            // Check if fuel has associated activities
            if (fuel.Activities.Any())
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(
                    "Không thể xóa nhiên liệu",
                    new List<string> { "Nhiên liệu này đang được sử dụng bởi các hoạt động. Vui lòng xóa các hoạt động trước." }
                ));
            }

            await _fuelRepository.DeleteAsync(fuel);

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null,
                "Xóa nhiên liệu thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting fuel {FuelId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa nhiên liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emission factor history for a fuel
    /// </summary>
    /// <param name="id">Fuel ID</param>
    /// <returns>List of emission factor versions</returns>
    [HttpGet("{id}/emission-factors")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<FuelDto>>>> GetEmissionFactorHistory(int id)
    {
        try
        {
            var fuel = await _fuelRepository.GetByIdAsync(id);
            
            if (fuel == null)
            {
                return NotFound(ApiResponseDto<IEnumerable<FuelDto>>.ErrorResponse(
                    "Không tìm thấy nhiên liệu",
                    new List<string> { $"Nhiên liệu với ID {id} không tồn tại" }
                ));
            }

            var history = await _fuelRepository.GetEmissionFactorHistoryAsync(fuel.FuelName);

            var historyDtos = history
                .Select(f => new FuelDto
                {
                    FuelId = f.FuelId,
                    FuelName = f.FuelName,
                    Unit = f.Unit,
                    EmissionFactor = f.EmissionFactor,
                    SourceReference = f.SourceReference,
                    Version = f.Version,
                    EffectiveDate = f.EffectiveDate,
                    IsActive = f.IsActive,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .ToList();

            return Ok(ApiResponseDto<IEnumerable<FuelDto>>.SuccessResponse(
                historyDtos,
                "Lấy lịch sử hệ số phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission factor history for fuel {FuelId}", id);
            return StatusCode(500, ApiResponseDto<IEnumerable<FuelDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy lịch sử hệ số phát thải",
                new List<string> { ex.Message }
            ));
        }
    }
}
