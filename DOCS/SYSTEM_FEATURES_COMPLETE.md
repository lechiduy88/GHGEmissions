# 📋 Hệ thống Quản lý Phát thải Khí nhà kính - Tài liệu Chức năng Đầy đủ

**Tên hệ thống**: GHG Emissions Management System  
**Phiên bản**: 1.0.0  
**Ngày cập nhật**: 29/03/2026  
**Ngôn ngữ hỗ trợ**: Tiếng Việt 🇻🇳 | Tiếng Trung phồn thể 🇹🇼

---

## 📑 Mục lục

1. [Tổng quan Hệ thống](#1-tổng-quan-hệ-thống)
2. [Kiến trúc Hệ thống](#2-kiến-trúc-hệ-thống)
3. [Chức năng Chi tiết](#3-chức-năng-chi-tiết)
4. [Quản lý Người dùng & Phân quyền](#4-quản-lý-người-dùng--phân-quyền)
5. [Tích hợp ERP](#5-tích-hợp-erp)
6. [Báo cáo & Xuất dữ liệu](#6-báo-cáo--xuất-dữ-liệu)
7. [Đa ngôn ngữ (i18n)](#7-đa-ngôn-ngữ-i18n)
8. [Công nghệ Sử dụng](#8-công-nghệ-sử-dụng)

---

## 1. Tổng quan Hệ thống

### 1.1 Giới thiệu
Hệ thống quản lý phát thải khí nhà kính (GHG) cho các cơ sở công nghiệp, giúp:
- Thu thập và quản lý dữ liệu phát thải
- Tính toán lượng CO₂ tương đương theo chuẩn IPCC
- Đồng bộ tự động từ hệ thống ERP
- Báo cáo tuân thủ theo GHG Protocol
- Theo dõi phát thải đa địa điểm

### 1.2 Đối tượng Sử dụng
- **Quản trị viên (Admin)**: Toàn quyền quản lý hệ thống
- **Người nhập liệu**: Nhập và xem dữ liệu phát thải
- **Người xem**: Xem báo cáo và dashboard (tùy chọn)

### 1.3 Phạm vi Quản lý
- **Địa điểm**: Khai Quang, Bá Thiện
- **Phạm vi phát thải**: Scope 1, 2, 3
- **Chu kỳ báo cáo**: Hàng tháng
- **Đơn vị đo**: Tấn CO₂ tương đương (tCO₂e)

---

## 2. Kiến trúc Hệ thống

### 2.1 Kiến trúc Tổng thể
```
┌─────────────────────────────────────────────────────────┐
│                    Frontend (React)                      │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌─────────┐│
│  │Dashboard │  │Activities│  │ ERP Sync │  │ Reports ││
│  └──────────┘  └──────────┘  └──────────┘  └─────────┘│
└─────────────────────────────────────────────────────────┘
                          ↕ HTTP/REST API
┌─────────────────────────────────────────────────────────┐
│              Backend (.NET 9.0 Web API)                  │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐ │
│  │ Controllers  │  │   Services   │  │ Repositories │ │
│  └──────────────┘  └──────────────┘  └──────────────┘ │
└─────────────────────────────────────────────────────────┘
                          ↕ Entity Framework
┌─────────────────────────────────────────────────────────┐
│           Database (SQL Server 2019+)                    │
│  Activities | EmissionCategories | Fuels | Locations    │
└─────────────────────────────────────────────────────────┘
                          ↕ Data Sync
┌─────────────────────────────────────────────────────────┐
│                    ERP System                            │
│  Consumption Data | Material Usage | Fuel Records       │
└─────────────────────────────────────────────────────────┘
```

### 2.2 Clean Architecture
```
┌─────────────────────────────────────────┐
│         GHGEmissions.API                │  ← Presentation Layer
│  - Controllers                          │
│  - Middleware                           │
│  - Configuration                        │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│     GHGEmissions.Application            │  ← Business Logic Layer
│  - Services                             │
│  - Validators (FluentValidation)       │
│  - DTOs & Mappings                      │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│    GHGEmissions.Infrastructure          │  ← Data Access Layer
│  - DbContext                            │
│  - Repositories                         │
│  - Migrations                           │
└─────────────────────────────────────────┘
```

---

## 3. Chức năng Chi tiết

### 3.1 Dashboard (Tổng quan Phát thải)

#### 3.1.1 Mô tả
Trang tổng quan hiển thị thông tin phát thải tổng hợp với biểu đồ và số liệu thống kê.

#### 3.1.2 Tính năng

**Thẻ Tổng hợp (4 thẻ)**:
- Tổng phát thải (tCO₂e)
- Phạm vi 1 - Phát thải trực tiếp
- Phạm vi 2 - Năng lượng gián tiếp
- Phạm vi 3 - Chuỗi giá trị

**Biểu đồ Xu hướng Thời gian**:
- Hiển thị xu hướng phát thải theo tháng/năm
- 3 đường: Scope 1, 2, 3
- Màu sắc động dựa trên tỷ lệ phát thải
- Tooltip chi tiết khi hover

**Biểu đồ Tròn Tỷ lệ**:
- Tỷ lệ phát thải theo phạm vi
- Hiển thị % và giá trị tCO₂e
- Legend tương tác

**Bảng Top 5 Nguồn Phát thải**:
- Xếp hạng nguồn phát thải cao nhất
- Hiển thị: Tên, Phạm vi, Danh mục, Lượng phát thải, Tỷ lệ %
- Icon huy chương cho top 3

**Bộ lọc**:
- Chọn địa điểm (Tất cả/Khai Quang/Bá Thiện)
- Chế độ hiển thị: Tháng hoặc Năm
- Khoảng thời gian: Từ tháng/năm đến tháng/năm
- Validation: Không cho chọn tương lai

#### 3.1.3 Quy tắc Nghiệp vụ
- Dữ liệu tự động refresh khi thay đổi bộ lọc
- Màu sắc động: Phạm vi có phát thải cao nhất → màu đậm nhất
- Hiển thị empty state khi không có dữ liệu
- Tất cả số liệu đã tính sẵn từ backend

---

### 3.2 Phạm vi & Hoạt động Phát thải

#### 3.2.1 Mô tả
Quản lý chi tiết các hoạt động phát thải theo phạm vi và danh mục.

#### 3.2.2 Tính năng

**Hiển thị theo Phạm vi**:
- Nhóm theo Scope 1, 2, 3
- Mỗi scope hiển thị:
  - Tổng phát thải (tCO₂e)
  - Số lượng hoạt động
  - Số danh mục phát thải

**Biểu đồ Phân tích**:
- Biểu đồ tròn: Tỷ trọng phát thải theo GHG code
- Biểu đồ thanh: Phân tích chi tiết từng danh mục

**Danh sách Danh mục**:
- Hiển thị tất cả danh mục phát thải trong scope
- Mỗi danh mục hiển thị:
  - Tên danh mục (GHG code)
  - Tag ERP nếu đồng bộ từ ERP
  - Số lượng hoạt động
  - Tổng phát thải (tCO₂e)
  - Nút "Nhập liệu" (chỉ cho danh mục thủ công)
  - Nút "Xem chi tiết"

**Modal Chi tiết Hoạt động**:
- Bảng danh sách hoạt động trong danh mục
- Cột: Tháng, Danh mục, Nhiên liệu, Lượng tiêu thụ, Địa điểm, Phát thải
- Nút xuất Excel chi tiết (cho danh mục ERP)
- Phân trang và sắp xếp

**Nhập liệu Thủ công**:
- Modal nhập dữ liệu cho danh mục không phải ERP
- Form: Tháng, Năm, Địa điểm, Nhiên liệu, Số lượng, Đơn vị
- Validation đầy đủ
- Tự động tính CO₂e

**Xuất Excel Chi tiết**:
- Hỗ trợ 13 loại nhiên liệu từ ERP:
  - LPG (GHG-1-03)
  - C2H2 (GHG-1-04)
  - Diesel Xe tải (GHG-1-06)
  - Diesel Xe nâng (GHG-1-07)
  - Khí CO2 (GHG-1-08A)
  - Thép NVL (GHG-1-16A)
  - Thép khác (GHG-1-16B)
  - Nhôm (GHG-1-17)
  - Nhựa PVC (GHG-1-18)
  - Nhựa PE (GHG-1-18A3)
  - Phân bón (GHG-1-19)
  - Sơn nước (GHG-1-20A)
  - Sơn bột (GHG-1-20B)
  - Axit H2SO4 (GHG-1-21)

**Bộ lọc**:
- Chọn năm
- Chọn địa điểm
- Lọc theo scope (từ URL parameter)

#### 3.2.3 Quy tắc Nghiệp vụ
- Danh mục ERP: Chỉ xem, không sửa
- Danh mục thủ công: Có thể nhập/sửa/xóa
- Xuất Excel: Yêu cầu đăng nhập
- Dữ liệu tự động refresh sau khi nhập
- Validation: Không cho nhập tháng tương lai

---

### 3.3 Đồng bộ Dữ liệu ERP

#### 3.3.1 Mô tả
Tự động đồng bộ dữ liệu tiêu thụ nhiên liệu và nguyên vật liệu từ hệ thống ERP.

#### 3.3.2 Tính năng

**15 Nút Đồng bộ**:
1. TẤT CẢ DỮ LIỆU - Đồng bộ tất cả loại
2. LPG (GHG-1-03)
3. C2H2 (GHG-1-04)
4. Xe tải (GHG-1-06)
5. Xe nâng (GHG-1-07)
6. Khí CO2 (GHG-1-08A)
7. Thép NVL (GHG-1-16A)
8. Thép khác (GHG-1-16B)
9. Nhôm (GHG-1-17)
10. Nhựa PVC (GHG-1-18)
11. Nhựa PE (GHG-1-18A3)
12. Phân bón (GHG-1-19)
13. Sơn nước (GHG-1-20A)
14. Sơn bột (GHG-1-20B)
15. Axit H2SO4 (GHG-1-21)

**Chọn Tháng Đồng bộ**:
- DatePicker chọn tháng/năm
- Không cho chọn tháng tương lai
- Mặc định: Tháng trước

**Lịch sử Đồng bộ**:
- Timeline hiển thị lịch sử tải dữ liệu
- Mỗi item hiển thị:
  - Loại nhiên liệu
  - Thời gian đồng bộ
  - Trạng thái: Running/Success/Error
  - Kết quả chi tiết (có thể mở rộng)
- Kết quả chi tiết:
  - Tổng số hoạt động
  - Chi tiết theo địa điểm
  - Số lượng và CO₂e

**Trạng thái Đồng bộ**:
- Loading spinner khi đang đồng bộ
- Disable các nút khác khi đang sync
- Thông báo thành công/lỗi
- Tự động cập nhật lịch sử

#### 3.3.3 Quy tắc Nghiệp vụ
- Yêu cầu đăng nhập
- Chỉ đồng bộ dữ liệu đã có trong ERP
- Tự động tính CO₂e khi đồng bộ
- Ghi đè dữ liệu cũ nếu đã tồn tại
- Log tất cả hoạt động đồng bộ

#### 3.3.4 Cấu hình ERP
File: `ERP_Sync_Configuration.json`
- Connection string đến ERP database
- Mapping bảng và cột
- Emission factors cho từng loại nhiên liệu
- Location mapping

---

### 3.4 Quản lý Người dùng

#### 3.4.1 Mô tả
Quản lý tài khoản người dùng và phân quyền truy cập.

#### 3.4.2 Tính năng

**Danh sách Người dùng**:
- Bảng hiển thị tất cả người dùng
- Cột: Tên đăng nhập, Vai trò, Trạng thái, Thao tác
- Phân trang và tìm kiếm
- Chỉ Admin mới truy cập được

**Thêm Người dùng**:
- Form: Tên đăng nhập, Mật khẩu, Vai trò
- Validation:
  - Username: Tối thiểu 3 ký tự, chỉ chữ/số/gạch dưới
  - Password: Tối thiểu 6 ký tự
- Vai trò: Admin hoặc Người nhập liệu

**Sửa Người dùng**:
- Chỉ sửa được vai trò
- Không sửa được username

**Đổi Mật khẩu**:
- Form: Mật khẩu mới, Xác nhận mật khẩu
- Validation: Mật khẩu khớp nhau
- Admin có thể đổi mật khẩu cho bất kỳ user nào

**Bật/Tắt Tài khoản**:
- Switch toggle trạng thái
- Tài khoản bị tắt không thể đăng nhập
- Không xóa hẳn để giữ audit trail

**Xóa Người dùng**:
- Confirm dialog trước khi xóa
- Xóa vĩnh viễn khỏi hệ thống
- Cẩn thận: Không thể khôi phục

#### 3.4.3 Phân quyền
- **Admin**: Toàn quyền
  - Quản lý người dùng
  - Xem tất cả dữ liệu
  - Nhập/sửa/xóa dữ liệu
  - Đồng bộ ERP
  - Xuất báo cáo
  
- **Người nhập liệu**: Quyền hạn chế
  - Xem dashboard
  - Nhập dữ liệu thủ công
  - Xem dữ liệu đã nhập
  - Xuất Excel chi tiết
  - KHÔNG quản lý người dùng

---

### 3.5 Báo cáo

#### 3.5.1 Mô tả
Trang báo cáo (đang phát triển).

#### 3.5.2 Tính năng Dự kiến
- Báo cáo hàng tháng
- Báo cáo hàng quý
- Báo cáo hàng năm
- Báo cáo tùy chỉnh
- Xuất PDF/Excel
- Biểu đồ và phân tích

---

### 3.6 Xác minh Dữ liệu

#### 3.6.1 Mô tả
Trang xác minh (đang phát triển).

#### 3.6.2 Tính năng Dự kiến
- Kiểm tra tính toàn vẹn dữ liệu
- Xác minh tính toán CO₂e
- Audit trail
- Approval workflow

---

## 4. Quản lý Người dùng & Phân quyền

### 4.1 Xác thực (Authentication)
- **Phương thức**: JWT Bearer Token
- **Thời gian hết hạn**: Cấu hình trong appsettings.json
- **Refresh token**: Có hỗ trợ
- **Password hashing**: ASP.NET Core Identity (PBKDF2)

### 4.2 Vai trò (Roles)

| Vai trò | Quyền hạn |
|---------|-----------|
| **Admin** | - Quản lý người dùng (CRUD)<br>- Xem tất cả dữ liệu<br>- Nhập/sửa/xóa hoạt động<br>- Đồng bộ ERP<br>- Xuất báo cáo<br>- Cấu hình hệ thống |
| **Người nhập liệu** | - Xem dashboard<br>- Nhập dữ liệu thủ công<br>- Xem dữ liệu đã nhập<br>- Xuất Excel chi tiết |

### 4.3 Bảo mật
- HTTPS bắt buộc trong production
- CORS được cấu hình chặt chẽ
- SQL Injection prevention (Entity Framework)
- XSS protection (React escaping)
- CSRF protection
- Rate limiting cho API

---

## 5. Tích hợp ERP

### 5.1 Kiến trúc Tích hợp
```
┌─────────────────┐
│   ERP System    │
│  (SQL Server)   │
└────────┬────────┘
         │ SQL Query
         ↓
┌─────────────────┐
│  Sync Service   │
│  (.NET Backend) │
└────────┬────────┘
         │ Transform & Calculate
         ↓
┌─────────────────┐
│ GHG Database    │
│  (Activities)   │
└─────────────────┘
```

### 5.2 Quy trình Đồng bộ

**Bước 1: Truy vấn ERP**
- Kết nối đến ERP database
- Query dữ liệu tiêu thụ theo tháng
- Lọc theo loại nhiên liệu

**Bước 2: Transform Data**
- Mapping từ ERP format sang GHG format
- Chuẩn hóa đơn vị đo
- Validate dữ liệu

**Bước 3: Tính toán CO₂e**
- Áp dụng emission factor
- Tính CO₂ equivalent
- Làm tròn theo quy định

**Bước 4: Lưu Database**
- Kiểm tra trùng lặp
- Upsert (Insert hoặc Update)
- Ghi log

**Bước 5: Trả kết quả**
- Tổng hợp số liệu
- Trả về frontend
- Hiển thị trong lịch sử

### 5.3 Emission Factors

Được cấu hình trong `ERP_Sync_Configuration.json`:

```json
{
  "EmissionFactors": {
    "LPG": {
      "CO2": 2.983,
      "CH4": 0.00001,
      "N2O": 0.0001,
      "Unit": "kg/kg"
    },
    "Diesel": {
      "CO2": 2.68,
      "CH4": 0.00001,
      "N2O": 0.00001,
      "Unit": "kg/liter"
    }
  }
}
```

### 5.4 Danh mục Đồng bộ

| GHG Code | Tên | Loại | Đơn vị | Scope |
|----------|-----|------|--------|-------|
| GHG-1-03 | LPG | Nhiên liệu | kg | 1 |
| GHG-1-04 | C2H2 (Acetylen) | Khí công nghiệp | kg | 1 |
| GHG-1-06 | Diesel Xe tải | Nhiên liệu | lít | 1 |
| GHG-1-07 | Diesel Xe nâng | Nhiên liệu | lít | 1 |
| GHG-1-08A | Khí CO2 | Khí công nghiệp | kg | 1 |
| GHG-1-16A | Thép NVL | Nguyên vật liệu | kg | 3 |
| GHG-1-16B | Thép khác | Nguyên vật liệu | kg | 3 |
| GHG-1-17 | Nhôm | Nguyên vật liệu | kg | 3 |
| GHG-1-18 | Nhựa PVC | Nguyên vật liệu | kg | 3 |
| GHG-1-18A3 | Nhựa PE | Nguyên vật liệu | kg | 3 |
| GHG-1-19 | Phân bón | Hóa chất | kg | 3 |
| GHG-1-20A | Sơn nước | Hóa chất | kg | 3 |
| GHG-1-20B | Sơn bột | Hóa chất | kg | 3 |
| GHG-1-21 | Axit H2SO4 | Hóa chất | kg | 3 |

---

## 6. Báo cáo & Xuất dữ liệu

### 6.1 Xuất Excel Chi tiết

**Các loại hỗ trợ**:
- Chi tiết LPG theo địa điểm
- Chi tiết C2H2 theo địa điểm
- Chi tiết Diesel (xe tải, xe nâng)
- Chi tiết CO2
- Chi tiết nguyên vật liệu (Thép, Nhôm, Nhựa)
- Chi tiết hóa chất (Phân bón, Sơn, Axit)

**Nội dung Excel**:
- Thông tin header: Tháng, Năm, Địa điểm
- Bảng chi tiết:
  - Ngày
  - Mã phiếu/Chứng từ
  - Số lượng
  - Đơn vị
  - Emission factor
  - CO₂e (tấn)
- Tổng cộng
- Công thức tính

### 6.2 Báo cáo Dashboard

**Xuất dữ liệu**:
- Screenshot dashboard
- Xuất biểu đồ dạng hình ảnh
- Copy số liệu

**In ấn**:
- Print-friendly layout
- Tối ưu cho A4
- Bao gồm logo và thông tin công ty

---

## 7. Đa ngôn ngữ (i18n)

### 7.1 Ngôn ngữ Hỗ trợ
- 🇻🇳 **Tiếng Việt** (Mặc định)
- 🇹🇼 **Tiếng Trung phồn thể** (繁體中文)

### 7.2 Phạm vi i18n

**100% được dịch**:
- ✅ Tất cả 8 trang
- ✅ Tất cả menu và navigation
- ✅ Tất cả form và validation
- ✅ Tất cả biểu đồ và bảng
- ✅ Tất cả thông báo và messages
- ✅ Tất cả tooltips và hints

**Tổng số translation keys**: 220+ keys

### 7.3 Tính năng i18n

**Language Switcher**:
- Xuất hiện ở LoginPage (góc trên phải)
- Xuất hiện ở MainLayout header
- Icon cờ quốc gia
- Dropdown chọn ngôn ngữ

**Tự động**:
- Lưu lựa chọn vào localStorage
- Tự động load khi mở lại
- Không cần reload trang
- Tích hợp Ant Design locale
- Tích hợp Day.js locale

**Format**:
- Ngày tháng: DD/MM/YYYY (vi), YYYY/MM/DD (zh)
- Số: 1.234,56 (vi), 1,234.56 (zh)
- Tiền tệ: Theo locale

### 7.4 Cấu trúc Translation

```
src/i18n/
├── config.ts           # i18n configuration
└── locales/
    ├── vi.json         # Vietnamese
    └── zh.json         # Traditional Chinese
```

**Nhóm keys**:
- `common`: Từ chung (loading, error, save, cancel...)
- `auth`: Đăng nhập, xác thực
- `dashboard`: Trang tổng quan
- `menu`: Menu điều hướng
- `activities`: Quản lý hoạt động
- `reports`: Báo cáo
- `users`: Quản lý người dùng
- `validation`: Validation messages
- `erpSync`: Đồng bộ ERP

### 7.5 Sử dụng trong Code

```typescript
import { useTranslation } from 'react-i18next';

const MyComponent = () => {
  const { t } = useTranslation();
  
  return (
    <div>
      <h1>{t('dashboard.title')}</h1>
      <p>{t('dashboard.totalEmissions')}</p>
      <p>{t('activities.totalCount', { count: 10 })}</p>
    </div>
  );
};
```

---

## 8. Công nghệ Sử dụng

### 8.1 Frontend Stack

**Core**:
- React 19.2 + TypeScript
- Vite 8.0 (Build tool)
- React Router DOM 7.13

**UI & Styling**:
- Ant Design 6.3
- CSS Modules
- Responsive design

**State Management**:
- TanStack React Query 5.90
- React Context API
- localStorage

**Charts & Visualization**:
- Recharts 3.7
- Custom chart components

**Internationalization**:
- i18next 23.11.0
- react-i18next 14.1.0

**HTTP & API**:
- Axios 1.13
- JWT token management

**Date & Time**:
- Day.js
- Locale support

### 8.2 Backend Stack

**Core**:
- .NET 9.0
- ASP.NET Core Web API
- C# 12

**Architecture**:
- Clean Architecture
- CQRS pattern (optional)
- Repository pattern

**Database**:
- SQL Server 2019+
- Entity Framework Core 9.0
- Code-first migrations

**Authentication & Security**:
- ASP.NET Core Identity
- JWT Bearer tokens
- Role-based authorization

**Validation**:
- FluentValidation
- Data annotations

**Logging**:
- Serilog
- SQL Server sink
- File sink

**Documentation**:
- Swagger/OpenAPI
- XML comments

**Excel & PDF**:
- EPPlus (Excel)
- ClosedXML (Excel)
- QuestPDF (PDF)

**Charts (Backend)**:
- ScottPlot

### 8.3 Database Schema

**Core Tables**:
```sql
Activities
├── ActivityId (PK)
├── Year
├── Month
├── CategoryId (FK)
├── FuelId (FK)
├── LocationId (FK)
├── Quantity
├── Unit
├── CO2e
├── DataSourceId (FK)
└── CreatedAt

EmissionCategories
├── CategoryId (PK)
├── CategoryName
├── ScopeName
├── DisplayOrder
└── IsActive

Fuels
├── FuelId (PK)
├── FuelName
├── Unit
├── CO2Factor
├── CH4Factor
└── N2OFactor

Locations
├── LocationId (PK)
├── LocationCode
├── LocationName
└── IsActive
```

**Identity Tables**:
```sql
AspNetUsers
AspNetRoles
AspNetUserRoles
AspNetUserClaims
AspNetRoleClaims
```

**Audit Tables**:
```sql
AuditLogs
├── LogId (PK)
├── UserId
├── Action
├── TableName
├── RecordId
├── OldValue
├── NewValue
└── Timestamp
```

### 8.4 API Endpoints

**Authentication**:
- POST `/api/auth/login`
- POST `/api/auth/logout`
- POST `/api/auth/refresh`

**Dashboard**:
- GET `/api/dashboard/summary`
- GET `/api/dashboard/timeseries`
- GET `/api/dashboard/top-sources`

**Activities**:
- GET `/api/activities`
- GET `/api/activities/{id}`
- POST `/api/activities`
- PUT `/api/activities/{id}`
- DELETE `/api/activities/{id}`

**ERP Sync**:
- POST `/api/sync/lpg-data`
- POST `/api/sync/c2h2-data`
- POST `/api/sync/diesel-tai-data`
- POST `/api/sync/all-data`
- GET `/api/sync/export-lpg-detail`

**Users** (Admin only):
- GET `/api/users`
- GET `/api/users/{id}`
- POST `/api/users`
- PUT `/api/users/{id}`
- DELETE `/api/users/{id}`
- POST `/api/users/{id}/change-password`
- POST `/api/users/{id}/toggle-status`

**Locations**:
- GET `/api/locations`

**Emission Categories**:
- GET `/api/emission-categories`

---

## 9. Deployment & Configuration

### 9.1 Environment Variables

**Frontend (.env)**:
```env
VITE_API_BASE_URL=https://api.example.com
VITE_APP_NAME=GHG Emissions System
```

**Backend (appsettings.json)**:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=192.168.20.7;Database=GHGEmissions2;..."
  },
  "JwtSettings": {
    "SecretKey": "...",
    "Issuer": "...",
    "Audience": "...",
    "ExpirationMinutes": 60
  }
}
```

### 9.2 Build & Deploy

**Frontend**:
```bash
npm run build
# Output: dist/
# Deploy to IIS/Nginx/Apache
```

**Backend**:
```bash
dotnet publish -c Release
# Output: bin/Release/net9.0/publish/
# Deploy to IIS/Linux server
```

### 9.3 Database Migration

```bash
# Create migration
dotnet ef migrations add MigrationName

# Update database
dotnet ef database update

# Rollback
dotnet ef database update PreviousMigration
```

---

## 10. Tài liệu Tham khảo

### 10.1 Tài liệu Kỹ thuật
- [I18N Implementation Guide](./I18N_IMPLEMENTATION_GUIDE.md)
- [I18N Complete Status](./I18N_COMPLETE_STATUS.md)
- [Dashboard Fix](./I18N_DASHBOARD_FIX.md)
- [ERP Sync Architecture](./ERP_SYNC_ARCHITECTURE.md)
- [Database Structure](./DATABASE_FINAL_STRUCTURE.md)

### 10.2 Hướng dẫn Sử dụng
- [Data Entry Guide](./DATA_ENTRY_SYSTEM_GUIDE.md)
- [User Creation Guide](./CREATE_TEST_USER_GUIDE.md)
- [Deployment Guide](./DEPLOYMENT_GUIDE.md)

### 10.3 External Links
- [GHG Protocol](https://ghgprotocol.org/)
- [IPCC Guidelines](https://www.ipcc.ch/)
- [React Documentation](https://react.dev/)
- [.NET Documentation](https://docs.microsoft.com/dotnet/)

---

**Tài liệu này được tạo tự động bởi Kiro AI Assistant**  
**Ngày: 29/03/2026**  
**Phiên bản: 1.0.0**
