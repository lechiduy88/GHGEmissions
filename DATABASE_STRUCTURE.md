# Cấu Trúc Cơ Sở Dữ Liệu - Hệ Thống Theo Dõi Phát Thải Khí Nhà Kính

## Tổng Quan

Hệ thống sử dụng SQL Server với Entity Framework Core, áp dụng kiến trúc Clean Architecture. Cơ sở dữ liệu được thiết kế để theo dõi và quản lý phát thải khí nhà kính (GHG) theo chuẩn GHG Protocol.

**Tổng số bảng:** 20 bảng
- 14 bảng nghiệp vụ (Business tables)
- 5 bảng ASP.NET Core Identity
- 1 bảng EF Core Migrations

## Sơ Đồ Quan Hệ Chính

```
Scopes (Phạm vi)
    ↓ (1-n)
Categories (Danh mục)
    ↓ (1-n)
EmissionSources (Nguồn phát thải)
    ↓ (1-n)
Activities (Hoạt động) ← Fuels (Nhiên liệu)
    ↓ (1-n)              ↓ (1-n)
Emissions (Phát thải)
```

---

## Chi Tiết Các Bảng

## A. Bảng Nghiệp Vụ (Business Tables)

### 1. **Scopes** - Phạm vi Phát Thải
Quản lý 3 phạm vi phát thải theo GHG Protocol.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| ScopeId | int (PK) | ID phạm vi |
| ScopeName | string | Tên phạm vi (Scope 1, 2, 3) |
| Description | string? | Mô tả chi tiết |
| Icon | string? | Icon hiển thị |
| DisplayOrder | int | Thứ tự hiển thị |
| CreatedAt | DateTime | Ngày tạo |

**Quan hệ:**
- 1 Scope → nhiều Categories

---

### 2. **Categories** - Danh Mục Phát Thải
Phân loại các nguồn phát thải trong mỗi phạm vi.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| CategoryId | int (PK) | ID danh mục |
| ScopeId | int (FK) | ID phạm vi |
| CategoryName | string | Tên danh mục |
| Description | string? | Mô tả |
| Icon | string? | Icon hiển thị |
| DisplayOrder | int | Thứ tự hiển thị |
| IsActive | bool | Trạng thái hoạt động |
| CreatedAt | DateTime | Ngày tạo |
| UpdatedAt | DateTime | Ngày cập nhật |

**Quan hệ:**
- n Categories → 1 Scope
- 1 Category → nhiều EmissionSources

**Ví dụ:** Đốt nhiên liệu cố định, Xe cộ công ty, Điện năng tiêu thụ

---

### 3. **EmissionSources** - Nguồn Phát Thải
Các nguồn phát thải cụ thể trong mỗi danh mục.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| SourceId | int (PK) | ID nguồn |
| SourceName | string | Tên nguồn phát thải |
| Scope | string | Phạm vi (Scope 1/2/3) |
| CategoryId | int (FK) | ID danh mục |
| Description | string? | Mô tả |
| IsActive | bool | Trạng thái hoạt động |
| CreatedAt | DateTime | Ngày tạo |
| UpdatedAt | DateTime | Ngày cập nhật |

**Quan hệ:**
- n EmissionSources → 1 Category
- 1 EmissionSource → nhiều Activities

**Ví dụ:** Lò hơi, Máy phát điện, Xe tải, Xe máy

---

### 4. **Fuels** - Nhiên Liệu
Danh mục nhiên liệu và hệ số phát thải.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| FuelId | int (PK) | ID nhiên liệu |
| FuelName | string | Tên nhiên liệu |
| Unit | string | Đơn vị (lít, kg, kWh) |
| EmissionFactor | decimal | Hệ số phát thải (kgCO2e/đơn vị) |
| SourceReference | string? | Nguồn tham chiếu |
| Version | int | Phiên bản hệ số |
| EffectiveDate | DateTime | Ngày hiệu lực |
| IsActive | bool | Trạng thái hoạt động |
| CreatedAt | DateTime | Ngày tạo |
| UpdatedAt | DateTime | Ngày cập nhật |

**Quan hệ:**
- 1 Fuel → nhiều Activities

**Ví dụ:** Xăng RON 95, Dầu Diesel, Điện lưới quốc gia

---

