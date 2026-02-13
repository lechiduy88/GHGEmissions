using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class CategoriesControllerTests
{
    private readonly Mock<IRepository<Category>> _mockCategoryRepository;
    private readonly Mock<IRepository<Scope>> _mockScopeRepository;
    private readonly Mock<ILogger<CategoriesController>> _mockLogger;
    private readonly CategoriesController _controller;

    public CategoriesControllerTests()
    {
        _mockCategoryRepository = new Mock<IRepository<Category>>();
        _mockScopeRepository = new Mock<IRepository<Scope>>();
        _mockLogger = new Mock<ILogger<CategoriesController>>();
        _controller = new CategoriesController(
            _mockCategoryRepository.Object,
            _mockScopeRepository.Object,
            _mockLogger.Object
        );
    }

    #region GetCategories Tests

    [Fact]
    public async Task GetCategories_ReturnsAllCategories_OrderedByScopeAndDisplayOrder()
    {
        // Arrange
        var categories = new List<Category>
        {
            new Category
            {
                CategoryId = 3,
                ScopeId = 2,
                CategoryName = "Điện",
                DisplayOrder = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Category
            {
                CategoryId = 1,
                ScopeId = 1,
                CategoryName = "Đốt cháy cố định",
                DisplayOrder = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Category
            {
                CategoryId = 2,
                ScopeId = 1,
                CategoryName = "Đốt cháy di động",
                DisplayOrder = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _mockCategoryRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(categories);

        // Act
        var result = await _controller.GetCategories();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<CategoryDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy danh sách danh mục thành công", response.Message);
        
        var categoryDtos = response.Data.ToList();
        Assert.Equal(3, categoryDtos.Count);
        
        // Verify ordering by ScopeId then DisplayOrder
        Assert.Equal(1, categoryDtos[0].CategoryId);
        Assert.Equal(2, categoryDtos[1].CategoryId);
        Assert.Equal(3, categoryDtos[2].CategoryId);
    }

    [Fact]
    public async Task GetCategories_ReturnsEmptyList_WhenNoCategories()
    {
        // Arrange
        _mockCategoryRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category>());

        // Act
        var result = await _controller.GetCategories();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<CategoryDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Empty(response.Data);
    }

    #endregion

    #region GetCategory Tests

    [Fact]
    public async Task GetCategory_ReturnsCategory_WhenCategoryExists()
    {
        // Arrange
        var categoryId = 1;
        var category = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Đốt cháy cố định",
            Description = "Phát thải từ đốt cháy nhiên liệu tại nguồn cố định",
            Icon = "fire",
            DisplayOrder = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        // Act
        var result = await _controller.GetCategory(categoryId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy thông tin danh mục thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(categoryId, response.Data.CategoryId);
        Assert.Equal("Đốt cháy cố định", response.Data.CategoryName);
    }

    [Fact]
    public async Task GetCategory_ReturnsNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var categoryId = 999;
        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _controller.GetCategory(categoryId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy danh mục", response.Message);
        Assert.Contains($"Danh mục với ID {categoryId} không tồn tại", response.Errors);
    }

    #endregion

    #region CreateCategory Tests

    [Fact]
    public async Task CreateCategory_ReturnsCreatedCategory_WhenDataIsValid()
    {
        // Arrange
        var createDto = new CreateCategoryDto
        {
            CategoryName = "Danh mục mới",
            ScopeId = 1,
            Description = "Mô tả danh mục mới",
            Icon = "icon",
            DisplayOrder = 1,
            IsActive = true
        };

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCategoryRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        _mockCategoryRepository.Setup(repo => repo.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category c, CancellationToken ct) =>
            {
                c.CategoryId = 1;
                return c;
            });

        // Act
        var result = await _controller.CreateCategory(createDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(createdResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Tạo danh mục thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("Danh mục mới", response.Data.CategoryName);
        Assert.Equal(1, response.Data.ScopeId);
    }

    [Fact]
    public async Task CreateCategory_ReturnsBadRequest_WhenScopeDoesNotExist()
    {
        // Arrange
        var createDto = new CreateCategoryDto
        {
            CategoryName = "Danh mục mới",
            ScopeId = 999,
            Description = "Mô tả"
        };

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.CreateCategory(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Phạm vi không tồn tại", response.Message);
    }

    [Fact]
    public async Task CreateCategory_ReturnsBadRequest_WhenCategoryNameAlreadyExists()
    {
        // Arrange
        var createDto = new CreateCategoryDto
        {
            CategoryName = "Đốt cháy cố định",
            ScopeId = 1,
            Description = "Mô tả"
        };

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCategoryRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 1, CategoryName = "Đốt cháy cố định", ScopeId = 1 });

        // Act
        var result = await _controller.CreateCategory(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Danh mục đã tồn tại", response.Message);
    }

    #endregion

    #region UpdateCategory Tests

    [Fact]
    public async Task UpdateCategory_ReturnsUpdatedCategory_WhenDataIsValid()
    {
        // Arrange
        var categoryId = 1;
        var existingCategory = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Tên cũ",
            Description = "Mô tả cũ",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Tên mới",
            ScopeId = 1,
            Description = "Mô tả mới",
            Icon = "new-icon",
            DisplayOrder = 2,
            IsActive = true
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCategory);

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCategoryRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        _mockCategoryRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.UpdateCategory(categoryId, updateDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Cập nhật danh mục thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("Tên mới", response.Data.CategoryName);
        Assert.Equal("Mô tả mới", response.Data.Description);
    }

    [Fact]
    public async Task UpdateCategory_ReturnsNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var categoryId = 999;
        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Tên mới",
            ScopeId = 1
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _controller.UpdateCategory(categoryId, updateDto);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy danh mục", response.Message);
    }

    [Fact]
    public async Task UpdateCategory_ReturnsBadRequest_WhenScopeDoesNotExist()
    {
        // Arrange
        var categoryId = 1;
        var existingCategory = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Tên cũ"
        };

        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Tên mới",
            ScopeId = 999
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCategory);

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.UpdateCategory(categoryId, updateDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Phạm vi không tồn tại", response.Message);
    }

    [Fact]
    public async Task UpdateCategory_ReturnsBadRequest_WhenCategoryNameAlreadyExists()
    {
        // Arrange
        var categoryId = 1;
        var existingCategory = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Tên cũ"
        };

        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Đốt cháy cố định",
            ScopeId = 1
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCategory);

        _mockScopeRepository.Setup(repo => repo.ExistsAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCategoryRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 2, CategoryName = "Đốt cháy cố định", ScopeId = 1 });

        // Act
        var result = await _controller.UpdateCategory(categoryId, updateDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<CategoryDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Danh mục đã tồn tại", response.Message);
    }

    #endregion

    #region DeleteCategory Tests

    [Fact]
    public async Task DeleteCategory_ReturnsSuccess_WhenCategoryHasNoEmissionSources()
    {
        // Arrange
        var categoryId = 1;
        var category = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Danh mục test",
            EmissionSources = new List<EmissionSource>()
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            categoryId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, object>>[]>()))
            .ReturnsAsync(category);

        _mockCategoryRepository.Setup(repo => repo.DeleteAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteCategory(categoryId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Xóa danh mục thành công", response.Message);
    }

    [Fact]
    public async Task DeleteCategory_ReturnsNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var categoryId = 999;
        _mockCategoryRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            categoryId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, object>>[]>()))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _controller.DeleteCategory(categoryId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy danh mục", response.Message);
    }

    [Fact]
    public async Task DeleteCategory_ReturnsBadRequest_WhenCategoryHasEmissionSources()
    {
        // Arrange
        var categoryId = 1;
        var category = new Category
        {
            CategoryId = categoryId,
            ScopeId = 1,
            CategoryName = "Danh mục test",
            EmissionSources = new List<EmissionSource>
            {
                new EmissionSource { SourceId = 1, SourceName = "Nguồn 1" }
            }
        };

        _mockCategoryRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            categoryId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Category, object>>[]>()))
            .ReturnsAsync(category);

        // Act
        var result = await _controller.DeleteCategory(categoryId);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không thể xóa danh mục", response.Message);
        Assert.Contains("đang được sử dụng bởi các nguồn phát thải", response.Errors[0]);
    }

    #endregion
}
