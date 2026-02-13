using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class ScopesControllerTests
{
    private readonly Mock<IRepository<Scope>> _mockScopeRepository;
    private readonly Mock<ILogger<ScopesController>> _mockLogger;
    private readonly ScopesController _controller;

    public ScopesControllerTests()
    {
        _mockScopeRepository = new Mock<IRepository<Scope>>();
        _mockLogger = new Mock<ILogger<ScopesController>>();
        _controller = new ScopesController(_mockScopeRepository.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task GetScopes_ReturnsAllScopes_OrderedByDisplayOrder()
    {
        // Arrange
        var scopes = new List<Scope>
        {
            new Scope
            {
                ScopeId = 3,
                ScopeName = "Phạm vi 3",
                Description = "Phát thải gián tiếp khác",
                DisplayOrder = 3,
                CreatedAt = DateTime.UtcNow
            },
            new Scope
            {
                ScopeId = 1,
                ScopeName = "Phạm vi 1",
                Description = "Phát thải trực tiếp",
                DisplayOrder = 1,
                CreatedAt = DateTime.UtcNow
            },
            new Scope
            {
                ScopeId = 2,
                ScopeName = "Phạm vi 2",
                Description = "Phát thải gián tiếp từ năng lượng",
                DisplayOrder = 2,
                CreatedAt = DateTime.UtcNow
            }
        };

        _mockScopeRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(scopes);

        // Act
        var result = await _controller.GetScopes();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy danh sách phạm vi thành công", response.Message);
        
        var scopeDtos = response.Data.ToList();
        Assert.Equal(3, scopeDtos.Count);
        
        // Verify ordering by DisplayOrder
        Assert.Equal(1, scopeDtos[0].ScopeId);
        Assert.Equal(2, scopeDtos[1].ScopeId);
        Assert.Equal(3, scopeDtos[2].ScopeId);
    }

    [Fact]
    public async Task GetScopes_ReturnsEmptyList_WhenNoScopes()
    {
        // Arrange
        _mockScopeRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Scope>());

        // Act
        var result = await _controller.GetScopes();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsCategories_WhenScopeExists()
    {
        // Arrange
        var scopeId = 1;
        var scope = new Scope
        {
            ScopeId = scopeId,
            ScopeName = "Phạm vi 1",
            Description = "Phát thải trực tiếp",
            DisplayOrder = 1,
            Categories = new List<Category>
            {
                new Category
                {
                    CategoryId = 2,
                    ScopeId = scopeId,
                    CategoryName = "Đốt cháy di động",
                    DisplayOrder = 2,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Category
                {
                    CategoryId = 1,
                    ScopeId = scopeId,
                    CategoryName = "Đốt cháy cố định",
                    DisplayOrder = 1,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Category
                {
                    CategoryId = 3,
                    ScopeId = scopeId,
                    CategoryName = "Phát thải rò rỉ",
                    DisplayOrder = 3,
                    IsActive = false, // Inactive category
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            }
        };

        _mockScopeRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            scopeId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, object>>[]>()))
            .ReturnsAsync(scope);

        // Act
        var result = await _controller.GetCategoriesByScope(scopeId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<CategoryDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Contains("Phạm vi 1", response.Message);
        
        var categoryDtos = response.Data.ToList();
        Assert.Equal(2, categoryDtos.Count); // Only active categories
        
        // Verify ordering by DisplayOrder
        Assert.Equal(1, categoryDtos[0].CategoryId);
        Assert.Equal("Đốt cháy cố định", categoryDtos[0].CategoryName);
        Assert.Equal(2, categoryDtos[1].CategoryId);
        Assert.Equal("Đốt cháy di động", categoryDtos[1].CategoryName);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsNotFound_WhenScopeDoesNotExist()
    {
        // Arrange
        var scopeId = 999;
        _mockScopeRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            scopeId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, object>>[]>()))
            .ReturnsAsync((Scope?)null);

        // Act
        var result = await _controller.GetCategoriesByScope(scopeId);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<CategoryDto>>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy phạm vi", response.Message);
        Assert.Contains($"Phạm vi với ID {scopeId} không tồn tại", response.Errors);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsEmptyList_WhenScopeHasNoActiveCategories()
    {
        // Arrange
        var scopeId = 1;
        var scope = new Scope
        {
            ScopeId = scopeId,
            ScopeName = "Phạm vi 1",
            Categories = new List<Category>
            {
                new Category
                {
                    CategoryId = 1,
                    ScopeId = scopeId,
                    CategoryName = "Inactive Category",
                    IsActive = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            }
        };

        _mockScopeRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            scopeId,
            It.IsAny<System.Linq.Expressions.Expression<Func<Scope, object>>[]>()))
            .ReturnsAsync(scope);

        // Act
        var result = await _controller.GetCategoriesByScope(scopeId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<CategoryDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Empty(response.Data);
    }
}
