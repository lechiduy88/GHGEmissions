using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.API.Controllers;

/// <summary>
/// Test controller to demonstrate JWT token validation
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TestAuthController : ControllerBase
{
    private readonly ILogger<TestAuthController> _logger;

    public TestAuthController(ILogger<TestAuthController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Public endpoint - no authentication required
    /// </summary>
    [HttpGet("public")]
    public ActionResult<ApiResponseDto<object>> PublicEndpoint()
    {
        return Ok(ApiResponseDto<object>.SuccessResponse(
            new { message = "This is a public endpoint" },
            "Public access successful"
        ));
    }

    /// <summary>
    /// Protected endpoint - requires valid JWT token
    /// </summary>
    [HttpGet("protected")]
    [Authorize]
    public ActionResult<ApiResponseDto<object>> ProtectedEndpoint()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

        return Ok(ApiResponseDto<object>.SuccessResponse(
            new 
            { 
                message = "This is a protected endpoint",
                userId = userId,
                userName = userName,
                role = userRole
            },
            "Protected access successful"
        ));
    }

    /// <summary>
    /// Admin-only endpoint - requires valid JWT token with Admin role
    /// </summary>
    [HttpGet("admin")]
    [Authorize(Roles = "Quản trị viên")]
    public ActionResult<ApiResponseDto<object>> AdminOnlyEndpoint()
    {
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;

        return Ok(ApiResponseDto<object>.SuccessResponse(
            new 
            { 
                message = "This is an admin-only endpoint",
                userName = userName
            },
            "Admin access successful"
        ));
    }

    /// <summary>
    /// Data entry or verifier endpoint - requires specific roles
    /// </summary>
    [HttpGet("data-entry-or-verifier")]
    [Authorize(Roles = "Nhập liệu viên,Kiểm định viên")]
    public ActionResult<ApiResponseDto<object>> DataEntryOrVerifierEndpoint()
    {
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

        return Ok(ApiResponseDto<object>.SuccessResponse(
            new 
            { 
                message = "This endpoint is for data entry or verifier roles",
                userName = userName,
                role = userRole
            },
            "Role-based access successful"
        ));
    }
}
