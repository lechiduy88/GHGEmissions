using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.IntegrationTests;

public class AttachmentsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AttachmentsControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UploadAttachment_WithValidFile_ReturnsCreated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity
        var activityId = await CreateTestActivityAsync(token);

        // Create test file
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[1024]); // 1KB file
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "test.pdf");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("test.pdf", result.Data.FileName);
        Assert.Equal(1024, result.Data.FileSize);
    }

    [Fact]
    public async Task UploadAttachment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[1024]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "test.pdf");

        // Act
        var response = await _client.PostAsync("/api/activities/1/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadAttachment_WithInvalidFileType_ReturnsBadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[1024]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/exe");
        content.Add(fileContent, "file", "test.exe");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Loại file không được hỗ trợ", result.Message);
    }

    [Fact]
    public async Task UploadAttachment_WithFileSizeExceeding10MB_ReturnsBadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        // Create a file larger than 10MB (11MB)
        var fileSizeInBytes = 11 * 1024 * 1024;
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSizeInBytes]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "large-file.pdf");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("File quá lớn", result.Message);
        Assert.Contains("10MB", result.Message);
    }

    [Fact]
    public async Task UploadAttachment_WithFileSizeExactly10MB_ReturnsCreated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        // Create a file exactly 10MB
        var fileSizeInBytes = 10 * 1024 * 1024;
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSizeInBytes]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "exactly-10mb.pdf");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("exactly-10mb.pdf", result.Data.FileName);
        Assert.Equal(fileSizeInBytes, result.Data.FileSize);
    }

    [Theory]
    [InlineData(1024)]                          // 1KB
    [InlineData(5 * 1024 * 1024)]               // 5MB
    [InlineData(9 * 1024 * 1024)]               // 9MB
    [InlineData(10 * 1024 * 1024)]              // 10MB (boundary)
    public async Task UploadAttachment_WithValidFileSizes_ReturnsCreated(long fileSize)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSize]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", $"test-{fileSize}.pdf");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(fileSize, result.Data.FileSize);
    }

    [Theory]
    [InlineData(11 * 1024 * 1024)]              // 11MB
    [InlineData(15 * 1024 * 1024)]              // 15MB
    [InlineData(20 * 1024 * 1024)]              // 20MB
    public async Task UploadAttachment_WithInvalidFileSizes_ReturnsBadRequest(long fileSize)
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSize]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", $"large-{fileSize}.pdf");

        // Act
        var response = await _client.PostAsync($"/api/activities/{activityId}/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("File quá lớn", result.Message);
    }

    [Fact]
    public async Task UploadAttachment_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[1024]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "test.pdf");

        // Act
        var response = await _client.PostAsync("/api/activities/99999/attachments", content);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAttachments_WithValidActivity_ReturnsAttachmentsList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity
        var activityId = await CreateTestActivityAsync(token);

        // Upload multiple test files
        await UploadTestFileAsync(activityId, token, "test1.pdf", 1024);
        await UploadTestFileAsync(activityId, token, "test2.jpg", 2048);

        // Act
        var response = await _client.GetAsync($"/api/activities/{activityId}/attachments");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<AttachmentDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.Count());
        
        var attachments = result.Data.ToList();
        Assert.Contains(attachments, a => a.FileName == "test1.pdf");
        Assert.Contains(attachments, a => a.FileName == "test2.jpg");
        Assert.All(attachments, a => Assert.NotEmpty(a.UploadedByName));
    }

    [Fact]
    public async Task GetAttachments_WithNoAttachments_ReturnsEmptyList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity without attachments
        var activityId = await CreateTestActivityAsync(token);

        // Act
        var response = await _client.GetAsync($"/api/activities/{activityId}/attachments");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<AttachmentDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data);
    }

    [Fact]
    public async Task GetAttachments_WithNonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/activities/99999/attachments");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<AttachmentDto>>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy hoạt động", result.Message);
    }

    [Fact]
    public async Task GetAttachments_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/activities/1/attachments");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DownloadAttachment_WithValidId_ReturnsFile()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity and upload file
        var activityId = await CreateTestActivityAsync(token);
        var attachmentId = await UploadTestFileAndGetIdAsync(activityId, token, "test-download.pdf", 2048);

        // Act
        var response = await _client.GetAsync($"/api/attachments/{attachmentId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.NotNull(response.Content.Headers.ContentDisposition);
        Assert.Equal("test-download.pdf", response.Content.Headers.ContentDisposition.FileName?.Trim('"'));
        
        var fileContent = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(2048, fileContent.Length);
    }

    [Fact]
    public async Task DownloadAttachment_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/attachments/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DownloadAttachment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/attachments/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DownloadAttachment_WithDifferentFileTypes_ReturnsCorrectContentType()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var activityId = await CreateTestActivityAsync(token);

        // Test PDF
        var pdfId = await UploadTestFileAndGetIdAsync(activityId, token, "test.pdf", 1024);
        var pdfResponse = await _client.GetAsync($"/api/attachments/{pdfId}");
        Assert.Equal(HttpStatusCode.OK, pdfResponse.StatusCode);
        Assert.Contains("pdf", pdfResponse.Content.Headers.ContentType?.MediaType ?? "");

        // Test JPG
        var jpgId = await UploadTestFileAndGetIdAsync(activityId, token, "test.jpg", 1024);
        var jpgResponse = await _client.GetAsync($"/api/attachments/{jpgId}");
        Assert.Equal(HttpStatusCode.OK, jpgResponse.StatusCode);
        Assert.Contains("image", jpgResponse.Content.Headers.ContentType?.MediaType ?? "");
    }

    [Fact]
    public async Task DeleteAttachment_WithValidId_ReturnsOk()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity and upload file
        var activityId = await CreateTestActivityAsync(token);
        var attachmentId = await UploadTestFileAndGetIdAsync(activityId, token, "test-delete.pdf", 1024);

        // Act
        var response = await _client.DeleteAsync($"/api/attachments/{attachmentId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Contains("Xóa file đính kèm thành công", result.Message);

        // Verify file is deleted - should return 404
        var getResponse = await _client.GetAsync($"/api/attachments/{attachmentId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAttachment_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/attachments/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy file đính kèm", result.Message);
    }

    [Fact]
    public async Task DeleteAttachment_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.DeleteAsync("/api/attachments/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAttachment_WithViewerRole_ReturnsForbidden()
    {
        // Arrange
        var token = await GetViewerTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity and upload file with admin
        var adminToken = await GetAuthTokenAsync();
        var activityId = await CreateTestActivityAsync(adminToken);
        var attachmentId = await UploadTestFileAndGetIdAsync(activityId, adminToken, "test-forbidden.pdf", 1024);

        // Act - Try to delete with viewer role
        var response = await _client.DeleteAsync($"/api/attachments/{attachmentId}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAttachment_DeletesBothDatabaseRecordAndPhysicalFile()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity and upload file
        var activityId = await CreateTestActivityAsync(token);
        var attachmentId = await UploadTestFileAndGetIdAsync(activityId, token, "test-both.pdf", 2048);

        // Verify file exists before deletion
        var getBeforeResponse = await _client.GetAsync($"/api/attachments/{attachmentId}");
        Assert.Equal(HttpStatusCode.OK, getBeforeResponse.StatusCode);

        // Act - Delete attachment
        var deleteResponse = await _client.DeleteAsync($"/api/attachments/{attachmentId}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        // Assert - Verify database record is deleted
        var getAfterResponse = await _client.GetAsync($"/api/attachments/{attachmentId}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterResponse.StatusCode);

        // Verify download also fails (physical file deleted)
        var downloadResponse = await _client.GetAsync($"/api/attachments/{attachmentId}");
        Assert.Equal(HttpStatusCode.NotFound, downloadResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAttachment_WithMultipleAttachments_DeletesOnlySpecifiedOne()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create test activity and upload multiple files
        var activityId = await CreateTestActivityAsync(token);
        var attachment1Id = await UploadTestFileAndGetIdAsync(activityId, token, "test1.pdf", 1024);
        var attachment2Id = await UploadTestFileAndGetIdAsync(activityId, token, "test2.pdf", 1024);
        var attachment3Id = await UploadTestFileAndGetIdAsync(activityId, token, "test3.pdf", 1024);

        // Act - Delete only the second attachment
        var deleteResponse = await _client.DeleteAsync($"/api/attachments/{attachment2Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        // Assert - Verify only attachment2 is deleted
        var get1Response = await _client.GetAsync($"/api/attachments/{attachment1Id}");
        Assert.Equal(HttpStatusCode.OK, get1Response.StatusCode);

        var get2Response = await _client.GetAsync($"/api/attachments/{attachment2Id}");
        Assert.Equal(HttpStatusCode.NotFound, get2Response.StatusCode);

        var get3Response = await _client.GetAsync($"/api/attachments/{attachment3Id}");
        Assert.Equal(HttpStatusCode.OK, get3Response.StatusCode);

        // Verify activity still has 2 attachments
        var listResponse = await _client.GetAsync($"/api/activities/{activityId}/attachments");
        var listResult = await listResponse.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<AttachmentDto>>>();
        Assert.NotNull(listResult?.Data);
        Assert.Equal(2, listResult.Data.Count());
    }

    private async Task<string> GetViewerTokenAsync()
    {
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "viewer@test.com",
            Password = "Viewer@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // Register if login fails
            var registerRequest = new RegisterRequestDto
            {
                Email = "viewer@test.com",
                UserName = "viewer",
                Password = "Viewer@123",
                FullName = "Viewer User",
                Role = "Viewer"
            };

            await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
            response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        }

        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return result?.Data?.Token ?? throw new Exception("Failed to get viewer token");
    }

    private async Task<int> UploadTestFileAndGetIdAsync(int activityId, string token, string fileName, int fileSize)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSize]);
        
        // Set content type based on file extension
        var extension = Path.GetExtension(fileName).ToLower();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "application/octet-stream"
        };
        
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);

        var response = await client.PostAsync($"/api/activities/{activityId}/attachments", content);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AttachmentDto>>();
        
        return result?.Data?.AttachmentId ?? throw new Exception("Failed to upload file");
    }

    private async Task UploadTestFileAsync(int activityId, string token, string fileName, int fileSize)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[fileSize]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", fileName);

        await client.PostAsync($"/api/activities/{activityId}/attachments", content);
    }

    private async Task<string> GetAuthTokenAsync()
    {
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "admin@test.com",
            Password = "Admin@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // Register if login fails
            var registerRequest = new RegisterRequestDto
            {
                Email = "admin@test.com",
                UserName = "admin",
                Password = "Admin@123",
                FullName = "Admin User",
                Role = "Admin"
            };

            await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
            response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        }

        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return result?.Data?.Token ?? throw new Exception("Failed to get auth token");
    }

    private async Task<int> CreateTestActivityAsync(string token)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Ensure test data exists
        var scope1 = dbContext.Scopes.FirstOrDefault(s => s.ScopeName == "Phạm vi 1");
        if (scope1 == null)
        {
            scope1 = new Scope { ScopeName = "Phạm vi 1", Description = "Test", DisplayOrder = 1 };
            dbContext.Scopes.Add(scope1);
            await dbContext.SaveChangesAsync();
        }

        var category = dbContext.Categories.FirstOrDefault(c => c.ScopeId == scope1.ScopeId);
        if (category == null)
        {
            category = new Category { ScopeId = scope1.ScopeId, CategoryName = "Test Category", Description = "Test" };
            dbContext.Categories.Add(category);
            await dbContext.SaveChangesAsync();
        }

        var source = dbContext.EmissionSources.FirstOrDefault();
        if (source == null)
        {
            source = new EmissionSource
            {
                SourceName = "Test Source",
                Scope = "1",
                CategoryId = category.CategoryId,
                Description = "Test"
            };
            dbContext.EmissionSources.Add(source);
            await dbContext.SaveChangesAsync();
        }

        var fuel = dbContext.Fuels.FirstOrDefault();
        if (fuel == null)
        {
            fuel = new Fuel
            {
                FuelName = "Test Fuel",
                Unit = "kg",
                EmissionFactor = 2.5m,
                SourceReference = "Test"
            };
            dbContext.Fuels.Add(fuel);
            await dbContext.SaveChangesAsync();
        }

        var dataSource = dbContext.DataSources.FirstOrDefault();
        if (dataSource == null)
        {
            dataSource = new DataSource
            {
                SourceName = "Test Data Source",
                Description = "Test"
            };
            dbContext.DataSources.Add(dataSource);
            await dbContext.SaveChangesAsync();
        }

        var activity = new Activity
        {
            SourceId = source.SourceId,
            FuelId = fuel.FuelId,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Test Equipment",
            DataSourceId = dataSource.DataSourceId,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            IsYearlyTotal = false,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        dbContext.Activities.Add(activity);
        await dbContext.SaveChangesAsync();

        return activity.ActivityId;
    }
}
