using GHGEmissions.Core.Interfaces;
using System.Linq.Expressions;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

/// <summary>
/// Tests to verify the generic repository interface contract
/// </summary>
public class RepositoryInterfaceTests
{
    [Fact]
    public void IRepository_ShouldHaveGetByIdAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("GetByIdAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("GetByIdAsync", method.Name);
        Assert.True(method.ReturnType.IsGenericType);
    }
    
    [Fact]
    public void IRepository_ShouldHaveGetAllAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("GetAllAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("GetAllAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveFindAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("FindAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("FindAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveAddAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("AddAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("AddAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveUpdateAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("UpdateAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("UpdateAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveDeleteAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("DeleteAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("DeleteAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveGetPagedAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("GetPagedAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("GetPagedAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveExistsAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("ExistsAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("ExistsAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveCountAsyncMethod()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var method = interfaceType.GetMethod("CountAsync");
        
        // Assert
        Assert.NotNull(method);
        Assert.Equal("CountAsync", method.Name);
    }
    
    [Fact]
    public void IRepository_ShouldHaveGenericConstraint()
    {
        // Arrange
        var interfaceType = typeof(IRepository<>);
        
        // Act
        var genericArguments = interfaceType.GetGenericArguments();
        var genericParameter = genericArguments[0];
        
        // Assert
        Assert.Single(genericArguments);
        // Verify it has the 'class' constraint
        Assert.True(genericParameter.GenericParameterAttributes.HasFlag(
            System.Reflection.GenericParameterAttributes.ReferenceTypeConstraint));
    }
}
