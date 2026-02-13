using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ScopesController : ControllerBase
{
    private readonly IRepository<Scope> _scopeRepository;
    private readonly ILogger<ScopesController> _logger;

    public ScopesController(
        IRepository<Scope> scopeRepository,
        ILogger<ScopesController> logger)
    {
        _scopeRepository = scopeRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all scopes (3 phạm vi)
    /// </summary>
    /// <returns>List of all scopes</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<ScopeDto>>>> GetScopes()
    {
        try
        {
            var scopes = await _scopeRepository.GetAllAsync();
            
            var scopeDtos = scopes
                .OrderBy(s => s.DisplayOrder)
                .Select(s => new ScopeDto
                {
                    ScopeId = s.ScopeId,
                    ScopeName = s.ScopeName,
                    Description = s.Description,
                    Icon = s.Icon,
                    DisplayOrder = s.DisplayOrder,
                    CreatedAt = s.CreatedAt
                })
                .ToList();

            return Ok(ApiResponseDto<IEnumerable<ScopeDto>>.SuccessResponse(
                scopeDtos,
                "Lấy danh sách phạm vi thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting scopes");
            return StatusCode(500, ApiResponseDto<IEnumerable<ScopeDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách phạm vi",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get categories by scope ID
    /// </summary>
    /// <param name="id">Scope ID</param>
    /// <returns>List of categories for the specified scope</returns>
    [HttpGet("{id}/categories")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<CategoryDto>>>> GetCategoriesByScope(int id)
    {
        try
        {
            // Check if scope exists
            var scope = await _scopeRepository.GetByIdWithIncludesAsync(id, s => s.Categories);
            
            if (scope == null)
            {
                return NotFound(ApiResponseDto<IEnumerable<CategoryDto>>.ErrorResponse(
                    "Không tìm thấy phạm vi",
                    new List<string> { $"Phạm vi với ID {id} không tồn tại" }
                ));
            }

            var categoryDtos = scope.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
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
                $"Lấy danh sách danh mục của phạm vi {scope.ScopeName} thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting categories for scope {ScopeId}", id);
            return StatusCode(500, ApiResponseDto<IEnumerable<CategoryDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách danh mục",
                new List<string> { ex.Message }
            ));
        }
    }
}
