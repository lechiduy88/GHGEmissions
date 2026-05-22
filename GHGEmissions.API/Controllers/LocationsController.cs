using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Infrastructure.Data;
using Mapster;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class LocationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LocationsController> _logger;

    public LocationsController(
        ApplicationDbContext context,
        ILogger<LocationsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all locations
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<List<LocationDto>>>> GetLocations()
    {
        try
        {
            var locations = await _context.Locations
                .OrderBy(l => l.DisplayOrder)
                .ThenBy(l => l.LocationName)
                .ToListAsync();

            var locationDtos = locations.Adapt<List<LocationDto>>();

            return Ok(ApiResponseDto<List<LocationDto>>.SuccessResponse(
                locationDtos,
                "Lấy danh sách địa điểm thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting locations");
            return StatusCode(500, ApiResponseDto<List<LocationDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách địa điểm",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get location by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<LocationDto>>> GetLocation(int id)
    {
        try
        {
            var location = await _context.Locations.FindAsync(id);

            if (location == null)
            {
                return NotFound(ApiResponseDto<LocationDto>.ErrorResponse(
                    "Không tìm thấy địa điểm",
                    new List<string> { $"Địa điểm với ID {id} không tồn tại" }
                ));
            }

            var locationDto = location.Adapt<LocationDto>();

            return Ok(ApiResponseDto<LocationDto>.SuccessResponse(
                locationDto,
                "Lấy thông tin địa điểm thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting location {LocationId}", id);
            return StatusCode(500, ApiResponseDto<LocationDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin địa điểm",
                new List<string> { ex.Message }
            ));
        }
    }
}
