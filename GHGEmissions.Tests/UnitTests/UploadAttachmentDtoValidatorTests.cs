using FluentValidation.TestHelper;
using GHGEmissions.Application.Validators;
using GHGEmissions.Core.DTOs;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class UploadAttachmentDtoValidatorTests
{
    private readonly UploadAttachmentDtoValidator _validator;

    public UploadAttachmentDtoValidatorTests()
    {
        _validator = new UploadAttachmentDtoValidator();
    }

    [Fact]
    public void Should_Have_Error_When_File_Is_Null()
    {
        // Arrange
        var dto = new UploadAttachmentDto
        {
            File = null!
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.File)
            .WithErrorMessage("File là bắt buộc");
    }

    [Theory]
    [InlineData(11 * 1024 * 1024)] // 11MB
    [InlineData(15 * 1024 * 1024)] // 15MB
    [InlineData(20 * 1024 * 1024)] // 20MB
    public void Should_Have_Error_When_File_Size_Exceeds_10MB(long fileSize)
    {
        // Arrange
        var fileMock = CreateMockFile("test.pdf", fileSize, "application/pdf");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.File.Length)
            .WithErrorMessage("Kích thước file không được vượt quá 10MB");
    }

    [Theory]
    [InlineData(1024)] // 1KB
    [InlineData(1024 * 1024)] // 1MB
    [InlineData(5 * 1024 * 1024)] // 5MB
    [InlineData(10 * 1024 * 1024)] // 10MB (exactly at limit)
    public void Should_Not_Have_Error_When_File_Size_Is_Within_Limit(long fileSize)
    {
        // Arrange
        var fileMock = CreateMockFile("test.pdf", fileSize, "application/pdf");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.File.Length);
    }

    [Theory]
    [InlineData("test.pdf", "application/pdf")]
    [InlineData("image.jpg", "image/jpeg")]
    [InlineData("image.jpeg", "image/jpeg")]
    [InlineData("photo.png", "image/png")]
    [InlineData("data.xls", "application/vnd.ms-excel")]
    [InlineData("data.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public void Should_Not_Have_Error_When_File_Type_Is_Valid(string fileName, string contentType)
    {
        // Arrange
        var fileMock = CreateMockFile(fileName, 1024, contentType);
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.File.FileName);
        result.ShouldNotHaveValidationErrorFor(x => x.File.ContentType);
    }

    [Theory]
    [InlineData("test.txt", "text/plain")]
    [InlineData("document.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("archive.zip", "application/zip")]
    [InlineData("script.exe", "application/x-msdownload")]
    public void Should_Have_Error_When_File_Type_Is_Invalid(string fileName, string contentType)
    {
        // Arrange
        var fileMock = CreateMockFile(fileName, 1024, contentType);
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.File.FileName);
    }

    [Theory]
    [InlineData("test.PDF")] // Uppercase extension
    [InlineData("test.Pdf")] // Mixed case
    [InlineData("test.JPG")]
    [InlineData("test.JPEG")]
    [InlineData("test.PNG")]
    [InlineData("test.XLSX")]
    public void Should_Accept_File_Extensions_Case_Insensitive(string fileName)
    {
        // Arrange
        var fileMock = CreateMockFile(fileName, 1024, "application/pdf");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.File.FileName);
    }

    [Fact]
    public void Should_Have_Error_When_FileName_Is_Empty()
    {
        // Arrange
        var fileMock = CreateMockFile("", 1024, "application/pdf");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.File.FileName);
    }

    [Fact]
    public void Should_Have_Error_When_ContentType_Is_Empty()
    {
        // Arrange
        var fileMock = CreateMockFile("test.pdf", 1024, "");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.File.ContentType);
    }

    [Fact]
    public void Should_Pass_Validation_For_Valid_PDF_File()
    {
        // Arrange
        var fileMock = CreateMockFile("invoice.pdf", 2 * 1024 * 1024, "application/pdf");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Pass_Validation_For_Valid_Excel_File()
    {
        // Arrange
        var fileMock = CreateMockFile("data.xlsx", 3 * 1024 * 1024, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Pass_Validation_For_Valid_Image_File()
    {
        // Arrange
        var fileMock = CreateMockFile("photo.jpg", 1 * 1024 * 1024, "image/jpeg");
        var dto = new UploadAttachmentDto
        {
            File = fileMock.Object
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    private Mock<IFormFile> CreateMockFile(string fileName, long length, string contentType)
    {
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.Length).Returns(length);
        fileMock.Setup(f => f.ContentType).Returns(contentType);
        return fileMock;
    }
}