### 5. **DataSources** - Nguồn Dữ Liệu
Phân loại độ tin cậy của nguồn dữ liệu.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| DataSourceId | int (PK) | ID nguồn dữ liệu |
| SourceName | string | Tên nguồn |
| Description | string? | Mô tả |
| ReliabilityLevel | string | Mức độ tin cậy (High/Medium/Low) |
| IsActive | bool | Trạng thái hoạt động |
| CreatedAt | DateTime | Ngày tạo |

**Quan hệ:**
- 1 DataSource → nhiều Activities

**Ví dụ:** Hóa đơn chính thức, Ước tính, Đo đạc trực tiếp

---

### 6. **Activities** - Hoạt Động Phát Thải
Ghi nhận các hoạt động tiêu thụ nhiên liệu/năng lượng.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| ActivityId | int (PK) | ID hoạt động |
| SourceId | int (FK) | ID nguồn phát thải |
| FuelId | int (FK) | ID nhiên liệu |
| Quantity | decimal | Số lượng tiêu thụ |
| Unit | string | Đơn vị |
| EquipmentName | string | Tên thiết bị |
| DataSourceId | int (FK) | ID nguồn dữ liệu |
| Period | DateTime | Kỳ báo cáo |
| InputMode | string | Chế độ nhập (Manual/Import) |
| IsYearlyTotal | bool | Tổng cả năm? |
| CreatedBy | int (FK) | Người tạo |
| CreatedAt | DateTime | Ngày tạo |
| UpdatedAt | DateTime | Ngày cập nhật |

**Quan hệ:**
- n Activities → 1 EmissionSource
- n Activities → 1 Fuel
- n Activities → 1 DataSource
- n Activities → 1 User (Creator)
- 1 Activity → nhiều Emissions
- 1 Activity → nhiều Attachments
- 1 Activity → nhiều Verifications

---

### 7. **Emissions** - Phát Thải
Kết quả tính toán phát thải từ hoạt động.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| EmissionId | int (PK) | ID phát thải |
| ActivityId | int (FK) | ID hoạt động |
| CO2eq | decimal | Lượng CO2 tương đương (kg) |
| Scope | string | Phạm vi (Scope 1/2/3) |
| CalculationMethod | string? | Phương pháp tính |
| VerifiedBy | int? (FK) | Người xác minh |
| CreatedAt | DateTime | Ngày tạo |

**Công thức:** CO2eq = Quantity × EmissionFactor

**Quan hệ:**
- n Emissions → 1 Activity
- n Emissions → 1 User (Verifier)

---

### 8. **Attachments** - Tài Liệu Đính Kèm
Lưu trữ file chứng từ cho hoạt động.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| AttachmentId | int (PK) | ID tài liệu |
| ActivityId | int (FK) | ID hoạt động |
| FilePath | string | Đường dẫn file |
| FileName | string | Tên file |
| FileSize | long | Kích thước (bytes) |
| FileType | string | Loại file (PDF, Excel, Image) |
| UploadedBy | int (FK) | Người tải lên |
| UploadedAt | DateTime | Ngày tải lên |

**Quan hệ:**
- n Attachments → 1 Activity
- n Attachments → 1 User (Uploader)

---

### 9. **Verifications** - Xác Minh
Quy trình xác minh dữ liệu phát thải.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| VerificationId | int (PK) | ID xác minh |
| ActivityId | int (FK) | ID hoạt động |
| VerifiedBy | int (FK) | Người xác minh |
| VerificationDate | DateTime | Ngày xác minh |
| Status | string | Trạng thái (Approved/Rejected/Pending) |
| Notes | string? | Ghi chú |
| CreatedAt | DateTime | Ngày tạo |

**Quan hệ:**
- n Verifications → 1 Activity
- n Verifications → 1 User (Verifier)

---

### 10. **Reports** - Báo Cáo
Lưu trữ các báo cáo đã tạo.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| ReportId | int (PK) | ID báo cáo |
| Title | string | Tiêu đề báo cáo |
| Period | string | Kỳ báo cáo |
| Scope | string? | Phạm vi (nếu có) |
| GeneratedBy | int (FK) | Người tạo |
| FilePath | string | Đường dẫn file |
| Format | string | Định dạng (PDF/Excel) |
| CreatedAt | DateTime | Ngày tạo |

**Quan hệ:**
- n Reports → 1 User (Generator)

---

