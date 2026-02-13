using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.HasKey(at => at.AttachmentId);

        builder.Property(at => at.AttachmentId)
            .ValueGeneratedOnAdd();

        builder.Property(at => at.FilePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(at => at.FileName)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(at => at.FileSize)
            .IsRequired();

        builder.Property(at => at.FileType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(at => at.UploadedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(at => at.ActivityId);

        // Check constraints
        builder.HasCheckConstraint("CK_Attachment_FileSize_Positive", "[FileSize] > 0");

        // Relationships
        builder.HasOne(at => at.Activity)
            .WithMany(a => a.Attachments)
            .HasForeignKey(at => at.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(at => at.Uploader)
            .WithMany(u => u.Attachments)
            .HasForeignKey(at => at.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
