using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GHGEmissions.Core.Constants;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/activities")]
public class VerificationsController : ControllerBase
{
    private readonly IActivityRepository _activityRepository;
    private readonly IVerificationRepository _verificationRepository;
    private readonly ILogger<VerificationsController> _logger;

    public VerificationsController(
        IActivityRepository activityRepository,
        IVerificationRepository verificationRepository,
        ILogger<VerificationsController> logger)
    {
        _activityRepository = activityRepository;
        _verificationRepository = verificationRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get list of verifications with optional filtering
    /// </summary>
    /// <param name="status">Filter by status (verified, rejected, pending)</param>
    /// <param name="verifierId">Filter by verifier user ID</param>
    /// <param name="activityId">Filter by activity ID</param>
    /// <returns>List of verifications</returns>
    [HttpGet("/api/verifications")]
    [Authorize(Roles = $"{RoleConstants.Verifier},{RoleConstants.Administrator}")]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>> GetVerifications(
        [FromQuery] string? status = null,
        [FromQuery] int? verifierId = null,
        [FromQuery] int? activityId = null)
    {
        try
        {
            IEnumerable<Verification> verifications;

            // Apply filters based on query parameters
            if (activityId.HasValue)
            {
                verifications = await _verificationRepository.GetByActivityAsync(activityId.Value);
            }
            else if (verifierId.HasValue)
            {
                verifications = await _verificationRepository.GetByVerifierAsync(verifierId.Value);
            }
            else if (!string.IsNullOrEmpty(status))
            {
                verifications = await _verificationRepository.GetByStatusAsync(status);
            }
            else
            {
                // Get all verifications
                verifications = await _verificationRepository.GetAllAsync();
            }

            // Map to DTOs
            var verificationDtos = verifications.Select(v => new VerificationDto
            {
                VerificationId = v.VerificationId,
                ActivityId = v.ActivityId,
                VerifiedBy = v.VerifiedBy,
                VerifierName = v.Verifier?.UserName ?? string.Empty,
                VerificationDate = v.VerificationDate,
                Status = v.Status,
                Notes = v.Notes
            }).ToList();

            _logger.LogInformation(
                "Retrieved {Count} verifications with filters: status={Status}, verifierId={VerifierId}, activityId={ActivityId}",
                verificationDtos.Count,
                status,
                verifierId,
                activityId
            );

            return Ok(ApiResponseDto<IEnumerable<VerificationDto>>.SuccessResponse(
                verificationDtos,
                $"Lấy danh sách kiểm định thành công ({verificationDtos.Count} bản ghi)"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving verifications");
            return StatusCode(500, ApiResponseDto<IEnumerable<VerificationDto>>.ErrorResponse(
                "Đã xảy ra lỗi khi lấy danh sách kiểm định",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Verify an activity
    /// Only users with "Kiểm định viên" (Verifier) role can verify
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <param name="verifyDto">Verification data with optional notes</param>
    /// <returns>Verification result</returns>
    [HttpPost("{id}/verify")]
    [Authorize(Roles = $"{RoleConstants.Verifier},{RoleConstants.Administrator}")]
    public async Task<ActionResult<ApiResponseDto<VerificationDto>>> VerifyActivity(
        int id,
        [FromBody] VerifyActivityDto verifyDto)
    {
        try
        {
            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Không thể xác định người dùng",
                    new List<string> { "Vui lòng đăng nhập lại" }
                ));
            }

            // Check if activity exists
            var activity = await _activityRepository.GetWithDetailsAsync(id);
            if (activity == null)
            {
                return NotFound(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {id} không tồn tại" }
                ));
            }

            // Check if activity is already verified
            var latestVerification = await _verificationRepository.GetLatestByActivityAsync(id);
            if (latestVerification?.Status == "verified")
            {
                return BadRequest(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Hoạt động đã được kiểm định",
                    new List<string> { "Hoạt động này đã được kiểm định trước đó" }
                ));
            }

            // Create verification record
            var verification = new Verification
            {
                ActivityId = id,
                VerifiedBy = userId,
                VerificationDate = DateTime.UtcNow,
                Status = "verified",
                Notes = verifyDto.Notes,
                CreatedAt = DateTime.UtcNow
            };

            var createdVerification = await _verificationRepository.AddAsync(verification);

            // Get verification with details for response
            var verificationWithDetails = await _verificationRepository.GetByIdAsync(createdVerification.VerificationId);
            if (verificationWithDetails == null)
            {
                return StatusCode(500, ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Lỗi khi tạo kiểm định",
                    new List<string> { "Không thể lấy thông tin kiểm định sau khi tạo" }
                ));
            }

            var verificationDto = new VerificationDto
            {
                VerificationId = verificationWithDetails.VerificationId,
                ActivityId = verificationWithDetails.ActivityId,
                VerifiedBy = verificationWithDetails.VerifiedBy,
                VerifierName = verificationWithDetails.Verifier?.UserName ?? string.Empty,
                VerificationDate = verificationWithDetails.VerificationDate,
                Status = verificationWithDetails.Status,
                Notes = verificationWithDetails.Notes
            };

            _logger.LogInformation(
                "Activity {ActivityId} verified by user {UserId}",
                id,
                userId
            );

            return Ok(ApiResponseDto<VerificationDto>.SuccessResponse(
                verificationDto,
                "Kiểm định hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while verifying activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<VerificationDto>.ErrorResponse(
                "Đã xảy ra lỗi khi kiểm định hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Reject an activity
    /// Only users with "Kiểm định viên" (Verifier) role can reject
    /// Rejection reason is mandatory
    /// </summary>
    /// <param name="id">Activity ID</param>
    /// <param name="rejectDto">Rejection data with mandatory reason</param>
    /// <returns>Verification result</returns>
    [HttpPost("{id}/reject")]
    [Authorize(Roles = $"{RoleConstants.Verifier},{RoleConstants.Administrator}")]
    public async Task<ActionResult<ApiResponseDto<VerificationDto>>> RejectActivity(
        int id,
        [FromBody] RejectActivityDto rejectDto)
    {
        try
        {
            // Validate model state
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Dữ liệu không hợp lệ",
                    errors
                ));
            }

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Không thể xác định người dùng",
                    new List<string> { "Vui lòng đăng nhập lại" }
                ));
            }

            // Check if activity exists
            var activity = await _activityRepository.GetWithDetailsAsync(id);
            if (activity == null)
            {
                return NotFound(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Không tìm thấy hoạt động",
                    new List<string> { $"Hoạt động với ID {id} không tồn tại" }
                ));
            }

