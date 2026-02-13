using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Authorize]
public class AttachmentsController : ControllerBase
{
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly IActivityRepository _activityRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<AttachmentsController> _logger;

    public AttachmentsController(
        IAttachmentRepository attachmentRepository,
        IActivityRepository activityRepository,
        IFileStorageService fileStorageService,
        ILogger<AttachmentsController> logger)
    {
        _attachmentRepository = attachmentRepository;
        _activityRepository = activityRepository;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Upload file attachment for an activity
    /// </summary>
    /// <param name="activityId">Activity ID</param>
    /// <param name="dto">Upload attachment DTO containing the file</param>
    /// <returns>Created attachment details</returns>
    [HttpPost]
    [Route("api/activities/{activityId}/attachments")]
    [Authorize(Roles = "Admin,DataEntry")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    public async Task<ActionResult<ApiResponseDto<AttachmentDto>>> UploadAttachment(
        int activityId,
        [FromForm] UploadAttachmentDto dto)
    {
        try
        {
            // FluentValidation will automatically validate the DTO
            // No need for manual validation here

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(ApiResponseDto<AttachmentDto>.ErrorResponse(
                    "Không thể xác định người dùng",
                    new List<string> { "Vui lòng đăng nhập lại" }
                ));
            }

            // Validate activity exists
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null)
            {
                return NotFound(ApiResponseDto<AttachmentDto>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {activityId} không tồn tại" }
                ));
            }

            // Save file to storage
            var filePath = await _fileStorageService.SaveFileAsync(dto.File, activityId);

            // Create attachment record
            var attachment = new Attachment
            {
                ActivityId = activityId,
                FilePath = filePath,
                FileName = dto.File.FileName,
                FileSize = dto.File.Length,
                FileType = Path.GetExtension(dto.File.FileName),
                UploadedBy = userId,
                UploadedAt = DateTime.UtcNow
            };

            var createdAttachment = await _attachmentRepository.AddAsync(attachment);

            // Get attachment with uploader details
            var attachmentWithDetails = await _attachmentRepository.GetByIdAsync(createdAttachment.AttachmentId);

            var attachmentDto = new AttachmentDto
            {
                AttachmentId = createdAttachment.AttachmentId,
                ActivityId = createdAttachment.ActivityId,
                FileName = createdAttachment.FileName,
                FileSize = createdAttachment.FileSize,
                FileType = createdAttachment.FileType,
                UploadedBy = createdAttachment.UploadedBy,
                UploadedByName = attachmentWithDetails?.Uploader?.UserName ?? string.Empty,
                UploadedAt = createdAttachment.UploadedAt
            };

            _logger.LogInformation(
                "File uploaded successfully: {FileName} for Activity {ActivityId} by User {UserId}",
                dto.File.FileName,
                activityId,
                userId
            );

            return CreatedAtAction(
                nameof(GetAttachment),
                new { activityId, id = attachmentDto.AttachmentId },
                ApiResponseDto<AttachmentDto>.SuccessResponse(
                    attachmentDto,
                    "Tải lên file thành công"
                )
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while uploading attachment for activity {ActivityId}", activityId);
            return StatusCode(500, ApiResponseDto<AttachmentDto>.ErrorResponse(
                "Đã xảy ra lỗi khi tải lên file",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get all attachments for an activity
    /// </summary>
    /// <param name="activityId">Activity ID</param>
    /// <returns>List of attachments with uploader information</returns>
    [HttpGet]
    [Route("api/activities/{activityId}/attachments")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<AttachmentDto>>>> GetAttachments(int activityId)
    {
        try
        {
            // Validate activity exists
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null)
            {
                return NotFound(ApiResponseDto<IEnumerable<AttachmentDto>>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {activityId} không tồn tại" }
                ));
            }

            // Get all attachments for the activity
            var attachments = await _attachmentRepository.GetByActivityAsync(activityId);

            var attachmentDtos = attachments.Select(a => new AttachmentDto
            {
                AttachmentId = a.AttachmentId,
                ActivityId = a.ActivityId,
                FileName = a.FileName,
                FileSize = a.FileSize,
                FileType = a.FileType,
                UploadedBy = a.UploadedBy,
                UploadedByName = a.Uploader?.UserName ?? string.Empty,
                UploadedAt = a.UploadedAt
            }).ToList();

            _logger.LogInformation(
                "Retrieved {Count} attachments for Activity {ActivityId}",
                attachmentDtos.Count,
                activityId
            );

            return Ok(ApiResponseDto<IEnumerable<AttachmentDto>>.SuccessResponse(
                attachmentDtos,
                $"Lấy danh sách file đính kèm thành công ({attachmentDtos.Count} file)"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting attachments for activity {ActivityId}", activityId);
            return StatusCode(500, ApiResponseDto<IEnumerable<AttachmentDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách file đính kèm",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Get attachment by ID (placeholder for CreatedAtAction)
    /// </summary>
    [HttpGet]
    [Route("api/activities/{activityId}/attachments/{id}")]
    public async Task<ActionResult<ApiResponseDto<AttachmentDto>>> GetAttachment(int activityId, int id)
    {
        try
        {
            var attachment = await _attachmentRepository.GetByIdAsync(id);

            if (attachment == null || attachment.ActivityId != activityId)
            {
                return NotFound(ApiResponseDto<AttachmentDto>.ErrorResponse(
                    "Không tìm thấy file đính kèm",
                    new List<string> { $"File đính kèm với ID {id} không tồn tại" }
                ));
            }

            var attachmentDto = new AttachmentDto
            {
                AttachmentId = attachment.AttachmentId,
                ActivityId = attachment.ActivityId,
                FileName = attachment.FileName,
                FileSize = attachment.FileSize,
                FileType = attachment.FileType,
                UploadedBy = attachment.UploadedBy,
                UploadedByName = attachment.Uploader?.UserName ?? string.Empty,
                UploadedAt = attachment.UploadedAt
            };

            return Ok(ApiResponseDto<AttachmentDto>.SuccessResponse(
                attachmentDto,
                "Lấy thông tin file đính kèm thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting attachment {AttachmentId}", id);
            return StatusCode(500, ApiResponseDto<AttachmentDto>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy thông tin file đính kèm",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Download attachment file by ID
    /// </summary>
    /// <param name="id">Attachment ID</param>
    /// <returns>File stream for download</returns>
    [HttpGet]
    [Route("api/attachments/{id}")]
    public async Task<IActionResult> DownloadAttachment(int id)
    {
        try
        {
            // Get attachment record
            var attachment = await _attachmentRepository.GetByIdAsync(id);

            if (attachment == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy file đính kèm",
                    new List<string> { $"File đính kèm với ID {id} không tồn tại" }
                ));
            }

            // Get file stream from storage
            var (stream, contentType) = await _fileStorageService.GetFileAsync(attachment.FilePath);

            if (stream == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy file",
                    new List<string> { "File không tồn tại trong hệ thống lưu trữ" }
                ));
            }

            _logger.LogInformation(
                "File downloaded: {FileName} (ID: {AttachmentId}) by User {UserId}",
                attachment.FileName,
                id,
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "Anonymous"
            );

            // Return file with proper headers for download
            return File(stream, contentType, attachment.FileName);
        }
        catch (FileNotFoundException ex)
        {
            _logger.LogWarning(ex, "File not found for attachment {AttachmentId}", id);
            return NotFound(ApiResponseDto<object>.ErrorResponse(
                "Không tìm thấy file",
                new List<string> { "File không tồn tại trong hệ thống lưu trữ" }
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while downloading attachment {AttachmentId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi tải xuống file",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Delete attachment by ID
    /// </summary>
    /// <param name="id">Attachment ID</param>
    /// <returns>Success response if deleted</returns>
    [HttpDelete]
    [Route("api/attachments/{id}")]
    [Authorize(Roles = "Admin,DataEntry")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteAttachment(int id)
    {
        try
        {
            // Get attachment record
            var attachment = await _attachmentRepository.GetByIdAsync(id);

            if (attachment == null)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(
                    "Không tìm thấy file đính kèm",
                    new List<string> { $"File đính kèm với ID {id} không tồn tại" }
                ));
            }

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(ApiResponseDto<object>.ErrorResponse(
                    "Không thể xác định người dùng",
                    new List<string> { "Vui lòng đăng nhập lại" }
                ));
            }

            // Store file info for logging
            var fileName = attachment.FileName;
            var filePath = attachment.FilePath;
            var activityId = attachment.ActivityId;

            // Delete physical file from storage
            try
            {
                await _fileStorageService.DeleteFileAsync(filePath);
            }
            catch (FileNotFoundException)
            {
                // Log warning but continue with database deletion
                _logger.LogWarning(
                    "Physical file not found for attachment {AttachmentId}, continuing with database deletion",
                    id
                );
            }

            // Delete database record
            await _attachmentRepository.DeleteAsync(attachment);

            _logger.LogInformation(
                "Attachment deleted: {FileName} (ID: {AttachmentId}) for Activity {ActivityId} by User {UserId}",
                fileName,
                id,
                activityId,
                userId
            );

            return Ok(ApiResponseDto<object>.SuccessResponse(
                null,
                "Xóa file đính kèm thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting attachment {AttachmentId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa file đính kèm",
                new List<string> { ex.Message }
            ));
        }
    }
}
