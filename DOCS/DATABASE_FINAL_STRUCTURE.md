# CẤU TRÚC CSDL CUỐI CÙNG - GHGEmissions2

## 📊 TỔNG QUAN

**Database**: GHGEmissions2  
**Server**: 192.168.20.7  
**Tổng số bảng**: 9 bảng (7 bảng chính + 2 bảng Identity)  
**Tổng số cột**: 43 cột  
**Tổng số Foreign Keys**: 6 FKs  

---

## 📋 DANH SÁCH BẢNG

| # | Tên bảng | Số cột | FKs | Records | Mô tả |
|---|----------|--------|-----|---------|-------|
| 1 | **Activities** | 14 | 5 | ~252 | Hoạt động phát thải (bảng trung tâm) |
| 2 | **EmissionCategories** | 5 | 0 | 24 | Mỗi danh mục là 1 Nguồn phát thải cụ thể (Kèm mã GHG) |
| 3 | **Fuels** | 7 | 0 | 26 | Nhiên liệu, nguyên vật liệu và hệ số phát thải |
| 4 | **Locations** | 6 | 0 | 4 | Địa điểm (Khai Quang, Bá Thiện...) |
| 5 | **DataSources** | 4 | 0 | 5 | Nguồn dữ liệu chứng từ |
| 6 | **Reports** | 7 | 1 | 5 | Báo cáo |
| 7 | **AuditLogs** | 8 | 1 | 6 | Nhật ký audit |
| 8 | **AspNetUsers** | - | - | 4 | Người dùng (Identity) |
| 9 | **AspNetRoles** | - | - | 3 | Vai trò (Identity) |

---

## 🗂️ CHI TIẾT CẤU TRÚC

### 1. Activities (14 cột) - BẢNG TRUNG TÂM
Hoạt động tiêu thụ và phát thải khí nhà kính.

| Cột | Kiểu | Null | Mô tả |
|-----|------|------|-------|
| ActivityId | int | NO | PK - ID hoạt động |
| SourceName | nvarchar(200) | NO | Tên nguồn phát thải tự do/ghi chú |
| CategoryId | int | NO | FK → EmissionCategories (Nguồn chuẩn hóa) |
| FuelId | int | NO | FK → Fuels |
| Quantity | decimal | NO | Số lượng tiêu thụ |
| EquipmentName | nvarchar(300) | NO | Tên thiết bị |
| DataSourceId | int | NO | FK → DataSources |
| CreatedBy | int | NO | FK → AspNetUsers |
| Year | int | NO | Năm |
| Month | int | NO | Tháng |
| CO2eq | decimal | YES | Lượng phát thải CO₂ tương đương (Tấn) |
| CalculationMethod | nvarchar(200) | YES | Phương pháp tính (emission_factor) |
| AttachmentsJson | nvarchar(MAX) | YES | File đính kèm |
| LocationId | int | YES | FK → Locations |

---

### 2. EmissionCategories (5 cột) - MÁP NGUỒN PHÁT THẢI
Được thiết kế lại để mỗi danh mục đại diện trực tiếp cho một Nguồn phát thải cụ thể theo mã GHG, gom nhóm bằng cột Description.

| Cột | Kiểu | Null | Mô tả |
|-----|------|------|-------|
| CategoryId | int | NO | PK - ID danh mục |
| CategoryName | nvarchar(200) | NO | [Mã GHG] Tên nguồn (VD: [GHG-1-02A] Lò nung nhôm) |
| Description | nvarchar(500) | YES | Nhóm phân loại (Đốt cháy cố định, Rò rỉ...) |
| Icon | nvarchar(50) | YES | Icon hiển thị UI |
| ScopeName | nvarchar(50) | NO | Phạm vi (Phạm vi 1, Phạm vi 2, Phạm vi 3) |

---

### 3. Fuels (7 cột) - HỆ SỐ PHÁT THẢI
Các loại nhiên liệu, nguyên vật liệu, hóa chất và dịch vụ sinh ra phát thải.

| Cột | Kiểu | Null | Mô tả |
|-----|------|------|-------|
| FuelId | int | NO | PK - ID nhiên liệu |
| FuelName | nvarchar(200) | NO | Tên (Diesel, Điện, Thép, Nhôm...) |
| Unit | nvarchar(50) | NO | Đơn vị (lít, kg, kWh, km...) |
| EmissionFactor | decimal | NO | Hệ số phát thải định mức |
| SourceReference | nvarchar(500) | YES | Nguồn quy chuẩn (IPCC, EVN, Defra...) |

---

### 4. Locations (6 cột)

| Cột | Kiểu | Null | Mô tả |
|-----|------|------|-------|
| LocationId | int | NO | PK - ID địa điểm |
| LocationCode | nvarchar(50) | NO | Mã địa điểm (KQ, BT) |
| LocationName | nvarchar(200) | NO | Tên địa điểm |

---

### 5. DataSources (4 cột)

| Cột | Kiểu | Null | Mô tả |
|-----|------|------|-------|
| DataSourceId | int | NO | PK |
| SourceName | nvarchar(100) | NO | Hóa đơn, Thống kê ATMT, Đồng hồ đo... |
| ReliabilityLevel | nvarchar(20) | NO | Mức độ tin cậy (high, medium) |

---

## 🔗 FOREIGN KEYS (7 FKs)

### Activities (5 FKs):
1. **CategoryId** → EmissionCategories.CategoryId
2. **FuelId** → Fuels.FuelId
3. **DataSourceId** → DataSources.DataSourceId
4. **LocationId** → Locations.LocationId
5. **CreatedBy** → AspNetUsers.Id

---

## 📈 QUAN HỆ DỮ LIỆU CỐT LÕI

```
EmissionCategories (24) --- Mã GHG & Nhóm
    ↓ CategoryId
Activities (~252) ← TRUNG TÂM (Lưu dữ liệu tiêu thụ hàng tháng)
    ↑ FuelId
Fuels (26) --- Hệ số phát thải

(Kèm theo LocationId, DataSourceId)
```

---

## 🎯 ĐIỂM NỔI BẬT KIẾN TRÚC MỚI (UPDATE 11/03/2026)

### ✅ Tối ưu hóa mô hình Nguồn phát thải:
1. **Xóa bỏ bảng EmissionSources dư thừa**: Thay thế bằng việc sử dụng trực tiếp `EmissionCategories` làm danh mục nguồn.
2. **CategoryName chứa mã GHG**: Dễ dàng ánh xạ và làm báo cáo (VD: `[GHG-1-02A] Lò nung nhôm (Diesel)`).
3. **Tái sử dụng nhóm qua Description**: Phân loại theo "Đốt cháy cố định", "Phát thải rò rỉ", "Vận tải" được đưa vào `Description` của Category.
4. **Tính nhất quán dữ liệu**: CO2eq được quy đổi thống nhất ra **Tấn** (Công thức: `Quantity * EmissionFactor / 1000`).
5. **Lọc dữ liệu an toàn**: Sử dụng `LocationId` thay cho `LocationName` thuần text, loại bỏ triệt để lỗi Encoding Unicode.

**Ngày cập nhật**: 2026-03-11  
**Version**: 2.0 (Kiến trúc chuẩn hóa theo Excel KNK 2025)