### 11. **AuditLogs** - Nhật Ký Kiểm Toán
Theo dõi mọi thay đổi trong hệ thống.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| LogId | int (PK) | ID log |
| UserId | int (FK) | ID người dùng |
| Action | string | Hành động (Create/Update/Delete) |
| TableAffected | string | Bảng bị ảnh hưởng |
| RecordId | int | ID bản ghi |
| ChangesBefore | string? | Dữ liệu trước (JSON) |
| ChangesAfter | string? | Dữ liệu sau (JSON) |
| Timestamp | DateTime | Thời gian |

**Quan hệ:**
- n AuditLogs → 1 User

---

### 12. **Users** (AspNetUsers) - Người Dùng
Kế thừa từ ASP.NET Core Identity với các thuộc tính mở rộng.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| Id | int (PK) | ID người dùng |
| UserName | string | Tên đăng nhập (unique) |
| NormalizedUserName | string | Username chuẩn hóa |
| Email | string | Email (unique) |
| NormalizedEmail | string | Email chuẩn hóa |
| EmailConfirmed | bool | Email đã xác nhận? |
| PasswordHash | string | Mật khẩu mã hóa |
| SecurityStamp | string | Stamp bảo mật |
| PhoneNumber | string? | Số điện thoại |
| PhoneNumberConfirmed | bool | SĐT đã xác nhận? |
| TwoFactorEnabled | bool | Bật 2FA? |
| LockoutEnd | DateTimeOffset? | Thời gian khóa |
| LockoutEnabled | bool | Cho phép khóa? |
| AccessFailedCount | int | Số lần đăng nhập sai |
| **FullName** | string | Họ tên đầy đủ (custom) |
| **IsActive** | bool | Trạng thái hoạt động (custom) |
| **CreatedAt** | DateTime | Ngày tạo (custom) |
| **UpdatedAt** | DateTime | Ngày cập nhật (custom) |

**Quan hệ:**
- 1 User → nhiều Activities (Creator)
- 1 User → nhiều Emissions (Verifier)
- 1 User → nhiều Attachments (Uploader)
- 1 User → nhiều Verifications (Verifier)
- 1 User → nhiều Reports (Generator)
- 1 User → nhiều AuditLogs
- n Users ↔ n Roles (qua AspNetUserRoles)

---

### 13. **Units** - Đơn Vị Đo Lường
Danh mục các đơn vị đo lường sử dụng trong hệ thống.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| UnitId | int (PK) | ID đơn vị |
| UnitName | string | Tên đơn vị (lít, kg, kWh, m³) |
| Description | string? | Mô tả |
| IsActive | bool | Trạng thái hoạt động |
| CreatedAt | DateTime | Ngày tạo |

**Ví dụ:** lít, kg, kWh, m³, tấn, km

---

## B. Bảng ASP.NET Core Identity

### 14. **AspNetRoles** - Vai Trò
Quản lý các vai trò trong hệ thống.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| Id | int (PK) | ID vai trò |
| Name | string | Tên vai trò |
| NormalizedName | string | Tên chuẩn hóa |
| ConcurrencyStamp | string | Stamp đồng thời |

**Vai trò mặc định:**
- **Admin:** Quản trị hệ thống
- **Manager:** Quản lý dữ liệu
- **DataEntry:** Nhập liệu
- **Viewer:** Xem báo cáo

---

### 15. **AspNetUserRoles** - Phân Quyền User-Role
Bảng trung gian liên kết Users và Roles (Many-to-Many).

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| UserId | int (PK, FK) | ID người dùng |
| RoleId | int (PK, FK) | ID vai trò |

**Quan hệ:**
- n AspNetUserRoles → 1 User
- n AspNetUserRoles → 1 Role

---

### 16. **AspNetUserClaims** - Claims của User
Lưu trữ các claims (quyền chi tiết) của người dùng.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| Id | int (PK) | ID claim |
| UserId | int (FK) | ID người dùng |
| ClaimType | string? | Loại claim |
| ClaimValue | string? | Giá trị claim |

---

### 17. **AspNetRoleClaims** - Claims của Role
Lưu trữ các claims của vai trò.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| Id | int (PK) | ID claim |
| RoleId | int (FK) | ID vai trò |
| ClaimType | string? | Loại claim |
| ClaimValue | string? | Giá trị claim |

---

