# GHG Emissions Management System

Hệ thống quản lý và theo dõi phát thải khí nhà kính (Greenhouse Gas Emissions) theo chuẩn GHG Protocol.

## Tổng quan

Ứng dụng web quản lý phát thải khí nhà kính với các tính năng:
- Quản lý hoạt động phát thải (Activities)
- Tính toán phát thải CO₂eq tự động
- Phân loại theo 3 Phạm vi (Scopes) của GHG Protocol
- Dashboard và báo cáo trực quan
- Xác minh và kiểm định dữ liệu
- Audit logging đầy đủ

## Công nghệ

### Backend
- **Framework**: ASP.NET Core 9.0
- **Database**: SQL Server
- **ORM**: Entity Framework Core
- **Authentication**: JWT Bearer Token
- **Architecture**: Clean Architecture (Core, Application, Infrastructure, API)

### Frontend
- **Framework**: React 18 + TypeScript
- **UI Library**: Ant Design
- **Charts**: Recharts
- **State Management**: React Context API
- **Build Tool**: Vite

## Cấu trúc Project

```
├── GHGEmissions.API/              # Web API Layer
├── GHGEmissions.Application/      # Application Logic & Validators
├── GHGEmissions.Core/             # Domain Entities & DTOs
├── GHGEmissions.Infrastructure/   # Data Access & Services
├── GHGEmissions.Tests/            # Unit & Integration Tests
├── ghg-emissions-frontend/        # React Frontend
└── Database Scripts/              # SQL Scripts & PowerShell
```

## Cài đặt và Chạy

### Prerequisites
- .NET 9.0 SDK
- SQL Server 2019+
- Node.js 18+
- npm hoặc yarn

### Backend Setup

1. **Restore packages**
```bash
dotnet restore
```

2. **Setup Database**
```powershell
# Rebuild database từ migrations
powershell -ExecutionPolicy Bypass -File rebuild-database-complete.ps1

# Insert sample data
sqlcmd -S 192.168.20.7 -d GHGEmissions -U sa -P "Vpic1@2024" -i insert-missing-data.sql
sqlcmd -S 192.168.20.7 -d GHGEmissions -U sa -P "Vpic1@2024" -i insert-sample-data.sql
```

3. **Run API**
```bash
dotnet run --project GHGEmissions.API
```

API sẽ chạy tại: `http://localhost:5000`

### Frontend Setup

1. **Install dependencies**
```bash
cd ghg-emissions-frontend
npm install
```

2. **Run development server**
```bash
npm run dev
```

Frontend sẽ chạy tại: `http://localhost:5173`

## Tài khoản Demo

| Username | Password | Role |
|----------|----------|------|
| admin | Admin@123 | Quản trị viên |
| manager | Manager@123 | Kiểm định viên |
| dataentry | Data@123 | Nhập liệu viên |
| viewer | Viewer@123 | Nhập liệu viên |

## Database

Xem chi tiết về database setup trong: [README_DATABASE.md](README_DATABASE.md)

### Connection String
```
Server=192.168.20.7;Database=GHGEmissions;User Id=sa;Password=Vpic1@2024;TrustServerCertificate=true
```

## Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true
```

## API Documentation

API endpoints:
- `/api/auth` - Authentication
- `/api/scopes` - Scopes management
- `/api/categories` - Categories management
- `/api/emission-sources` - Emission sources
- `/api/fuels` - Fuels and emission factors
- `/api/activities` - Activities management
- `/api/dashboard` - Dashboard data
- `/api/reports` - Report generation
- `/api/verifications` - Data verification
- `/api/audit-logs` - Audit trail

## Features

### 1. Quản lý Hoạt động Phát thải
- Nhập liệu hoạt động tiêu thụ nhiên liệu/năng lượng
- Tính toán tự động CO₂eq dựa trên emission factors
- Hỗ trợ nhiều loại nhiên liệu và đơn vị

### 2. Dashboard & Báo cáo
- Tổng quan phát thải theo Phạm vi
- Biểu đồ xu hướng theo thời gian
- Top nguồn phát thải lớn nhất
- Export báo cáo PDF/Excel

### 3. Xác minh Dữ liệu
- Workflow xác minh 3 cấp
- Đính kèm chứng từ (hóa đơn, ảnh)
- Ghi chú và lịch sử thay đổi

### 4. Audit Logging
- Theo dõi tất cả thay đổi dữ liệu
- Lưu trữ before/after values
- Truy vết người thực hiện

## GHG Protocol Scopes

- **Scope 1**: Phát thải trực tiếp (đốt cháy cố định, di động, rò rỉ)
- **Scope 2**: Phát thải gián tiếp từ năng lượng mua vào (điện, hơi, nhiệt)
- **Scope 3**: Phát thải gián tiếp khác trong chuỗi giá trị

## License

Proprietary - All rights reserved

## Support

Liên hệ: [email/contact information]
