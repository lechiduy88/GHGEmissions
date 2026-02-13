using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportRepository _reportRepository;
    private readonly IExcelReportService _excelReportService;
    private readonly IPdfReportService _pdfReportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportRepository reportRepository,
        IExcelReportService excelReportService,
        IPdfReportService pdfReportService,
        ILogger<ReportsController> logger)
    {
        _reportRepository = reportRepository;
        _excelReportService = excelReportService;
        _pdfReportService = pdfReportService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new report
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<ReportDto>>> CreateReport(
        [FromBody] CreateReportDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Generate the report file based on format
            string filePath;
            if (dto.Format.ToLower() == "excel")
            {
                filePath = await _excelReportService.GenerateReportAsync(dto.Period, dto.Scope, cancellationToken);
            }
            else if (dto.Format.ToLower() == "pdf")
            {
                filePath = await _pdfReportService.GenerateReportAsync(dto.Period, dto.Scope, cancellationToken);
            }
            else
            {
                return BadRequest(new ApiResponseDto<ReportDto>
                {
                    Success = false,
                    Message = "Unsupported format. Supported formats: 'excel', 'pdf'."
                });
            }

            // Save report metadata to database
            var report = new Report
            {
                Title = dto.Title,
                Period = dto.Period,
                Scope = dto.Scope,
                GeneratedBy = userId,
                FilePath = filePath,
                Format = dto.Format,
                CreatedAt = DateTime.UtcNow
            };

            await _reportRepository.AddAsync(report, cancellationToken);

            var reportDto = new ReportDto
            {
                ReportId = report.ReportId,
                Title = report.Title,
                Period = report.Period,
                Scope = report.Scope,
                GeneratedBy = report.GeneratedBy,
                FilePath = report.FilePath,
                Format = report.Format,
                CreatedAt = report.CreatedAt
            };

            _logger.LogInformation("Report {ReportId} created by user {UserId}", report.ReportId, userId);

            return Ok(new ApiResponseDto<ReportDto>
            {
                Success = true,
                Message = "Report created successfully",
                Data = reportDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating report");
            return StatusCode(500, new ApiResponseDto<ReportDto>
            {
                Success = false,
                Message = "An error occurred while creating the report"
            });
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

            var reportDtos = reports.Select(r => new ReportDto
            {
                ReportId = r.ReportId,
                Title = r.Title,
                Period = r.Period,
                Scope = r.Scope,
                GeneratedBy = r.GeneratedBy,
                GeneratorName = r.Generator?.UserName ?? "Unknown",
                FilePath = r.FilePath,
                Format = r.Format,
                CreatedAt = r.CreatedAt
            }).ToList();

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

            var reportDto = new ReportDto
            {
                ReportId = report.ReportId,
                Title = report.Title,
                Period = report.Period,
                Scope = report.Scope,
                GeneratedBy = report.GeneratedBy,
                GeneratorName = report.Generator?.UserName ?? "Unknown",
                FilePath = report.FilePath,
                Format = report.Format,
                CreatedAt = report.CreatedAt
            };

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
                return NotFound(new { message = "Report not found" });
            }

            if (!System.IO.File.Exists(report.FilePath))
            {
                return NotFound(new { message = "Report file not found" });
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
            return StatusCode(500, new { message = "An error occurred while downloading the report" });
        }
    }
}
