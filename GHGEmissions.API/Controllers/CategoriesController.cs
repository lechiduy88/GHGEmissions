using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly IRepository<Category> _categoryRepository;
    private readonly IRepository<Scope> _scopeRepository;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(
        IRepository<Category> categoryRepository,
        IRepository<Scope> scopeRepository,
        ILogger<CategoriesController> logger)
    {
        _categoryRepository = categoryRepository;
        _scopeRepository = scopeRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all categories
    /// </summary>
    /// <returns>List of all categories</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<CategoryDto>>>> GetCategories()
    {
        try
        {
            var categories = await _categoryRepository.GetAllAsync();
            
            var categoryDtos = categories
                .OrderBy(c => c.ScopeId)
                .ThenBy(c => c.DisplayOrder)
                .Select(c => new CategoryDto
                {
                    CategoryId = c.CategoryId,
                    ScopeId = c.ScopeId,
                    CategoryName = c.CategoryName,
                    Description = c.Description,
                    Icon = c.Icon,
                    DisplayOrder = c.DisplayOrder,
                    IsActive = c.IsActive,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt
                })
                .ToList();

            return Ok(ApiResponseDto<IEnumerable<CategoryDto>>.SuccessResponse(
                categoryDtos,
                "Lấy danh sách danh mục thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting categories");
            return StatusCode(500, ApiResponseDto<IEnumerable<CategoryDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách danh mục",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get category by ID
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <returns>Category details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<CategoryDto>>> GetCategory(int id)
    {
        try
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            
            if (category == null)
            {
                return NotFound(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Không tìm thấy danh mục",
                    new List<string> { $"Danh mục với ID {id} không tồn tại" }
                ));
            }

            var categoryDto = new CategoryDto
            {
                CategoryId = category.CategoryId,
                ScopeId = category.ScopeId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                Icon = category.Icon,
                DisplayOrder = category.DisplayOrder,
                IsActive = category.IsActive,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt
            };

            return Ok(ApiResponseDto<CategoryDto>.SuccessResponse(
                categoryDto,
                "Lấy thông tin danh mục thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting category {CategoryId}", id);
            return StatusCode(500, ApiResponseDto<CategoryDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin danh mục",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Create a new category
    /// </summary>
    /// <param name="createDto">Category creation data</param>
    /// <returns>Created category</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<CategoryDto>>> CreateCategory([FromBody] CreateCategoryDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            // Check if scope exists
            var scopeExists = await _scopeRepository.ExistsAsync(s => s.ScopeId == createDto.ScopeId);
            if (!scopeExists)
            {
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Phạm vi không tồn tại",
                    new List<string> { $"Phạm vi với ID {createDto.ScopeId} không tồn tại" }
                ));
            }

            // Check if category name already exists in the same scope
            var existingCategory = await _categoryRepository.FirstOrDefaultAsync(
                c => c.CategoryName == createDto.CategoryName && c.ScopeId == createDto.ScopeId
            );

            if (existingCategory != null)
            {
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Danh mục đã tồn tại",
                    new List<string> { $"Danh mục '{createDto.CategoryName}' đã tồn tại trong phạm vi này" }
                ));
            }

            var category = new Category
            {
                CategoryName = createDto.CategoryName,
                ScopeId = createDto.ScopeId,
                Description = createDto.Description,
                Icon = createDto.Icon,
                DisplayOrder = createDto.DisplayOrder,
                IsActive = createDto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdCategory = await _categoryRepository.AddAsync(category);

            var categoryDto = new CategoryDto
            {
                CategoryId = createdCategory.CategoryId,
                ScopeId = createdCategory.ScopeId,
                CategoryName = createdCategory.CategoryName,
                Description = createdCategory.Description,
                Icon = createdCategory.Icon,
                DisplayOrder = createdCategory.DisplayOrder,
                IsActive = createdCategory.IsActive,
                CreatedAt = createdCategory.CreatedAt,
                UpdatedAt = createdCategory.UpdatedAt
            };

            return CreatedAtAction(
                nameof(GetCategory),
                new { id = categoryDto.CategoryId },
                ApiResponseDto<CategoryDto>.SuccessResponse(
                    categoryDto,
                    "Tạo danh mục thành công"
                )
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating category");
            return StatusCode(500, ApiResponseDto<CategoryDto>.ErrorResponse(
                "Đã xảy ra lỗi khi tạo danh mục",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Update an existing category
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <param name="updateDto">Category update data</param>
    /// <returns>Updated category</returns>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<CategoryDto>>> UpdateCategory(int id, [FromBody] UpdateCategoryDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            var category = await _categoryRepository.GetByIdAsync(id);
            
            if (category == null)
            {
                return NotFound(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Không tìm thấy danh mục",
                    new List<string> { $"Danh mục với ID {id} không tồn tại" }
                ));
            }

            // Check if scope exists
            var scopeExists = await _scopeRepository.ExistsAsync(s => s.ScopeId == updateDto.ScopeId);
            if (!scopeExists)
            {
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Phạm vi không tồn tại",
                    new List<string> { $"Phạm vi với ID {updateDto.ScopeId} không tồn tại" }
                ));
            }

            // Check if category name already exists in the same scope (excluding current category)
            var existingCategory = await _categoryRepository.FirstOrDefaultAsync(
                c => c.CategoryName == updateDto.CategoryName && 
                     c.ScopeId == updateDto.ScopeId && 
                     c.CategoryId != id
            );

            if (existingCategory != null)
            {
                return BadRequest(ApiResponseDto<CategoryDto>.ErrorResponse(
                    "Danh mục đã tồn tại",
                    new List<string> { $"Danh mục '{updateDto.CategoryName}' đã tồn tại trong phạm vi này" }
                ));
            }

            category.CategoryName = updateDto.CategoryName;
            category.ScopeId = updateDto.ScopeId;
            category.Description = updateDto.Description;
            category.Icon = updateDto.Icon;
            category.DisplayOrder = updateDto.DisplayOrder;
            category.IsActive = updateDto.IsActive;
            category.UpdatedAt = DateTime.UtcNow;

            await _categoryRepository.UpdateAsync(category);

            var categoryDto = new CategoryDto
            {
                CategoryId = category.CategoryId,
                ScopeId = category.ScopeId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                Icon = category.Icon,
                DisplayOrder = category.DisplayOrder,
                IsActive = category.IsActive,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt
            };

            return Ok(ApiResponseDto<CategoryDto>.SuccessResponse(
                categoryDto,
                "Cập nhật danh mục thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating category {CategoryId}", id);
            return StatusCode(500, ApiResponseDto<CategoryDto>.ErrorResponse(
                "Đã xảy ra lỗi khi cập nhật danh mục",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Delete a category
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteCategory(int id)
    {
        try
        {
            var category = await _categoryRepository.GetByIdWithIncludesAsync(id, c => c.EmissionSources);
            
            if (category == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy danh mục",
                    new List<string> { $"Danh mục với ID {id} không tồn tại" }
                ));
            }

            // Check if category has associated emission sources
            if (category.EmissionSources.Any())
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(
                    "Không thể xóa danh mục",
                    new List<string> { "Danh mục này đang được sử dụng bởi các nguồn phát thải. Vui lòng xóa các nguồn phát thải trước." }
                ));
            }

            await _categoryRepository.DeleteAsync(category);

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null,
                "Xóa danh mục thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting category {CategoryId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa danh mục",
                new List<string> { ex.Message }
            ));
        }
    }
}
