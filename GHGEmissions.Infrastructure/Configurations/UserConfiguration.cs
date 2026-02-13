using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // Identity already configures Id, UserName, Email, PasswordHash, etc.
        // We only need to configure additional properties and relationships

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(u => u.IsActive)
            .IsRequired();

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .IsRequired();

        // Relationships
        builder.HasMany(u => u.Activities)
            .WithOne(a => a.Creator)
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.VerifiedEmissions)
            .WithOne(e => e.Verifier)
            .HasForeignKey(e => e.VerifiedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.Attachments)
            .WithOne(at => at.Uploader)
            .HasForeignKey(at => at.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.Verifications)
            .WithOne(v => v.Verifier)
            .HasForeignKey(v => v.VerifiedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.Reports)
            .WithOne(r => r.Generator)
            .HasForeignKey(r => r.GeneratedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.AuditLogs)
            .WithOne(al => al.User)
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
