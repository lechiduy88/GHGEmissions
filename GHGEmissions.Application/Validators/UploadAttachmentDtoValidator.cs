using FluentValidation;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Application.Validators;

public class UploadAttachmentDtoValidator : AbstractValidator<UploadAttachmentDto>
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10MB
    private static readonly string[] AllowedFileExtensions = { ".pdf", ".jpg", ".jpeg", ".png", ".xls", ".xlsx" };
    private static readonly string[] AllowedContentTypes = 
    { 
        "application/pdf", 
        "image/jpeg", 
        "image/png", 
        "application/vnd.ms-excel", 
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" 
    };

    public UploadAttachmentDtoValidator()
    {
        RuleFor(x => x.File)
            .NotNull()
            .WithMessage("File là bắt buộc");

        RuleFor(x => x.File.Length)
            .LessThanOrEqualTo(MaxFileSizeBytes)
            .WithMessage($"Kích thước file không được vượt quá {MaxFileSizeBytes / (1024 * 1024)}MB")
            .When(x => x.File != null);

        RuleFor(x => x.File.FileName)
            .Must(HasValidExtension)
            .WithMessage($"Định dạng file không hợp lệ. Chỉ chấp nhận: {string.Join(", ", AllowedFileExtensions)}")
            .When(x => x.File != null);

        RuleFor(x => x.File.ContentType)
            .Must(HasValidContentType)
            .WithMessage($"Loại file không hợp lệ. Chỉ chấp nhận: PDF, JPG, PNG, Excel")
            .When(x => x.File != null);
    }

    private bool HasValidExtension(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return false;

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return AllowedFileExtensions.Contains(extension);
    }

    private bool HasValidContentType(string contentType)
    {
        if (string.IsNullOrEmpty(contentType))
            return false;

        return AllowedContentTypes.Contains(contentType.ToLowerInvariant());
    }
}
