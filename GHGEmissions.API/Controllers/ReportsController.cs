using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;
using Mapster;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public partial class ReportsController : ControllerBase
{
    private readonly IReportRepository _reportRepository;
    private readonly IActivityRepository _activityRepository;
    private readonly IEmissionCategoryRepository _categoryRepository;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportRepository reportRepository,
        IActivityRepository activityRepository,
        IEmissionCategoryRepository categoryRepository,
        ApplicationDbContext context,
        ILogger<ReportsController> logger)
    {
        _reportRepository = reportRepository;
        _activityRepository = activityRepository;
        _categoryRepository = categoryRepository;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Create a new report (placeholder - report generation services removed)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<ReportDto>>> CreateReport(
        [FromBody] CreateReportDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            await Task.CompletedTask;
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // TODO: Implement report generation when services are available
            return BadRequest(ApiResponseDto<ReportDto>.ErrorResponse(
                "Report generation temporarily unavailable",
                new List<string> { "Report generation services are being updated" }
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating report");
            return StatusCode(500, ApiResponseDto<ReportDto>.ErrorResponse(
                "An error occurred while creating the report",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get all reports
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<ReportDto>>>> GetReports(
        CancellationToken cancellationToken)
    {
        try
        {
            var reports = await _reportRepository.GetAllAsync(cancellationToken);

            var reportDtos = reports.Adapt<List<ReportDto>>();

            return Ok(new ApiResponseDto<IEnumerable<ReportDto>>
            {
                Success = true,
                Data = reportDtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving reports");
            return StatusCode(500, new ApiResponseDto<IEnumerable<ReportDto>>
            {
                Success = false,
                Message = "An error occurred while retrieving reports"
            });
        }
    }

    /// <summary>
    /// Get report by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<ReportDto>>> GetReport(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _reportRepository.GetByIdAsync(id, cancellationToken);

            if (report == null)
            {
                return NotFound(new ApiResponseDto<ReportDto>
                {
                    Success = false,
                    Message = "Report not found"
                });
            }

            var reportDto = report.Adapt<ReportDto>();

            return Ok(new ApiResponseDto<ReportDto>
            {
                Success = true,
                Data = reportDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving report {ReportId}", id);
            return StatusCode(500, new ApiResponseDto<ReportDto>
            {
                Success = false,
                Message = "An error occurred while retrieving the report"
            });
        }
    }

    /// <summary>
    /// Download report file
    /// </summary>
    [HttpGet("{id}/download")]
    public async Task<IActionResult> DownloadReport(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _reportRepository.GetByIdAsync(id, cancellationToken);

            if (report == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy báo cáo",
                    new List<string> { "Report not found" }
                ));
            }

            if (!System.IO.File.Exists(report.FilePath))
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy file báo cáo trên hệ thống",
                    new List<string> { "Report file not found" }
                ));
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(report.FilePath, cancellationToken);
            var fileName = Path.GetFileName(report.FilePath);

            var contentType = report.Format.ToLower() switch
            {
                "excel" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "pdf" => "application/pdf",
                _ => "application/octet-stream"
            };

            return File(fileBytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading report {ReportId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi tải xuống báo cáo",
                new List<string> { ex.Message }
            ));
        }
    }
}