            // Check if activity is already verified
            var latestVerification = await _verificationRepository.GetLatestByActivityAsync(id);
            if (latestVerification?.Status == "verified")
            {
                return BadRequest(ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Hoạt động đã được kiểm định",
                    new List<string> { "Không thể từ chối hoạt động đã được kiểm định" }
                ));
            }

            // Create rejection record
            var verification = new Verification
            {
                ActivityId = id,
                VerifiedBy = userId,
                VerificationDate = DateTime.UtcNow,
                Status = "rejected",
                Notes = rejectDto.Reason,
                CreatedAt = DateTime.UtcNow
            };

            var createdVerification = await _verificationRepository.AddAsync(verification);

            // Get verification with details for response
            var verificationWithDetails = await _verificationRepository.GetByIdAsync(createdVerification.VerificationId);
            if (verificationWithDetails == null)
            {
                return StatusCode(500, ApiResponseDto<VerificationDto>.ErrorResponse(
                    "Lỗi khi tạo từ chối",
                    new List<string> { "Không thể lấy thông tin từ chối sau khi tạo" }
                ));
            }

            var verificationDto = new VerificationDto
            {
                VerificationId = verificationWithDetails.VerificationId,
                ActivityId = verificationWithDetails.ActivityId,
                VerifiedBy = verificationWithDetails.VerifiedBy,
                VerifierName = verificationWithDetails.Verifier?.UserName ?? string.Empty,
                VerificationDate = verificationWithDetails.VerificationDate,
                Status = verificationWithDetails.Status,
                Notes = verificationWithDetails.Notes
            };

            _logger.LogInformation(
                "Activity {ActivityId} rejected by user {UserId} with reason: {Reason}",
                id,
                userId,
                rejectDto.Reason
            );

            return Ok(ApiResponseDto<VerificationDto>.SuccessResponse(
                verificationDto,
                "Từ chối hoạt động thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while rejecting activity {ActivityId}", id);
            return StatusCode(500, ApiResponseDto<VerificationDto>.ErrorResponse(
                "Đã xảy ra lỗi khi từ chối hoạt động",
                new List<string> { ex.Message }
            ));
        }
    }
}