### 18. **AspNetUserLogins** - Đăng Nhập Ngoài
Lưu trữ thông tin đăng nhập từ provider bên ngoài (Google, Facebook, etc.).

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| LoginProvider | string (PK) | Nhà cung cấp |
| ProviderKey | string (PK) | Key từ provider |
| ProviderDisplayName | string? | Tên hiển thị |
| UserId | int (FK) | ID người dùng |

---

### 19. **AspNetUserTokens** - Token của User
Lưu trữ các token xác thực.

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| UserId | int (PK, FK) | ID người dùng |
| LoginProvider | string (PK) | Nhà cung cấp |
| Name | string (PK) | Tên token |
| Value | string? | Giá trị token |

---

## C. Bảng Hệ Thống

### 20. **__EFMigrationsHistory** - Lịch Sử Migration
Theo dõi các migration đã áp dụng (do EF Core quản lý).

| Cột | Kiểu | Mô tả |
|-----|------|-------|
| MigrationId | string (PK) | ID migration |
| ProductVersion | string | Phiên bản EF Core |

---

## Database Views (Materialized)

### **vw_DashboardSummary**
Tổng hợp phát thải theo phạm vi và thời gian.

### **vw_TopEmissionSources**
Top 10 nguồn phát thải lớn nhất.

### **vw_EmissionTrends**
Xu hướng phát thải theo tháng.

---

## Indexes Quan Trọng

```sql
-- Tìm kiếm hoạt động theo kỳ
CREATE INDEX IX_Activities_Period ON Activities(Period);

-- Tìm kiếm theo nguồn phát thải
CREATE INDEX IX_Activities_SourceId ON Activities(SourceId);

-- Tìm kiếm phát thải theo phạm vi
CREATE INDEX IX_Emissions_Scope ON Emissions(Scope);

-- Audit logs theo thời gian
CREATE INDEX IX_AuditLogs_Timestamp ON AuditLogs(Timestamp);
```

---

## Tổng Kết Cấu Trúc

### Danh Sách Đầy Đủ 20 Bảng

**Bảng Nghiệp Vụ (14):**
1. Scopes - Phạm vi phát thải
2. Categories - Danh mục
3. EmissionSources - Nguồn phát thải
4. Fuels - Nhiên liệu
5. DataSources - Nguồn dữ liệu
6. Units - Đơn vị đo
7. Activities - Hoạt động
8. Emissions - Phát thải
9. Attachments - Tài liệu đính kèm
10. Verifications - Xác minh
11. Reports - Báo cáo
12. AuditLogs - Nhật ký kiểm toán
13. Users (AspNetUsers) - Người dùng
14. vw_DashboardSummary, vw_TopEmissionSources, vw_EmissionTrends (Views)

**Bảng Identity (5):**
15. AspNetRoles - Vai trò
16. AspNetUserRoles - Phân quyền
17. AspNetUserClaims - Claims người dùng
18. AspNetRoleClaims - Claims vai trò
19. AspNetUserLogins - Đăng nhập ngoài
20. AspNetUserTokens - Token

**Bảng Hệ Thống (1):**
21. __EFMigrationsHistory - Lịch sử migration

---

## Seed Data (Dữ Liệu Mẫu)

Hệ thống tự động khởi tạo:
- 3 Scopes (Scope 1, 2, 3)
- 15+ Categories
- 50+ EmissionSources
- 100+ Fuels với hệ số phát thải
- 5 DataSources
- 10+ Units (lít, kg, kWh, m³, tấn, km, etc.)
- 4 Roles (Admin, Manager, DataEntry, Viewer)
- 1 Admin user (username: admin, password: Admin@123)

---

## Quy Tắc Nghiệp Vụ

1. **Tính toán phát thải tự động:** Khi tạo Activity, hệ thống tự động tính Emission
2. **Audit logging:** Mọi thao tác Create/Update/Delete đều được ghi log
3. **Soft delete:** Không xóa vật lý, chỉ đánh dấu IsActive = false
4. **Versioning:** Fuels có version để theo dõi thay đổi hệ số
5. **Authorization:** Phân quyền theo Role-based access control

---

## Backup & Migration

- **Migrations:** Sử dụng EF Core Migrations
- **Backup:** Khuyến nghị backup hàng ngày
- **Retention:** Giữ AuditLogs tối thiểu 2 năm

---

## Liên Hệ & Hỗ Trợ

Để biết thêm chi tiết về API endpoints và cách sử dụng, xem file `USER_GUIDE.md`.
