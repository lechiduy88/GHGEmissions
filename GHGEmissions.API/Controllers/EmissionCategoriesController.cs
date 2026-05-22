using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Infrastructure.Data;
using Mapster;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmissionCategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EmissionCategoriesController> _logger;
    private const string CategoriesCacheKey = "EmissionCategories_All";

    public EmissionCategoriesController(
        ApplicationDbContext context,
        IMemoryCache cache,
        ILogger<EmissionCategoriesController> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// Get all emission categories
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<List<EmissionCategoryDto>>>> GetCategories()
    {
        try
        {
            if (!_cache.TryGetValue(CategoriesCacheKey, out List<EmissionCategoryDto>? categoryDtos))
            {
                var categories = await _context.EmissionCategories
                    .Where(ec => !ec.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                    .OrderBy(ec => ec.ScopeName)
                    .ThenBy(ec => ec.CategoryName)
                    .ToListAsync();

                categoryDtos = categories.Adapt<List<EmissionCategoryDto>>();

                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(30))
                    .SetSlidingExpiration(TimeSpan.FromMinutes(10));

                _cache.Set(CategoriesCacheKey, categoryDtos, cacheEntryOptions);
            }

            return Ok(ApiResponseDto<List<EmissionCategoryDto>>.SuccessResponse(
                categoryDtos!,
                "Lấy danh sách danh mục phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission categories");
            return StatusCode(500, ApiResponseDto<List<EmissionCategoryDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách danh mục phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emission category by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<EmissionCategoryDto>>> GetCategory(int id)
    {
        try
        {
            if (_cache.TryGetValue(CategoriesCacheKey, out List<EmissionCategoryDto>? categoryDtos))
            {
                var cachedCategory = categoryDtos!.FirstOrDefault(c => c.CategoryId == id);
                if (cachedCategory != null)
                {
                    return Ok(ApiResponseDto<EmissionCategoryDto>.SuccessResponse(
                        cachedCategory,
                        "Lấy thông tin danh mục phát thải thành công"
                    ));
                }
            }

            var category = await _context.EmissionCategories.FindAsync(id);

            if (category == null)
            {
                return NotFound(ApiResponseDto<EmissionCategoryDto>.ErrorResponse(
                    "Không tìm thấy danh mục phát thải",
                    new List<string> { $"Danh mục với ID {id} không tồn tại" }
                ));
            }

            var categoryDto = category.Adapt<EmissionCategoryDto>();

            return Ok(ApiResponseDto<EmissionCategoryDto>.SuccessResponse(
                categoryDto,
                "Lấy thông tin danh mục phát thải thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission category {CategoryId}", id);
            return StatusCode(500, ApiResponseDto<EmissionCategoryDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin danh mục phát thải",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get emission categories by scope
    /// </summary>
    [HttpGet("scope/{scopeName}")]
    public async Task<ActionResult<ApiResponseDto<List<EmissionCategoryDto>>>> GetCategoriesByScope(string scopeName)
    {
        try
        {
            if (!_cache.TryGetValue(CategoriesCacheKey, out List<EmissionCategoryDto>? categoryDtos))
            {
                var categories = await _context.EmissionCategories
                    .Where(ec => !ec.CategoryName.Contains("[GHG-1-02A]")) // Exclude GHG-1-02A
                    .OrderBy(ec => ec.ScopeName)
                    .ThenBy(ec => ec.CategoryName)
                    .ToListAsync();

                categoryDtos = categories.Adapt<List<EmissionCategoryDto>>();

                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(30))
                    .SetSlidingExpiration(TimeSpan.FromMinutes(10));

                _cache.Set(CategoriesCacheKey, categoryDtos, cacheEntryOptions);
            }

            var filteredDtos = categoryDtos!
                .Where(ec => ec.ScopeName == scopeName)
                .OrderBy(ec => ec.CategoryName)
                .ToList();

            return Ok(ApiResponseDto<List<EmissionCategoryDto>>.SuccessResponse(
                filteredDtos,
                $"Lấy danh sách danh mục phát thải cho {scopeName} thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting emission categories for scope {ScopeName}", scopeName);
            return StatusCode(500, ApiResponseDto<List<EmissionCategoryDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách danh mục phát thải",
                new List<string> { ex.Message }
            ));
        }
    }
}
