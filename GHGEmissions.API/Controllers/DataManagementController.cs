using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Application.Services;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Services;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Quản trị viên")]
public class DataManagementController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DataManagementController> _logger;

    public DataManagementController(
        ApplicationDbContext context,
        ILogger<DataManagementController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Delete all transactional data (Activities, Reports, AuditLogs)
    /// Keep master data (EmissionCategories, Fuels, Locations, Users, Roles)
    /// </summary>
    [HttpDelete("delete-all-transactional-data")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteAllTransactionalData()
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            _logger.LogWarning("Starting deletion of all transactional data by user {User}", User.Identity?.Name);

            // Delete using raw SQL to avoid entity tracking issues
            await _context.Database.ExecuteSqlRawAsync("DELETE FROM Reports");
            _logger.LogInformation("Deleted reports");

            await _context.Database.ExecuteSqlRawAsync("DELETE FROM AuditLogs");
            _logger.LogInformation("Deleted audit logs");

            await _context.Database.ExecuteSqlRawAsync("DELETE FROM Activities");
            _logger.LogInformation("Deleted activities");

            // Reset identity seeds
            await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Activities', RESEED, 0)");
            await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Reports', RESEED, 0)");
            await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('AuditLogs', RESEED, 0)");

            await transaction.CommitAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            // Get counts after deletion
            var remainingActivities = await _context.Activities.CountAsync();
            var remainingReports = await _context.Reports.CountAsync();
            var remainingAuditLogs = await _context.AuditLogs.CountAsync();

            var result = new
            {
                success = true,
                deletedActivities = "All",
                deletedReports = "All",
                deletedAuditLogs = "All",
                remainingActivities,
                remainingReports,
                remainingAuditLogs,
                masterDataPreserved = new
                {
                    emissionCategories = await _context.EmissionCategories.CountAsync(),
                    fuels = await _context.Fuels.CountAsync(),
                    locations = await _context.Locations.CountAsync(),
                    dataSources = await _context.DataSources.CountAsync(),
                    users = await _context.Users.CountAsync(),
                    roles = await _context.Roles.CountAsync()
                }
            };

            _logger.LogWarning("Successfully deleted all transactional data");

            return Ok(ApiResponseDto<object>.SuccessResponse(
                result,
                "Đã xóa thành công tất cả dữ liệu giao dịch. Master data được giữ nguyên."
            ));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error occurred while deleting transactional data");
            
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi xóa dữ liệu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Seed sample data: Create 2 locations (VPIC1-KQ, VPIC1-BT) and 20 activities for each
    /// </summary>
    [HttpPost("seed-vpic-data")]
    public async Task<ActionResult<ApiResponseDto<object>>> SeedVPICData()
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            _logger.LogInformation("Starting VPIC data seeding by user {User}", User.Identity?.Name);

            // Execute raw SQL to avoid entity tracking issues
            await _context.Database.ExecuteSqlRawAsync(@"
                -- Create locations if not exist
                IF NOT EXISTS (SELECT 1 FROM Locations WHERE LocationCode = 'VPIC1-KQ')
                BEGIN
                    INSERT INTO Locations (LocationCode, LocationName, Description, Address, DisplayOrder)
                    VALUES ('VPIC1-KQ', 'Khu vực KQ - VPIC1', 'Khu vực kiểm định chất lượng', '', 5);
                END

                IF NOT EXISTS (SELECT 1 FROM Locations WHERE LocationCode = 'VPIC1-BT')
                BEGIN
                    INSERT INTO Locations (LocationCode, LocationName, Description, Address, DisplayOrder)
                    VALUES ('VPIC1-BT', 'Khu vực BT - VPIC1', 'Khu vực bảo trì thiết bị', '', 6);
                END
            ");

            // Get IDs
            var locationKQId = await _context.Database.ExecuteSqlRawAsync("SELECT LocationId FROM Locations WHERE LocationCode = 'VPIC1-KQ'");
            var locationBTId = await _context.Database.ExecuteSqlRawAsync("SELECT LocationId FROM Locations WHERE LocationCode = 'VPIC1-BT'");

            // Get sample IDs for activities
            await _context.Database.ExecuteSqlRawAsync(@"
                DECLARE @LocationKQ INT = (SELECT LocationId FROM Locations WHERE LocationCode = 'VPIC1-KQ');
                DECLARE @LocationBT INT = (SELECT LocationId FROM Locations WHERE LocationCode = 'VPIC1-BT');
                DECLARE @SourceId1 INT = (SELECT TOP 1 SourceId FROM EmissionSources ORDER BY SourceId);
                DECLARE @SourceId2 INT = (SELECT TOP 1 SourceId FROM EmissionSources WHERE SourceId > @SourceId1 ORDER BY SourceId);
                DECLARE @SourceId3 INT = (SELECT TOP 1 SourceId FROM EmissionSources WHERE SourceId > @SourceId2 ORDER BY SourceId);
                DECLARE @FuelId1 INT = (SELECT TOP 1 FuelId FROM Fuels ORDER BY FuelId);
                DECLARE @FuelId2 INT = (SELECT TOP 1 FuelId FROM Fuels WHERE FuelId > @FuelId1 ORDER BY FuelId);
                DECLARE @FuelId3 INT = (SELECT TOP 1 FuelId FROM Fuels WHERE FuelId > @FuelId2 ORDER BY FuelId);
                DECLARE @DataSourceId INT = (SELECT TOP 1 DataSourceId FROM DataSources ORDER BY DataSourceId);
                DECLARE @UserId INT = (SELECT TOP 1 Id FROM AspNetUsers ORDER BY Id);

                -- Create 20 activities for VPIC1-KQ
                DECLARE @i INT = 1;
                WHILE @i <= 20
                BEGIN
                    DECLARE @Month INT = (@i % 12) + 1;
                    DECLARE @Quantity DECIMAL(18,4) = 100 + (@i * 50);
                    DECLARE @SourceId INT;
                    DECLARE @FuelId INT;
                    DECLARE @CO2eq DECIMAL(18,6);

                    IF @i % 3 = 0
                    BEGIN
                        SET @SourceId = @SourceId1;
                        SET @FuelId = @FuelId1;
                        SET @CO2eq = @Quantity * 2.5;
                    END
                    ELSE IF @i % 3 = 1
                    BEGIN
                        SET @SourceId = @SourceId2;
                        SET @FuelId = @FuelId2;
                        SET @CO2eq = @Quantity * 3.2;
                    END
                    ELSE
                    BEGIN
                        SET @SourceId = @SourceId3;
                        SET @FuelId = @FuelId3;
                        SET @CO2eq = @Quantity * 1.8;
                    END

                    INSERT INTO Activities (SourceId, FuelId, Quantity, EquipmentName, DataSourceId, CreatedBy, Year, Month, CO2eq, CalculationMethod, LocationId)
                    VALUES (@SourceId, @FuelId, @Quantity, 'Thiết bị KQ-' + CAST(@i AS VARCHAR(10)), @DataSourceId, @UserId, 2026, @Month, @CO2eq, 'Phương pháp tính toán trực tiếp', @LocationKQ);

                    SET @i = @i + 1;
                END

                -- Create 20 activities for VPIC1-BT
                SET @i = 1;
                WHILE @i <= 20
                BEGIN
                    SET @Month = (@i % 12) + 1;
                    SET @Quantity = 150 + (@i * 40);

                    IF @i % 3 = 0
                    BEGIN
                        SET @SourceId = @SourceId1;
                        SET @FuelId = @FuelId1;
                        SET @CO2eq = @Quantity * 2.3;
                    END
                    ELSE IF @i % 3 = 1
                    BEGIN
                        SET @SourceId = @SourceId2;
                        SET @FuelId = @FuelId2;
                        SET @CO2eq = @Quantity * 2.9;
                    END
                    ELSE
                    BEGIN
                        SET @SourceId = @SourceId3;
                        SET @FuelId = @FuelId3;
                        SET @CO2eq = @Quantity * 2.1;
                    END

                    INSERT INTO Activities (SourceId, FuelId, Quantity, EquipmentName, DataSourceId, CreatedBy, Year, Month, CO2eq, CalculationMethod, LocationId)
                    VALUES (@SourceId, @FuelId, @Quantity, 'Thiết bị BT-' + CAST(@i AS VARCHAR(10)), @DataSourceId, @UserId, 2026, @Month, @CO2eq, 'Phương pháp tính toán trực tiếp', @LocationBT);

                    SET @i = @i + 1;
                END
            ");

            await transaction.CommitAsync();
            GHGEmissions.API.Helpers.DashboardCacheSignal.Invalidate();

            // Get summary using raw SQL to avoid entity tracking issues
            var kqCount = await _context.Database.ExecuteSqlRawAsync(
                "SELECT COUNT(*) FROM Activities a INNER JOIN Locations l ON a.LocationId = l.LocationId WHERE l.LocationCode = 'VPIC1-KQ'");
            var btCount = await _context.Database.ExecuteSqlRawAsync(
                "SELECT COUNT(*) FROM Activities a INNER JOIN Locations l ON a.LocationId = l.LocationId WHERE l.LocationCode = 'VPIC1-BT'");

            var result = new
            {
                success = true,
                message = "Đã tạo 2 locations và 40 activities",
                kqActivities = 20,
                btActivities = 20,
                totalActivities = 40
            };

            _logger.LogInformation("Successfully seeded VPIC data");

            return Ok(ApiResponseDto<object>.SuccessResponse(
                result,
                "Đã tạo thành công 2 khu vực và 40 hoạt động"
            ));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error occurred while seeding VPIC data");
            
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Đã xảy ra lỗi khi tạo dữ liệu mẫu",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Test database connection
    /// </summary>
    [HttpGet("test-connection")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<object>>> TestConnection()
    {
        try
        {
            // Test basic connection
            var canConnect = await _context.Database.CanConnectAsync();
            
            if (!canConnect)
            {
                return Ok(ApiResponseDto<object>.ErrorResponse(
                    "Cannot connect to database",
                    new List<string> { "Database connection failed" }
                ));
            }

            // Get connection string (masked)
            var connectionString = _context.Database.GetConnectionString();
            var maskedConnectionString = string.IsNullOrEmpty(connectionString) 
                ? connectionString 
                : System.Text.RegularExpressions.Regex.Replace(connectionString, @"Password=[^;]+", "Password=***", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // Test simple query
            var userCount = await _context.Users.CountAsync();
            var roleCount = await _context.Roles.CountAsync();

            var result = new
            {
                canConnect = true,
                connectionString = maskedConnectionString,
                userCount,
                roleCount,
                serverTime = DateTime.UtcNow
            };

            return Ok(ApiResponseDto<object>.SuccessResponse(
                result,
                "Database connection successful"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database connection test failed");
            
            return Ok(ApiResponseDto<object>.ErrorResponse(
                "Database connection test failed",
                new List<string> { ex.Message, ex.InnerException?.Message ?? "" }
            ));
        }
    }

    /// <summary>
    /// Create database and admin user if not exists
    /// </summary>
    [HttpPost("setup-database")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<object>>> SetupDatabase()
    {
        try
        {
            _logger.LogInformation("Starting database setup...");

            // Ensure database is created
            var created = await _context.Database.EnsureCreatedAsync();
            _logger.LogInformation("Database creation result: {Created}", created);

            // Check if admin user exists
            var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == "admin");
            
            if (adminUser == null)
            {
                // Create admin role if not exists
                var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Quản trị viên");
                if (adminRole == null)
                {
                    adminRole = new Role
                    {
                        Name = "Quản trị viên"
                    };
                    _context.Roles.Add(adminRole);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Created admin role");
                }

                // Create admin user
                var passwordHasher = HttpContext.RequestServices.GetRequiredService<IPasswordHasherService>();
                var hashedPassword = passwordHasher.HashPassword("Admin@123");

                adminUser = new User
                {
                    UserName = "admin",
                    Email = "admin@ghgemissions.com",
                    FullName = "Administrator",
                    PasswordHash = hashedPassword,
                    RoleId = adminRole.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(adminUser);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Created admin user");
            }

            var result = new
            {
                databaseCreated = created,
                adminUserExists = true,
                adminCredentials = new
                {
                    username = "admin",
                    password = "Admin@123",
                    email = "admin@ghgemissions.com"
                },
                userCount = await _context.Users.CountAsync(),
                roleCount = await _context.Roles.CountAsync()
            };

            return Ok(ApiResponseDto<object>.SuccessResponse(
                result,
                "Database setup completed successfully"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database setup failed");
            
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Database setup failed",
                new List<string> { ex.Message, ex.InnerException?.Message ?? "" }
            ));
        }
    }

    /// <summary>
    /// Create default admin user for initial setup (temporarily disabled)
    /// </summary>
    [HttpPost("create-admin-user")]
    [AllowAnonymous] // Allow anonymous access for initial setup
    public async Task<ActionResult<ApiResponseDto<object>>> CreateAdminUser()
    {
        try
        {
            // Check if admin already exists
            var existingAdmin = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == "admin");

            if (existingAdmin != null)
            {
                return Ok(ApiResponseDto<object>.SuccessResponse(
                    new { username = "admin", password = "Admin@123", message = "Admin user already exists" },
                    "Admin user already exists"
                ));
            }

            // Get or create Admin role
            var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
            if (adminRole == null)
            {
                adminRole = new Role { Name = "Admin" };
                _context.Roles.Add(adminRole);
                await _context.SaveChangesAsync();
            }

            // Create admin user
            var adminUser = new User
            {
                UserName = "admin",
                Email = "admin@ghgemissions.com",
                FullName = "Administrator",
                RoleId = adminRole.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Hash password
            var passwordHasher = new PasswordHasher<User>();
            adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, "Admin@123");

            _context.Users.Add(adminUser);
            await _context.SaveChangesAsync();

            return Ok(ApiResponseDto<object>.SuccessResponse(
                new { username = "admin", password = "Admin@123" },
                "Admin user created successfully"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating admin user");
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                "Error creating admin user",
                new List<string> { ex.Message, ex.InnerException?.Message ?? "" }
            ));
        }
    }
}
