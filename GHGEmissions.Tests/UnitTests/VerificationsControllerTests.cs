using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class VerificationsControllerTests
{
    private readonly Mock<IActivityRepository> _mockActivityRepository;
    private readonly Mock<IVerificationRepository> _mockVerificationRepository;
    private readonly Mock<ILogger<VerificationsController>> _mockLogger;
    private readonly VerificationsController _controller;

    public VerificationsControllerTests()
    {
        _mockActivityRepository = new Mock<IActivityRepository>();
        _mockVerificationRepository = new Mock<IVerificationRepository>();
        _mockLogger = new Mock<ILogger<VerificationsController>>();

        _controller = new VerificationsController(
            _mockActivityRepository.Object,
            _mockVerificationRepository.Object,
            _mockLogger.Object
        );

        // Setup user context
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "test@example.com"),
            new Claim(ClaimTypes.Role, "Kiểm định viên")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };
    }

    [Fact]
    public async Task VerifyActivity_WithValidData_ReturnsOkResult()
    {
        // Arrange
        var activityId = 1;
        var verifyDto = new VerifyActivityDto
        {
            Notes = "Dữ liệu chính xác"
        };

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        var verification = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow,
            Status = "verified",
            Notes = verifyDto.Notes,
            Verifier = new User { Id = 1, UserName = "verifier@example.com" }
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync((Verification?)null);

        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .ReturnsAsync(verification);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(verification.VerificationId, default))
            .ReturnsAsync(verification);

        // Act
        var result = await _controller.VerifyActivity(activityId, verifyDto);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("verified", response.Data.Status);
        Assert.Equal(activityId, response.Data.ActivityId);
        Assert.Equal(verifyDto.Notes, response.Data.Notes);
    }

    [Fact]
    public async Task VerifyActivity_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var activityId = 999;
        var verifyDto = new VerifyActivityDto { Notes = "Test" };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync((Activity?)null);

        // Act
        var result = await _controller.VerifyActivity(activityId, verifyDto);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy hoạt động", response.Message);
    }

    [Fact]
    public async Task VerifyActivity_WithAlreadyVerifiedActivity_ReturnsBadRequest()
    {
        // Arrange
        var activityId = 1;
        var verifyDto = new VerifyActivityDto { Notes = "Test" };

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1
        };

        var existingVerification = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow.AddDays(-1),
            Status = "verified",
            Notes = "Already verified"
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync(existingVerification);

        // Act
        var result = await _controller.VerifyActivity(activityId, verifyDto);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Contains("Hoạt động đã được kiểm định", response.Message);
    }

    [Fact]
    public async Task VerifyActivity_WithoutNotes_CreatesVerificationSuccessfully()
    {
        // Arrange
        var activityId = 1;
        var verifyDto = new VerifyActivityDto(); // No notes

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        var verification = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow,
            Status = "verified",
            Notes = null,
            Verifier = new User { Id = 1, UserName = "verifier@example.com" }
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync((Verification?)null);

        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .ReturnsAsync(verification);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(verification.VerificationId, default))
            .ReturnsAsync(verification);

        // Act
        var result = await _controller.VerifyActivity(activityId, verifyDto);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("verified", response.Data.Status);
        Assert.Null(response.Data.Notes);
    }

    [Fact]
    public async Task VerifyActivity_RecordsVerifierAndDate()
    {
        // Arrange
        var activityId = 1;
        var verifyDto = new VerifyActivityDto { Notes = "Verified" };
        var beforeVerification = DateTime.UtcNow;

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        Verification? capturedVerification = null;
        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .Callback<Verification, CancellationToken>((v, ct) => capturedVerification = v)
            .ReturnsAsync((Verification v, CancellationToken ct) =>
            {
                v.VerificationId = 1;
                v.Verifier = new User { Id = 1, UserName = "verifier@example.com" };
                return v;
            });

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync((Verification?)null);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(It.IsAny<int>(), default))
            .ReturnsAsync((int id, CancellationToken ct) => capturedVerification);

        // Act
        var result = await _controller.VerifyActivity(activityId, verifyDto);

        // Assert
        Assert.NotNull(capturedVerification);
        Assert.Equal(1, capturedVerification.VerifiedBy); // User ID from claims
        Assert.Equal("verified", capturedVerification.Status);
        Assert.True(capturedVerification.VerificationDate >= beforeVerification);
        Assert.True(capturedVerification.VerificationDate <= DateTime.UtcNow);
    }

    [Fact]
    public async Task RejectActivity_WithValidData_ReturnsOkResult()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto
        {
            Reason = "Dữ liệu không chính xác, thiếu chứng từ"
        };

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        var verification = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow,
            Status = "rejected",
            Notes = rejectDto.Reason,
            Verifier = new User { Id = 1, UserName = "verifier@example.com" }
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync((Verification?)null);

        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .ReturnsAsync(verification);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(verification.VerificationId, default))
            .ReturnsAsync(verification);

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("rejected", response.Data.Status);
        Assert.Equal(activityId, response.Data.ActivityId);
        Assert.Equal(rejectDto.Reason, response.Data.Notes);
    }

    [Fact]
    public async Task RejectActivity_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var activityId = 999;
        var rejectDto = new RejectActivityDto { Reason = "Dữ liệu không chính xác" };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync((Activity?)null);

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Contains("Không tìm thấy hoạt động", response.Message);
    }

    [Fact]
    public async Task RejectActivity_WithAlreadyVerifiedActivity_ReturnsBadRequest()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto { Reason = "Dữ liệu không chính xác" };

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1
        };

        var existingVerification = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow.AddDays(-1),
            Status = "verified",
            Notes = "Already verified"
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync(existingVerification);

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Contains("Hoạt động đã được kiểm định", response.Message);
    }

    [Fact]
    public async Task RejectActivity_RecordsVerifierDateAndReason()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto { Reason = "Dữ liệu không chính xác, thiếu chứng từ" };
        var beforeRejection = DateTime.UtcNow;

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        Verification? capturedVerification = null;
        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .Callback<Verification, CancellationToken>((v, ct) => capturedVerification = v)
            .ReturnsAsync((Verification v, CancellationToken ct) =>
            {
                v.VerificationId = 1;
                v.Verifier = new User { Id = 1, UserName = "verifier@example.com" };
                return v;
            });

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync((Verification?)null);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(It.IsAny<int>(), default))
            .ReturnsAsync((int id, CancellationToken ct) => capturedVerification);

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        Assert.NotNull(capturedVerification);
        Assert.Equal(1, capturedVerification.VerifiedBy); // User ID from claims
        Assert.Equal("rejected", capturedVerification.Status);
        Assert.Equal(rejectDto.Reason, capturedVerification.Notes);
        Assert.True(capturedVerification.VerificationDate >= beforeRejection);
        Assert.True(capturedVerification.VerificationDate <= DateTime.UtcNow);
    }

    [Fact]
    public async Task RejectActivity_CanRejectPreviouslyRejectedActivity()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto { Reason = "Vẫn còn thiếu chứng từ" };

        var activity = new Activity
        {
            ActivityId = activityId,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Lò hơi 1",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = new EmissionSource { SourceId = 1, SourceName = "Test Source", Scope = "1" },
            Fuel = new Fuel { FuelId = 1, FuelName = "Test Fuel", Unit = "kg", EmissionFactor = 2.5m },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test DataSource" },
            Creator = new User { Id = 1, UserName = "creator@example.com" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        var previousRejection = new Verification
        {
            VerificationId = 1,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow.AddDays(-1),
            Status = "rejected",
            Notes = "Previous rejection"
        };

        var newVerification = new Verification
        {
            VerificationId = 2,
            ActivityId = activityId,
            VerifiedBy = 1,
            VerificationDate = DateTime.UtcNow,
            Status = "rejected",
            Notes = rejectDto.Reason,
            Verifier = new User { Id = 1, UserName = "verifier@example.com" }
        };

        _mockActivityRepository
            .Setup(r => r.GetWithDetailsAsync(activityId, default))
            .ReturnsAsync(activity);

        _mockVerificationRepository
            .Setup(r => r.GetLatestByActivityAsync(activityId, default))
            .ReturnsAsync(previousRejection);

        _mockVerificationRepository
            .Setup(r => r.AddAsync(It.IsAny<Verification>(), default))
            .ReturnsAsync(newVerification);

        _mockVerificationRepository
            .Setup(r => r.GetByIdAsync(newVerification.VerificationId, default))
            .ReturnsAsync(newVerification);

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<VerificationDto>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("rejected", response.Data.Status);
        Assert.Equal(rejectDto.Reason, response.Data.Notes);
    }

    [Fact]
    public async Task GetVerifications_WithNoFilters_ReturnsAllVerifications()
    {
        // Arrange
        var verifications = new List<Verification>
        {
            new Verification
            {
                VerificationId = 1,
                ActivityId = 1,
                VerifiedBy = 1,
                VerificationDate = DateTime.UtcNow,
                Status = "verified",
                Notes = "Test 1",
                Verifier = new User { Id = 1, UserName = "verifier1@example.com" }
            },
            new Verification
            {
                VerificationId = 2,
                ActivityId = 2,
                VerifiedBy = 2,
                VerificationDate = DateTime.UtcNow,
                Status = "rejected",
                Notes = "Test 2",
                Verifier = new User { Id = 2, UserName = "verifier2@example.com" }
            }
        };

        _mockVerificationRepository
            .Setup(r => r.GetAllAsync(default))
            .ReturnsAsync(verifications);

        // Act
        var result = await _controller.GetVerifications();

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<VerificationDto>>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(2, response.Data.Count());
    }

    [Fact]
    public async Task GetVerifications_WithStatusFilter_ReturnsFilteredVerifications()
    {
        // Arrange
        var verifications = new List<Verification>
        {
            new Verification
            {
                VerificationId = 1,
                ActivityId = 1,
                VerifiedBy = 1,
                VerificationDate = DateTime.UtcNow,
                Status = "verified",
                Notes = "Test 1",
                Verifier = new User { Id = 1, UserName = "verifier1@example.com" }
            }
        };

        _mockVerificationRepository
            .Setup(r => r.GetByStatusAsync("verified", default))
            .ReturnsAsync(verifications);

        // Act
        var result = await _controller.GetVerifications(status: "verified");

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<VerificationDto>>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Single(response.Data);
        Assert.Equal("verified", response.Data.First().Status);
    }

    [Fact]
    public async Task GetVerifications_WithVerifierIdFilter_ReturnsFilteredVerifications()
    {
        // Arrange
        var verifierId = 1;
        var verifications = new List<Verification>
        {
            new Verification
            {
                VerificationId = 1,
                ActivityId = 1,
                VerifiedBy = verifierId,
                VerificationDate = DateTime.UtcNow,
                Status = "verified",
                Notes = "Test 1",
                Verifier = new User { Id = verifierId, UserName = "verifier1@example.com" }
            }
        };

        _mockVerificationRepository
            .Setup(r => r.GetByVerifierAsync(verifierId, default))
            .ReturnsAsync(verifications);

        // Act
        var result = await _controller.GetVerifications(verifierId: verifierId);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<VerificationDto>>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Single(response.Data);
        Assert.Equal(verifierId, response.Data.First().VerifiedBy);
    }

    [Fact]
    public async Task GetVerifications_WithActivityIdFilter_ReturnsFilteredVerifications()
    {
        // Arrange
        var activityId = 1;
        var verifications = new List<Verification>
        {
            new Verification
            {
                VerificationId = 1,
                ActivityId = activityId,
                VerifiedBy = 1,
                VerificationDate = DateTime.UtcNow,
                Status = "verified",
                Notes = "Test 1",
                Verifier = new User { Id = 1, UserName = "verifier1@example.com" }
            }
        };

        _mockVerificationRepository
            .Setup(r => r.GetByActivityAsync(activityId, default))
            .ReturnsAsync(verifications);

        // Act
        var result = await _controller.GetVerifications(activityId: activityId);

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<VerificationDto>>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Single(response.Data);
        Assert.Equal(activityId, response.Data.First().ActivityId);
    }

    [Fact]
    public async Task GetVerifications_WithEmptyResult_ReturnsEmptyList()
    {
        // Arrange
        _mockVerificationRepository
            .Setup(r => r.GetAllAsync(default))
            .ReturnsAsync(new List<Verification>());

        // Act
        var result = await _controller.GetVerifications();

        // Assert
        var okResult = Assert.IsType<ActionResult<ApiResponseDto<IEnumerable<VerificationDto>>>>(result);
        var objectResult = Assert.IsType<OkObjectResult>(okResult.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<VerificationDto>>>(objectResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task RejectActivity_WithEmptyReason_ReturnsBadRequest()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto
        {
            Reason = "" // Empty reason should fail validation
        };

        // Simulate ModelState validation error
        _controller.ModelState.AddModelError("Reason", "Lý do từ chối là bắt buộc");

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Dữ liệu không hợp lệ", response.Message);
        Assert.Contains("Lý do từ chối là bắt buộc", response.Errors);
    }

    [Fact]
    public async Task RejectActivity_WithShortReason_ReturnsBadRequest()
    {
        // Arrange
        var activityId = 1;
        var rejectDto = new RejectActivityDto
        {
            Reason = "Short" // Less than 10 characters should fail validation
        };

        // Simulate ModelState validation error
        _controller.ModelState.AddModelError("Reason", "Lý do từ chối phải có ít nhất 10 ký tự");

        // Act
        var result = await _controller.RejectActivity(activityId, rejectDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<VerificationDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Dữ liệu không hợp lệ", response.Message);
        Assert.Contains("Lý do từ chối phải có ít nhất 10 ký tự", response.Errors);
    }
}

