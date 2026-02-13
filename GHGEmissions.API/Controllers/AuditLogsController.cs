using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.Constants;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

/// <summary>
/// Controller for managing audit logs
/// Provides endpoints to view audit trail of all system operations
/// </summary>
[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = RoleConstants.Administrator)]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(
        IAuditLogRepository auditLogRepository,
        ILogger<AuditLogsController> logger)
    {
        _auditLogRepository = auditLogRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get list of audit logs with optional filtering
    /// </summary>
    /// <param name="userId">Filter by user ID</param>
    /// <param name="action">Filter by action (CREATE, UPDATE, DELETE, VERIFY)</param>
    /// <param name="tableName">Filter by table name</param>
    /// <param name="recordId">Filter by record ID (requires tableName)</param>
    /// <param name="fromDate">Filter by start date</param>
    /// <param name="toDate">Filter by end date</param>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 50, max: 100)</param>
    /// <returns>Paginated list of audit logs</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<AuditLogDto>>>> GetAuditLogs(
        [FromQuery] int? userId = null,
        [FromQuery] string? action = null,
        [FromQuery] string? tableName = null,
        [FromQuery] int? recordId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            // Validate pagination parameters
            if (page < 1)
            {
                return BadRequest(ApiResponseDto<PagedResultDto<AuditLogDto>>.ErrorResponse(
                    "Tham số không hợp lệ",
                    new List<string> { "Số trang phải lớn hơn 0" }
                ));
            }

            if (pageSize < 1 || pageSize > 100)
            {
                return BadRequest(ApiResponseDto<PagedResultDto<AuditLogDto>>.ErrorResponse(
                    "Tham số không hợp lệ",
                    new List<string> { "Kích thước trang phải từ 1 đến 100" }
                ));
            }

            // Validate recordId requires tableName
            if (recordId.HasValue && string.IsNullOrEmpty(tableName))
            {
                return BadRequest(ApiResponseDto<PagedResultDto<AuditLogDto>>.ErrorResponse(
                    "Tham số không hợp lệ",
                    new List<string> { "Khi lọc theo recordId, phải cung cấp tableName" }
                ));
            }

            IEnumerable<Core.Entities.AuditLog> auditLogs;

            // Apply filters based on priority
            if (!string.IsNullOrEmpty(tableName) && recordId.HasValue)
            {
                // Most specific filter: table + record
                auditLogs = await _auditLogRepository.GetByRecordAsync(tableName, recordId.Value);
            }
            else if (fromDate.HasValue || toDate.HasValue)
            {
                // Date range filter
                var from = fromDate ?? DateTime.MinValue;
                var to = toDate ?? DateTime.MaxValue;
                auditLogs = await _auditLogRepository.GetByDateRangeAsync(from, to);
            }
            else if (userId.HasValue)
            {
                // User filter
                auditLogs = await _auditLogRepository.GetByUserAsync(userId.Value);
            }
            else if (!string.IsNullOrEmpty(action))
            {
                // Action filter
                auditLogs = await _auditLogRepository.GetByActionAsync(action);
            }
            else if (!string.IsNullOrEmpty(tableName))
            {
                // Table filter
                auditLogs = await _auditLogRepository.GetByTableAsync(tableName);
            }
            else
            {
                // No filter - get all
                auditLogs = await _auditLogRepository.GetAllAsync();
            }

            // Apply additional filters if needed (for combined filters)
            if (userId.HasValue && (fromDate.HasValue || toDate.HasValue || !string.IsNullOrEmpty(action) || !string.IsNullOrEmpty(tableName)))
            {
                auditLogs = auditLogs.Where(a => a.UserId == userId.Value);
            }

            if (!string.IsNullOrEmpty(action) && (fromDate.HasValue || toDate.HasValue || !string.IsNullOrEmpty(tableName)))
            {
                auditLogs = auditLogs.Where(a => a.Action == action);
            }

            if (!string.IsNullOrEmpty(tableName) && (fromDate.HasValue || toDate.HasValue))
            {
                auditLogs = auditLogs.Where(a => a.TableAffected == tableName);
            }

            if (fromDate.HasValue && !toDate.HasValue)
            {
                auditLogs = auditLogs.Where(a => a.Timestamp >= fromDate.Value);
            }

            if (toDate.HasValue && !fromDate.HasValue)
            {
                auditLogs = auditLogs.Where(a => a.Timestamp <= toDate.Value);
            }

            // Get total count before pagination
            var totalCount = auditLogs.Count();

            // Apply pagination
            var pagedLogs = auditLogs
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Map to DTOs
            var auditLogDtos = pagedLogs.Select(log => new AuditLogDto
            {
                LogId = log.LogId,
                UserId = log.UserId,
                UserName = log.User?.UserName ?? string.Empty,
                Action = log.Action,
                TableAffected = log.TableAffected,
                RecordId = log.RecordId,
                ChangesBefore = log.ChangesBefore,
                ChangesAfter = log.ChangesAfter,
                Timestamp = log.Timestamp
            }).ToList();

            var pagedResult = new PagedResultDto<AuditLogDto>
            {
                Items = auditLogDtos,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };

            _logger.LogInformation(
                "Retrieved {Count} audit logs (page {Page}/{TotalPages}) with filters: userId={UserId}, action={Action}, table={Table}, recordId={RecordId}, from={From}, to={To}",
                auditLogDtos.Count,
                page,
                pagedResult.TotalPages,
                userId,
                action,
                tableName,
                recordId,
                fromDate,
                toDate
            );

            return Ok(ApiResponseDto<PagedResultDto<AuditLogDto>>.SuccessResponse(
                pagedResult,
                $"Lấy danh sách nhật ký kiểm toán thành công ({totalCount} bản ghi)"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving audit logs");
            return StatusCode(500, ApiResponseDto<PagedResultDto<AuditLogDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách nhật ký kiểm toán",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get audit logs for a specific activity
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <returns>List of audit logs for the activity</returns>
    [HttpGet("activity/{id}")]
    public async Task<ActionResult<ApiResponseDto<List<AuditLogDto>>>> GetActivityAuditLogs(int id)
    {
        try
        {
            // Get audit logs for the Activities table with the specific record ID
            var auditLogs = await _auditLogRepository.GetByRecordAsync("Activities", id);

            // Map to DTOs
            var auditLogDtos = auditLogs.Select(log => new AuditLogDto
            {
                LogId = log.LogId,
                UserId = log.UserId,
                UserName = log.User?.UserName ?? string.Empty,
                Action = log.Action,
                TableAffected = log.TableAffected,
                RecordId = log.RecordId,
                ChangesBefore = log.ChangesBefore,
                ChangesAfter = log.ChangesAfter,
                Timestamp = log.Timestamp
            }).ToList();

            _logger.LogInformation(
                "Retrieved {Count} audit logs for activity {ActivityId}",
                auditLogDtos.Count,
                id
            );

            return Ok(ApiResponseDto<List<AuditLogDto>>.SuccessResponse(
                auditLogDtos,
                $"Lấy nhật ký kiểm toán cho hoạt động thành công ({auditLogDtos.Count} bản ghi)"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving audit logs for activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<List<AuditLogDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy nhật ký kiểm toán cho hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }
}
