using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using ClosedXML.Excel;

namespace GHGEmissions.API.Controllers;

/// <summary>
/// Extension methods for ActivitiesController - Bulk Import and Export
/// </summary>
public partial class ActivitiesController
{
    /// <summary>
    /// Export activities to Excel - FULL IMPLEMENTATION
    /// </summary>
    /// <summary>
    /// Export activities to Excel - TEMPORARILY DISABLED FOR SCHEMA MIGRATION
    /// TODO: Update to use new schema (Activities with CO2eq, EmissionSource, EmissionCategory)
    /// </summary>
    [HttpGet("export-full")]
    public async Task<IActionResult> ExportActivitiesFull([FromQuery] ActivityFilterDto filter)
    {
        await Task.CompletedTask;
        return StatusCode(501, ApiResponseDto<object>.ErrorResponse(
            "Chức năng tạm thời không khả dụng",
            new List<string> { "Đang cập nhật để phù hợp với cấu trúc database mới" }
        ));
    }

    /// <summary>
    /// Bulk import activities from Excel/CSV - TEMPORARILY DISABLED FOR SCHEMA MIGRATION
    /// TODO: Update to use new schema (Activities with CO2eq, EmissionSource, EmissionCategory)
    /// </summary>
    [HttpPost("bulk-import")]
    [Authorize(Roles = "Admin,DataEntry")]
    public async Task<ActionResult<ApiResponseDto<BulkImportResultDto>>> BulkImportActivities(IFormFile file)
    {
        await Task.CompletedTask;
        return StatusCode(501, ApiResponseDto<BulkImportResultDto>.ErrorResponse(
            "Chức năng tạm thời không khả dụng",
            new List<string> { "Đang cập nhật để phù hợp với cấu trúc database mới" }
        ));
    }

}
