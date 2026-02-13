# GHG Emissions Database Setup Guide

## Tổng quan

Hệ thống quản lý phát thải khí nhà kính (GHG Emissions) với database đã được cấu hình đầy đủ và encoding Unicode chính xác.

## Cấu trúc Database

Xem chi tiết trong file: `DATABASE_STRUCTURE.md`

## Scripts Quan trọng

### 1. Rebuild Database Hoàn toàn

```powershell
powershell -ExecutionPolicy Bypass -File rebuild-database-complete.ps1
```

Script này sẽ:
- Drop database hiện tại
- Xóa tất cả migrations cũ
- Tạo migration mới từ Configuration files
- Apply migration và tạo database mới
- Seed data tự động từ Configuration files

### 2. Insert Dữ liệu Mẫu

Sau khi rebuild database, chạy các script sau theo thứ tự:

```powershell
# Insert Users và EmissionSources (nếu cần thêm)
sqlcmd -S 192.168.20.7 -d GHGEmissions -U sa -P "Vpic1@2024" -i insert-missing-data.sql

# Insert Activities, Emissions, Attachments, Verifications, Reports, AuditLogs
sqlcmd -S 192.168.20.7 -d GHGEmissions -U sa -P "Vpic1@2024" -i insert-sample-data.sql
```

### 3. Kiểm tra Dữ liệu

```powershell
powershell -ExecutionPolicy Bypass -File check-all-data.ps1
```

## Seed Data từ Configuration Files

Các bảng sau được seed tự động từ Configuration files khi chạy migrations:

- **Scopes**: 3 records (Phạm vi 1, 2, 3)
- **Categories**: 10 records
- **EmissionSources**: 20 records
- **Fuels**: 15 records
- **Units**: 12 records
- **DataSources**: 5 records
- **Roles**: 3 records (Nhập liệu viên, Kiểm định viên, Quản trị viên)

## Dữ liệu Mẫu từ SQL Scripts

- **Users**: 4 accounts
- **Activities**: 15 records
- **Emissions**: 15 records
- **Attachments**: 10 records
- **Verifications**: 10 records
- **Reports**: 10 records
- **AuditLogs**: 10 records

## Thông tin Đăng nhập

| Username | Password | Role |
|----------|----------|------|
| admin | Admin@123 | Quản trị viên |
| manager | Manager@123 | Kiểm định viên |
| dataentry | Data@123 | Nhập liệu viên |
| viewer | Viewer@123 | Nhập liệu viên |

## Connection String

```
Server=192.168.20.7;Database=GHGEmissions;User Id=sa;Password=Vpic1@2024;TrustServerCertificate=true
```

## Lưu ý về Unicode Encoding

- Tất cả dữ liệu tiếng Việt đã được cấu hình đúng với Unicode (UTF-8)
- Seed data trong Configuration files sử dụng string literals C# (tự động Unicode)
- SQL scripts sử dụng prefix `N` cho tất cả string literals tiếng Việt
- Database collation: SQL_Latin1_General_CP1_CI_AS (hỗ trợ Unicode)

## Troubleshooting

### Nếu encoding bị lỗi
1. Chạy lại `rebuild-database-complete.ps1`
2. Đảm bảo tất cả SQL scripts có prefix `N` trước string literals tiếng Việt

### Nếu thiếu dữ liệu
1. Kiểm tra bằng `check-all-data.ps1`
2. Chạy lại các insert scripts theo thứ tự

## Cấu trúc Files

```
├── DATABASE_STRUCTURE.md              # Mô tả chi tiết cấu trúc database
├── DATABASE_REBUILD_COMPLETED.md      # Tài liệu về quá trình rebuild
├── rebuild-database-complete.ps1      # Script rebuild database
├── insert-missing-data.sql            # Insert Users và EmissionSources
├── insert-sample-data.sql             # Insert dữ liệu mẫu
└── check-all-data.ps1                 # Kiểm tra dữ liệu
```
