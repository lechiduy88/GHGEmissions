using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/emission-sources")]
[Authorize]
public class EmissionSourcesController : ControllerBase
{
    private readonly IEmissionSourceRepository _emissionSourceRepository;
    private readonly IRepository<Category> _categoryRepository;
    private readonly ILogger<EmissionSourcesController> _logger;

    public EmissionSourcesController(
        IEmissionSourceRepository emissionSourceRepository,
        IRepository<Category> categoryRepository,
        ILogger<EmissionSourcesController> logger)
    {
        _emissionSourceRepository = emissionSourceRepository;
        _categoryRepository = categoryRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all emission sources with optional filtering
    /// </summary>
    /// <param name="scope">Filter by scope (1, 2, or 3)</param>
    /// <param name="categoryId">Filter by category ID</param>
    /// <param name="activeOnly">Filter only active sources</param>
    /// <returns>List of emission sources</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<EmissionSourceDto>>>> GetEmissionSources(
        [FromQuery] string? scope = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool activeOnly = false)
    {
        try
        {
            IEnumerable<EmissionSource> sources;

            if (!string.IsNullOrEmpty(scope))
            {
                sources = await _emissionSourceRepository.GetByScopeAsync(scope);
            }
            else if (categoryId.HasValue)
            {
                sources = await _emissionSourceRepository.GetByCategoryAsync(categoryId.Value);
            }
            else if (activeOnly)
            {
                sources = await _emissionSourceRepository.GetActiveSourcesAsync();
            }
            else
            {
                sources = await _emissionSourceRepository.GetAllWithIncludesAsync(s => s.Category);
            }

            var sourceDtos = sources
                .Select(s => new EmissionSourceDto
                {
                    SourceId = s.SourceId,
                    SourceName = s.SourceName,
                    Scope = s.Scope,
                    CategoryId = s.CategoryId,
                    CategoryName = s.Category?.CategoryName,
                    Description = s.Description,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    UpdatedAt = s.UpdatedAt
                })
                .ToList();

            return Ok(ApiResponseDto<IEnumerable<EmissionSourceDto>>.SuccessResponse(
                sourceDtos,
                "Lấy danh sách nguồn phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission sources");
            return StatusCode(500, ApiResponseDto<IEnumerable<EmissionSourceDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách nguồn phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emission source by ID
    /// </summary>
    /// <param name="id">Emission source ID</param>
    /// <returns>Emission source details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<EmissionSourceDto>>> GetEmissionSource(int id)
    {
        try
        {
            var source = await _emissionSourceRepository.GetByIdWithIncludesAsync(id, s => s.Category);
            
            if (source == null)
            {
                return NotFound(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Không tìm thấy nguồn phát thải",
                    new List<string> { $"Nguồn phát thải với ID {id} không tồn tại" }
                ));
            }

            var sourceDto = new EmissionSourceDto
            {
                SourceId = source.SourceId,
                SourceName = source.SourceName,
                Scope = source.Scope,
                CategoryId = source.CategoryId,
                CategoryName = source.Category?.CategoryName,
                Description = source.Description,
                IsActive = source.IsActive,
                CreatedAt = source.CreatedAt,
                UpdatedAt = source.UpdatedAt
            };

            return Ok(ApiResponseDto<EmissionSourceDto>.SuccessResponse(
                sourceDto,
                "Lấy thông tin nguồn phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission source {SourceId}", id);
            return StatusCode(500, ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin nguồn phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Create a new emission source
    /// </summary>
    /// <param name="createDto">Emission source creation data</param>
    /// <returns>Created emission source</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<EmissionSourceDto>>> CreateEmissionSource([FromBody] CreateEmissionSourceDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            // Check if category exists
            var categoryExists = await _categoryRepository.ExistsAsync(c => c.CategoryId == createDto.CategoryId);
            if (!categoryExists)
            {
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Danh mục không tồn tại",
                    new List<string> { $"Danh mục với ID {createDto.CategoryId} không tồn tại" }
                ));
            }

            // Check if emission source name already exists in the same scope and category
            var existingSource = await _emissionSourceRepository.FirstOrDefaultAsync(
                s => s.SourceName == createDto.SourceName && 
                     s.Scope == createDto.Scope && 
                     s.CategoryId == createDto.CategoryId
            );

            if (existingSource != null)
            {
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Nguồn phát thải đã tồn tại",
                    new List<string> { $"Nguồn phát thải '{createDto.SourceName}' đã tồn tại trong phạm vi và danh mục này" }
                ));
            }

            var source = new EmissionSource
            {
                SourceName = createDto.SourceName,
                Scope = createDto.Scope,
                CategoryId = createDto.CategoryId,
                Description = createDto.Description,
                IsActive = createDto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdSource = await _emissionSourceRepository.AddAsync(source);
            
            // Load category for response
            var sourceWithCategory = await _emissionSourceRepository.GetByIdWithIncludesAsync(
                createdSource.SourceId, 
                s => s.Category
            );

            var sourceDto = new EmissionSourceDto
            {
                SourceId = sourceWithCategory!.SourceId,
                SourceName = sourceWithCategory.SourceName,
                Scope = sourceWithCategory.Scope,
                CategoryId = sourceWithCategory.CategoryId,
                CategoryName = sourceWithCategory.Category?.CategoryName,
                Description = sourceWithCategory.Description,
                IsActive = sourceWithCategory.IsActive,
                CreatedAt = sourceWithCategory.CreatedAt,
                UpdatedAt = sourceWithCategory.UpdatedAt
            };

            return CreatedAtAction(
                nameof(GetEmissionSource),
                new { id = sourceDto.SourceId },
                ApiResponseDto<EmissionSourceDto>.SuccessResponse(
                    sourceDto,
                    "Tạo nguồn phát thải thành công"
                )
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating emission source");
            return StatusCode(500, ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                "Đã xảy ra lỗi khi tạo nguồn phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Update an existing emission source
    /// </summary>
    /// <param name="id">Emission source ID</param>
    /// <param name="updateDto">Emission source update data</param>
    /// <returns>Updated emission source</returns>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<EmissionSourceDto>>> UpdateEmissionSource(
        int id, 
        [FromBody] UpdateEmissionSourceDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            var source = await _emissionSourceRepository.GetByIdAsync(id);
            
            if (source == null)
            {
                return NotFound(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Không tìm thấy nguồn phát thải",
                    new List<string> { $"Nguồn phát thải với ID {id} không tồn tại" }
                ));
            }

            // Check if category exists
            var categoryExists = await _categoryRepository.ExistsAsync(c => c.CategoryId == updateDto.CategoryId);
            if (!categoryExists)
            {
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Danh mục không tồn tại",
                    new List<string> { $"Danh mục với ID {updateDto.CategoryId} không tồn tại" }
                ));
            }

            // Check if emission source name already exists in the same scope and category (excluding current source)
            var existingSource = await _emissionSourceRepository.FirstOrDefaultAsync(
                s => s.SourceName == updateDto.SourceName && 
                     s.Scope == updateDto.Scope && 
                     s.CategoryId == updateDto.CategoryId &&
                     s.SourceId != id
            );

            if (existingSource != null)
            {
                return BadRequest(ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                    "Nguồn phát thải đã tồn tại",
                    new List<string> { $"Nguồn phát thải '{updateDto.SourceName}' đã tồn tại trong phạm vi và danh mục này" }
                ));
            }

            source.SourceName = updateDto.SourceName;
            source.Scope = updateDto.Scope;
            source.CategoryId = updateDto.CategoryId;
            source.Description = updateDto.Description;
            source.IsActive = updateDto.IsActive;
            source.UpdatedAt = DateTime.UtcNow;

            await _emissionSourceRepository.UpdateAsync(source);

            // Load category for response
            var sourceWithCategory = await _emissionSourceRepository.GetByIdWithIncludesAsync(
                source.SourceId, 
                s => s.Category
            );

            var sourceDto = new EmissionSourceDto
            {
                SourceId = sourceWithCategory!.SourceId,
                SourceName = sourceWithCategory.SourceName,
                Scope = sourceWithCategory.Scope,
                CategoryId = sourceWithCategory.CategoryId,
                CategoryName = sourceWithCategory.Category?.CategoryName,
                Description = sourceWithCategory.Description,
                IsActive = sourceWithCategory.IsActive,
                CreatedAt = sourceWithCategory.CreatedAt,
                UpdatedAt = sourceWithCategory.UpdatedAt
            };

            return Ok(ApiResponseDto<EmissionSourceDto>.SuccessResponse(
                sourceDto,
                "Cập nhật nguồn phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating emission source {SourceId}", id);
            return StatusCode(500, ApiResponseDto<EmissionSourceDto>.ErrorResponse(
                "Đã xảy ra lỗi khi cập nhật nguồn phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Delete an emission source
    /// </summary>
    /// <param name="id">Emission source ID</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteEmissionSource(int id)
    {
        try
        {
            var source = await _emissionSourceRepository.GetByIdWithIncludesAsync(id, s => s.Activities);
            
            if (source == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy nguồn phát thải",
                    new List<string> { $"Nguồn phát thải với ID {id} không tồn tại" }
                ));
            }

            // Check if emission source has associated activities
            if (source.Activities.Any())
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(
                    "Không thể xóa nguồn phát thải",
                    new List<string> { "Nguồn phát thải này đang được sử dụng bởi các hoạt động. Vui lòng xóa các hoạt động trước." }
                ));
            }

            await _emissionSourceRepository.DeleteAsync(source);

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null,
                "Xóa nguồn phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting emission source {SourceId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa nguồn phát thải",
                new List<string> { ex.Message }
            ));
        }
    }
}
