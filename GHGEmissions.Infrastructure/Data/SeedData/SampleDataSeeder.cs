using GHGEmissions.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Infrastructure.Data.SeedData;

public static class SampleDataSeeder
{
    public static void SeedSampleData(ModelBuilder modelBuilder)
    {
        SeedUsers(modelBuilder);
        SeedActivities(modelBuilder);
        SeedEmissions(modelBuilder);
        SeedAttachments(modelBuilder);
        SeedVerifications(modelBuilder);
        SeedReports(modelBuilder);
        SeedAuditLogs(modelBuilder);
    }

    private static void SeedUsers(ModelBuilder modelBuilder)
    {
        var hasher = new PasswordHasher<User>();
        var baseDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var users = new[]
        {
            new User
            {
                Id = 1,
                UserName = "admin",
                NormalizedUserName = "ADMIN",
                Email = "admin@ghgemissions.com",
                NormalizedEmail = "ADMIN@GHGEMISSIONS.COM",
                EmailConfirmed = true,
                PasswordHash = hasher.HashPassword(null!, "Admin@123"),
                SecurityStamp = Guid.NewGuid().ToString(),
                FullName = "Quản Trị Viên",
                IsActive = true,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new User
            {
                Id = 2,
                UserName = "manager",
                NormalizedUserName = "MANAGER",
                Email = "manager@ghgemissions.com",
                NormalizedEmail = "MANAGER@GHGEMISSIONS.COM",
                EmailConfirmed = true,
                PasswordHash = hasher.HashPassword(null!, "Manager@123"),
                SecurityStamp = Guid.NewGuid().ToString(),
                FullName = "Nguyễn Văn Quản Lý",
                IsActive = true,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new User
            {
                Id = 3,
                UserName = "dataentry1",
                NormalizedUserName = "DATAENTRY1",
                Email = "dataentry1@ghgemissions.com",
                NormalizedEmail = "DATAENTRY1@GHGEMISSIONS.COM",
                EmailConfirmed = true,
                PasswordHash = hasher.HashPassword(null!, "Data@123"),
                SecurityStamp = Guid.NewGuid().ToString(),
                FullName = "Trần Thị Nhập Liệu",
                IsActive = true,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new User
            {
                Id = 4,
                UserName = "dataentry2",
                NormalizedUserName = "DATAENTRY2",
                Email = "dataentry2@ghgemissions.com",
                NormalizedEmail = "DATAENTRY2@GHGEMISSIONS.COM",
                EmailConfirmed = true,
                PasswordHash = hasher.HashPassword(null!, "Data@123"),
                SecurityStamp = Guid.NewGuid().ToString(),
                FullName = "Lê Văn Ghi Chép",
                IsActive = true,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new User
            {
                Id = 5,
                UserName = "viewer",
                NormalizedUserName = "VIEWER",
                Email = "viewer@ghgemissions.com",
                NormalizedEmail = "VIEWER@GHGEMISSIONS.COM",
                EmailConfirmed = true,
                PasswordHash = hasher.HashPassword(null!, "Viewer@123"),
                SecurityStamp = Guid.NewGuid().ToString(),
                FullName = "Phạm Thị Xem",
                IsActive = true,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            }
        };

        modelBuilder.Entity<User>().HasData(users);

        // Seed UserRoles
        modelBuilder.Entity<IdentityUserRole<int>>().HasData(
            new IdentityUserRole<int> { UserId = 1, RoleId = 1 }, // admin -> Admin
            new IdentityUserRole<int> { UserId = 2, RoleId = 2 }, // manager -> Manager
            new IdentityUserRole<int> { UserId = 3, RoleId = 3 }, // dataentry1 -> DataEntry
            new IdentityUserRole<int> { UserId = 4, RoleId = 3 }, // dataentry2 -> DataEntry
            new IdentityUserRole<int> { UserId = 5, RoleId = 4 }  // viewer -> Viewer
        );
    }

    private static void SeedActivities(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var activities = new[]
        {
            new Activity
            {
                ActivityId = 1,
                SourceId = 1, // Assuming EmissionSource exists
                FuelId = 1, // Assuming Fuel exists
                Quantity = 500.5m,
                Unit = "lít",
                EquipmentName = "Xe tải 51A-12345",
                DataSourceId = 1,
                Period = new DateTime(2025, 1, 1),
                InputMode = "Manual",
                IsYearlyTotal = false,
                CreatedBy = 3,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new Activity
            {
                ActivityId = 2,
                SourceId = 2,
                FuelId = 2,
                Quantity = 1200.0m,
                Unit = "kWh",
                EquipmentName = "Văn phòng tầng 1",
                DataSourceId = 1,
                Period = new DateTime(2025, 1, 1),
                InputMode = "Manual",
                IsYearlyTotal = false,
                CreatedBy = 3,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new Activity
            {
                ActivityId = 3,
                SourceId = 1,
                FuelId = 1,
                Quantity = 350.75m,
                Unit = "lít",
                EquipmentName = "Xe tải 51B-67890",
                DataSourceId = 1,
                Period = new DateTime(2025, 1, 1),
                InputMode = "Manual",
                IsYearlyTotal = false,
                CreatedBy = 4,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new Activity
            {
                ActivityId = 4,
                SourceId = 3,
                FuelId = 3,
                Quantity = 80.5m,
                Unit = "kg",
                EquipmentName = "Lò hơi số 1",
                DataSourceId = 1,
                Period = new DateTime(2025, 1, 1),
                InputMode = "Manual",
                IsYearlyTotal = false,
                CreatedBy = 3,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            },
            new Activity
            {
                ActivityId = 5,
                SourceId = 2,
                FuelId = 2,
                Quantity = 2500.0m,
                Unit = "kWh",
                EquipmentName = "Nhà máy sản xuất",
                DataSourceId = 1,
                Period = new DateTime(2025, 1, 1),
                InputMode = "Import",
                IsYearlyTotal = false,
                CreatedBy = 4,
                CreatedAt = baseDate,
                UpdatedAt = baseDate
            }
        };

        modelBuilder.Entity<Activity>().HasData(activities);
    }

    private static void SeedEmissions(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var emissions = new[]
        {
            new Emission
            {
                EmissionId = 1,
                ActivityId = 1,
                CO2eq = 1156.155m, // 500.5 * 2.31
                Scope = "Scope 1",
                CalculationMethod = "Emission Factor",
                VerifiedBy = 2,
                CreatedAt = baseDate
            },
            new Emission
            {
                EmissionId = 2,
                ActivityId = 2,
                CO2eq = 1020.0m, // 1200 * 0.85
                Scope = "Scope 2",
                CalculationMethod = "Emission Factor",
                VerifiedBy = 2,
                CreatedAt = baseDate
            },
            new Emission
            {
                EmissionId = 3,
                ActivityId = 3,
                CO2eq = 810.2325m, // 350.75 * 2.31
                Scope = "Scope 1",
                CalculationMethod = "Emission Factor",
                VerifiedBy = null,
                CreatedAt = baseDate
            },
            new Emission
            {
                EmissionId = 4,
                ActivityId = 4,
                CO2eq = 241.5m, // 80.5 * 3.0
                Scope = "Scope 1",
                CalculationMethod = "Emission Factor",
                VerifiedBy = 2,
                CreatedAt = baseDate
            },
            new Emission
            {
                EmissionId = 5,
                ActivityId = 5,
                CO2eq = 2125.0m, // 2500 * 0.85
                Scope = "Scope 2",
                CalculationMethod = "Emission Factor",
                VerifiedBy = null,
                CreatedAt = baseDate
            }
        };

        modelBuilder.Entity<Emission>().HasData(emissions);
    }

    private static void SeedAttachments(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var attachments = new[]
        {
            new Attachment
            {
                AttachmentId = 1,
                ActivityId = 1,
                FilePath = "/uploads/2025/01/invoice_xe_tai_12345.pdf",
                FileName = "invoice_xe_tai_12345.pdf",
                FileSize = 245678,
                FileType = "application/pdf",
                UploadedBy = 3,
                UploadedAt = baseDate
            },
            new Attachment
            {
                AttachmentId = 2,
                ActivityId = 2,
                FilePath = "/uploads/2025/01/hoa_don_dien_thang1.pdf",
                FileName = "hoa_don_dien_thang1.pdf",
                FileSize = 189234,
                FileType = "application/pdf",
                UploadedBy = 3,
                UploadedAt = baseDate
            },
            new Attachment
            {
                AttachmentId = 3,
                ActivityId = 1,
                FilePath = "/uploads/2025/01/photo_xe_tai.jpg",
                FileName = "photo_xe_tai.jpg",
                FileSize = 512000,
                FileType = "image/jpeg",
                UploadedBy = 3,
                UploadedAt = baseDate
            },
            new Attachment
            {
                AttachmentId = 4,
                ActivityId = 4,
                FilePath = "/uploads/2025/01/gas_invoice_jan.xlsx",
                FileName = "gas_invoice_jan.xlsx",
                FileSize = 45678,
                FileType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                UploadedBy = 3,
                UploadedAt = baseDate
            },
            new Attachment
            {
                AttachmentId = 5,
                ActivityId = 5,
                FilePath = "/uploads/2025/01/electricity_bill_factory.pdf",
                FileName = "electricity_bill_factory.pdf",
                FileSize = 298765,
                FileType = "application/pdf",
                UploadedBy = 4,
                UploadedAt = baseDate
            }
        };

        modelBuilder.Entity<Attachment>().HasData(attachments);
    }

    private static void SeedVerifications(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        var verifications = new[]
        {
            new Verification
            {
                VerificationId = 1,
                ActivityId = 1,
                VerifiedBy = 2,
                VerificationDate = baseDate,
                Status = "Approved",
                Notes = "Dữ liệu chính xác, có hóa đơn đầy đủ",
                CreatedAt = baseDate
            },
            new Verification
            {
                VerificationId = 2,
                ActivityId = 2,
                VerifiedBy = 2,
                VerificationDate = baseDate,
                Status = "Approved",
                Notes = "Hóa đơn điện hợp lệ",
                CreatedAt = baseDate
            },
            new Verification
            {
                VerificationId = 3,
                ActivityId = 3,
                VerifiedBy = 2,
                VerificationDate = baseDate,
                Status = "Pending",
                Notes = "Đang chờ bổ sung chứng từ",
                CreatedAt = baseDate
            },
            new Verification
            {
                VerificationId = 4,
                ActivityId = 4,
                VerifiedBy = 2,
                VerificationDate = baseDate,
                Status = "Approved",
                Notes = "Đã kiểm tra và phê duyệt",
                CreatedAt = baseDate
            },
            new Verification
            {
                VerificationId = 5,
                ActivityId = 5,
                VerifiedBy = 2,
                VerificationDate = baseDate,
                Status = "Rejected",
                Notes = "Số liệu không khớp với hóa đơn, cần kiểm tra lại",
                CreatedAt = baseDate
            }
        };

        modelBuilder.Entity<Verification>().HasData(verifications);
    }

    private static void SeedReports(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc);

        var reports = new[]
        {
            new Report
            {
                ReportId = 1,
                Title = "Báo cáo phát thải tháng 1/2025",
                Period = "2025-01",
                Scope = null,
                GeneratedBy = 2,
                FilePath = "/reports/2025/01/report_jan_2025.pdf",
                Format = "PDF",
                CreatedAt = baseDate
            },
            new Report
            {
                ReportId = 2,
                Title = "Báo cáo Scope 1 - Tháng 1/2025",
                Period = "2025-01",
                Scope = "Scope 1",
                GeneratedBy = 2,
                FilePath = "/reports/2025/01/scope1_jan_2025.xlsx",
                Format = "Excel",
                CreatedAt = baseDate
            },
            new Report
            {
                ReportId = 3,
                Title = "Báo cáo Scope 2 - Tháng 1/2025",
                Period = "2025-01",
                Scope = "Scope 2",
                GeneratedBy = 2,
                FilePath = "/reports/2025/01/scope2_jan_2025.xlsx",
                Format = "Excel",
                CreatedAt = baseDate
            },
            new Report
            {
                ReportId = 4,
                Title = "Báo cáo tổng hợp Q1/2025",
                Period = "2025-Q1",
                Scope = null,
                GeneratedBy = 1,
                FilePath = "/reports/2025/q1/report_q1_2025.pdf",
                Format = "PDF",
                CreatedAt = baseDate.AddMonths(2)
            },
            new Report
            {
                ReportId = 5,
                Title = "Báo cáo chi tiết tất cả Scope - Tháng 1/2025",
                Period = "2025-01",
                Scope = null,
                GeneratedBy = 2,
                FilePath = "/reports/2025/01/detailed_jan_2025.xlsx",
                Format = "Excel",
                CreatedAt = baseDate
            }
        };

        modelBuilder.Entity<Report>().HasData(reports);
    }

    private static void SeedAuditLogs(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var auditLogs = new[]
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 3,
                Action = "Create",
                TableAffected = "Activities",
                RecordId = 1,
                ChangesBefore = null,
                ChangesAfter = "{\"ActivityId\":1,\"SourceId\":1,\"FuelId\":1,\"Quantity\":500.5,\"Unit\":\"lít\"}",
                Timestamp = baseDate
            },
            new AuditLog
            {
                LogId = 2,
                UserId = 3,
                Action = "Create",
                TableAffected = "Activities",
                RecordId = 2,
                ChangesBefore = null,
                ChangesAfter = "{\"ActivityId\":2,\"SourceId\":2,\"FuelId\":2,\"Quantity\":1200.0,\"Unit\":\"kWh\"}",
                Timestamp = baseDate.AddMinutes(5)
            },
            new AuditLog
            {
                LogId = 3,
                UserId = 2,
                Action = "Update",
                TableAffected = "Verifications",
                RecordId = 1,
                ChangesBefore = "{\"Status\":\"Pending\"}",
                ChangesAfter = "{\"Status\":\"Approved\",\"Notes\":\"Dữ liệu chính xác, có hóa đơn đầy đủ\"}",
                Timestamp = baseDate.AddDays(1)
            },
            new AuditLog
            {
                LogId = 4,
                UserId = 4,
                Action = "Create",
                TableAffected = "Activities",
                RecordId = 5,
                ChangesBefore = null,
                ChangesAfter = "{\"ActivityId\":5,\"SourceId\":2,\"FuelId\":2,\"Quantity\":2500.0,\"Unit\":\"kWh\"}",
                Timestamp = baseDate.AddHours(2)
            },
            new AuditLog
            {
                LogId = 5,
                UserId = 1,
                Action = "Delete",
                TableAffected = "Activities",
                RecordId = 99,
                ChangesBefore = "{\"ActivityId\":99,\"SourceId\":1,\"FuelId\":1,\"Quantity\":100.0}",
                ChangesAfter = null,
                Timestamp = baseDate.AddDays(2)
            }
        };

        modelBuilder.Entity<AuditLog>().HasData(auditLogs);
    }
}
