using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class EmissionSourcesControllerTests
{
    private readonly Mock<IEmissionSourceRepository> _mockEmissionSourceRepository;
    private readonly Mock<IRepository<Category>> _mockCategoryRepository;
    private readonly Mock<ILogger<EmissionSourcesController>> _mockLogger;
    private readonly EmissionSourcesController _controller;

    public EmissionSourcesControllerTests()
    {
        _mockEmissionSourceRepository = new Mock<IEmissionSourceRepository>();
        _mockCategoryRepository = new Mock<IRepository<Category>>();
        _mockLogger = new Mock<ILogger<EmissionSourcesController>>();
        _controller = new EmissionSourcesController(
            _mockEmissionSourceRepository.Object,
            _mockCategoryRepository.Object,
            _mockLogger.Object
        );
    }

    #region GetEmissionSources Tests

    [Fact]
    public async Task GetEmissionSources_ReturnsAllSources_WhenNoFiltersApplied()
    {
        // Arrange
        var sources = new List<EmissionSource>
        {
            new EmissionSource
            {
                SourceId = 1,
                SourceName = "Lò hơi",
                Scope = "1",
                CategoryId = 1,
                Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new EmissionSource
            {
                SourceId = 2,
                SourceName = "Xe vận chuyển",
                Scope = "1",
                CategoryId = 2,
                Category = new Category { CategoryId = 2, CategoryName = "Đốt cháy di động" },
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetAllWithIncludesAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync(sources);

        // Act
        var result = await _controller.GetEmissionSources(null, null, false);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<EmissionSourceDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy danh sách nguồn phát thải thành công", response.Message);
        
        var sourceDtos = response.Data.ToList();
        Assert.Equal(2, sourceDtos.Count);
        Assert.Equal("Lò hơi", sourceDtos[0].SourceName);
        Assert.Equal("Đốt cháy cố định", sourceDtos[0].CategoryName);
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsFilteredByScope_WhenScopeProvided()
    {
        // Arrange
        var sources = new List<EmissionSource>
        {
            new EmissionSource
            {
                SourceId = 1,
                SourceName = "Lò hơi",
                Scope = "1",
                CategoryId = 1,
                Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                IsActive = true
            }
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByScopeAsync("1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(sources);

        // Act
        var result = await _controller.GetEmissionSources("1", null, false);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<EmissionSourceDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        var sourceDtos = response.Data.ToList();
        Assert.Single(sourceDtos);
        Assert.Equal("1", sourceDtos[0].Scope);
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsFilteredByCategory_WhenCategoryIdProvided()
    {
        // Arrange
        var sources = new List<EmissionSource>
        {
            new EmissionSource
            {
                SourceId = 1,
                SourceName = "Lò hơi",
                Scope = "1",
                CategoryId = 1,
                Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                IsActive = true
            }
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByCategoryAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sources);

        // Act
        var result = await _controller.GetEmissionSources(null, 1, false);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<EmissionSourceDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        var sourceDtos = response.Data.ToList();
        Assert.Single(sourceDtos);
        Assert.Equal(1, sourceDtos[0].CategoryId);
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsOnlyActiveSources_WhenActiveOnlyIsTrue()
    {
        // Arrange
        var sources = new List<EmissionSource>
        {
            new EmissionSource
            {
                SourceId = 1,
                SourceName = "Lò hơi",
                Scope = "1",
                CategoryId = 1,
                Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                IsActive = true
            }
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetActiveSourcesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(sources);

        // Act
        var result = await _controller.GetEmissionSources(null, null, true);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<EmissionSourceDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        var sourceDtos = response.Data.ToList();
        Assert.All(sourceDtos, dto => Assert.True(dto.IsActive));
    }

    #endregion

    #region GetEmissionSource Tests

    [Fact]
    public async Task GetEmissionSource_ReturnsSource_WhenSourceExists()
    {
        // Arrange
        var sourceId = 1;
        var source = new EmissionSource
        {
            SourceId = sourceId,
            SourceName = "Lò hơi số 1",
            Scope = "1",
            CategoryId = 1,
            Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
            Description = "Lò hơi công suất lớn",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync(source);

        // Act
        var result = await _controller.GetEmissionSource(sourceId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy thông tin nguồn phát thải thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(sourceId, response.Data.SourceId);
        Assert.Equal("Lò hơi số 1", response.Data.SourceName);
        Assert.Equal("Đốt cháy cố định", response.Data.CategoryName);
    }

    [Fact]
    public async Task GetEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var sourceId = 999;
        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync((EmissionSource?)null);

        // Act
        var result = await _controller.GetEmissionSource(sourceId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", response.Message);
        Assert.Contains($"Nguồn phát thải với ID {sourceId} không tồn tại", response.Errors);
    }

    #endregion

    #region CreateEmissionSource Tests

    [Fact]
    public async Task CreateEmissionSource_ReturnsCreatedSource_WhenDataIsValid()
    {
        // Arrange
        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Lò hơi mới",
            Scope = "1",
            CategoryId = 1,
            Description = "Lò hơi công suất lớn",
            IsActive = true
        };

        _mockCategoryRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockEmissionSourceRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmissionSource?)null);

        _mockEmissionSourceRepository.Setup(repo => repo.AddAsync(It.IsAny<EmissionSource>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmissionSource s, CancellationToken ct) =>
            {
                s.SourceId = 1;
                return s;
            });

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            It.IsAny<int>(),
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync((int id, System.Linq.Expressions.Expression<Func<EmissionSource, object>>[] includes) =>
                new EmissionSource
                {
                    SourceId = id,
                    SourceName = createDto.SourceName,
                    Scope = createDto.Scope,
                    CategoryId = createDto.CategoryId,
                    Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                    Description = createDto.Description,
                    IsActive = createDto.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });

        // Act
        var result = await _controller.CreateEmissionSource(createDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(createdResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Tạo nguồn phát thải thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("Lò hơi mới", response.Data.SourceName);
        Assert.Equal("1", response.Data.Scope);
        Assert.Equal(1, response.Data.CategoryId);
    }

    [Fact]
    public async Task CreateEmissionSource_ReturnsBadRequest_WhenCategoryDoesNotExist()
    {
        // Arrange
        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Lò hơi mới",
            Scope = "1",
            CategoryId = 999,
            Description = "Mô tả"
        };

        _mockCategoryRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.CreateEmissionSource(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Danh mục không tồn tại", response.Message);
    }

    [Fact]
    public async Task CreateEmissionSource_ReturnsBadRequest_WhenSourceNameAlreadyExists()
    {
        // Arrange
        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Lò hơi",
            Scope = "1",
            CategoryId = 1,
            Description = "Mô tả"
        };

        _mockCategoryRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockEmissionSourceRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmissionSource { SourceId = 1, SourceName = "Lò hơi", Scope = "1", CategoryId = 1 });

        // Act
        var result = await _controller.CreateEmissionSource(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Nguồn phát thải đã tồn tại", response.Message);
    }

    #endregion

    #region UpdateEmissionSource Tests

    [Fact]
    public async Task UpdateEmissionSource_ReturnsUpdatedSource_WhenDataIsValid()
    {
        // Arrange
        var sourceId = 1;
        var existingSource = new EmissionSource
        {
            SourceId = sourceId,
            SourceName = "Tên cũ",
            Scope = "1",
            CategoryId = 1,
            Description = "Mô tả cũ",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Tên mới",
            Scope = "1",
            CategoryId = 1,
            Description = "Mô tả mới",
            IsActive = true
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdAsync(sourceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSource);

        _mockCategoryRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockEmissionSourceRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmissionSource?)null);

        _mockEmissionSourceRepository.Setup(repo => repo.UpdateAsync(It.IsAny<EmissionSource>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync(new EmissionSource
            {
                SourceId = sourceId,
                SourceName = updateDto.SourceName,
                Scope = updateDto.Scope,
                CategoryId = updateDto.CategoryId,
                Category = new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định" },
                Description = updateDto.Description,
                IsActive = updateDto.IsActive,
                CreatedAt = existingSource.CreatedAt,
                UpdatedAt = DateTime.UtcNow
            });

        // Act
        var result = await _controller.UpdateEmissionSource(sourceId, updateDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Cập nhật nguồn phát thải thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("Tên mới", response.Data.SourceName);
        Assert.Equal("Mô tả mới", response.Data.Description);
    }

    [Fact]
    public async Task UpdateEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var sourceId = 999;
        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Tên mới",
            Scope = "1",
            CategoryId = 1
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdAsync(sourceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmissionSource?)null);

        // Act
        var result = await _controller.UpdateEmissionSource(sourceId, updateDto);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", response.Message);
    }

    [Fact]
    public async Task UpdateEmissionSource_ReturnsBadRequest_WhenCategoryDoesNotExist()
    {
        // Arrange
        var sourceId = 1;
        var existingSource = new EmissionSource
        {
            SourceId = sourceId,
            SourceName = "Tên cũ",
            Scope = "1",
            CategoryId = 1
        };

        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Tên mới",
            Scope = "1",
            CategoryId = 999
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdAsync(sourceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSource);

        _mockCategoryRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.UpdateEmissionSource(sourceId, updateDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<EmissionSourceDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Danh mục không tồn tại", response.Message);
    }

    #endregion

    #region DeleteEmissionSource Tests

    [Fact]
    public async Task DeleteEmissionSource_ReturnsSuccess_WhenSourceHasNoActivities()
    {
        // Arrange
        var sourceId = 1;
        var source = new EmissionSource
        {
            SourceId = sourceId,
            SourceName = "Lò hơi",
            Scope = "1",
            CategoryId = 1,
            Activities = new List<Activity>()
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync(source);

        _mockEmissionSourceRepository.Setup(repo => repo.DeleteAsync(It.IsAny<EmissionSource>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteEmissionSource(sourceId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Xóa nguồn phát thải thành công", response.Message);
    }

    [Fact]
    public async Task DeleteEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var sourceId = 999;
        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync((EmissionSource?)null);

        // Act
        var result = await _controller.DeleteEmissionSource(sourceId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", response.Message);
    }

    [Fact]
    public async Task DeleteEmissionSource_ReturnsBadRequest_WhenSourceHasActivities()
    {
        // Arrange
        var sourceId = 1;
        var source = new EmissionSource
        {
            SourceId = sourceId,
            SourceName = "Lò hơi",
            Scope = "1",
            CategoryId = 1,
            Activities = new List<Activity>
            {
                new Activity { ActivityId = 1, EquipmentName = "Hoạt động 1" }
            }
        };

        _mockEmissionSourceRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            sourceId,
            It.IsAny<System.Linq.Expressions.Expression<Func<EmissionSource, object>>[]>()))
            .ReturnsAsync(source);

        // Act
        var result = await _controller.DeleteEmissionSource(sourceId);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không thể xóa nguồn phát thải", response.Message);
        Assert.Contains("đang được sử dụng bởi các hoạt động", response.Errors[0]);
    }

    #endregion
}
