# Hướng Dẫn Cài Đặt Đầy Đủ - GHG Emissions Tracking System

## Mục Lục
1. [Cài Đặt Nhanh - Chuyển Máy Production](#cài-đặt-nhanh---chuyển-máy-production) ⚡
2. [Yêu Cầu Hệ Thống](#yêu-cầu-hệ-thống)
3. [Cài Đặt Môi Trường](#cài-đặt-môi-trường)
4. [Cài Đặt Database](#cài-đặt-database)
5. [Cài Đặt Backend](#cài-đặt-backend)
6. [Cài Đặt Frontend](#cài-đặt-frontend)
7. [Chạy Ứng Dụng](#chạy-ứng-dụng)
8. [Xử Lý Lỗi Thường Gặp](#xử-lý-lỗi-thường-gặp)
9. [Deploy Lên IIS](#deploy-lên-iis-internet-information-services)

---

## Cài Đặt Nhanh - Chuyển Máy Production

> **Dành cho:** Chuyển ứng dụng đã chạy sang máy mới, giữ nguyên cấu hình

### Bước 1: Chuẩn Bị Máy Mới

**Cài đặt các phần mềm cần thiết:**

```bash
# 1. Cài .NET 9.0 Hosting Bundle
# Tải: https://dotnet.microsoft.com/download/dotnet/9.0
# File: dotnet-hosting-9.0.x-win.exe

# 2. Cài SQL Server (nếu chưa có)
# Tải: https://www.microsoft.com/sql-server/sql-server-downloads

# 3. Cài IIS (nếu dùng IIS)
# Control Panel → Programs → Turn Windows features on or off → Internet Information Services
```

**Kiểm tra:**
```cmd
dotnet --version
# Phải thấy: 9.0.x
```

### Bước 2: Backup Database Từ Máy Cũ

**Trên máy cũ, mở SSMS:**

```sql
-- Backup database
BACKUP DATABASE GHGEmissions2 
TO DISK = 'C:\Backup\GHGEmissions2.bak'
WITH FORMAT, COMPRESSION;
GO
```

**Copy file backup:**
- Copy file `GHGEmissions2.bak` sang máy mới (qua USB, mạng, v.v.)

### Bước 3: Restore Database Trên Máy Mới

**Trên máy mới, mở SSMS:**

```sql
-- Restore database
RESTORE DATABASE GHGEmissions2
FROM DISK = 'C:\Backup\GHGEmissions2.bak'
WITH REPLACE,
MOVE 'GHGEmissions2' TO 'C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\GHGEmissions2.mdf',
MOVE 'GHGEmissions2_log' TO 'C:\Program Files\Microsoft SQL Server\MSSQL15.SQLEXPRESS\MSSQL\DATA\GHGEmissions2_log.ldf';
GO
```

**Lưu ý:** Đường dẫn có thể khác, kiểm tra trong SSMS → Database Properties → Files

### Bước 4: Copy Source Code

**Copy toàn bộ thư mục project:**
```
Source Code (máy cũ) → USB/Network → Máy mới
```

**Hoặc nếu đã build:**
```
C:\inetpub\wwwroot\GHGEmissionsAPI (máy cũ) → Máy mới
C:\inetpub\wwwroot\GHGEmissionsFrontend (máy cũ) → Máy mới
```

### Bước 5: Cập Nhật Connection String

**Chỉ cần sửa 1 file:** `appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=TÊN_SQL_SERVER_MÁY_MỚI;Database=GHGEmissions2;Integrated Security=true;...",
    "ERPConnect": "Server=192.168.20.201;Database=TEST2024;User Id=query;Password=Query@123;..."
  }
}
```

**Thay đổi:**
- `Server=TÊN_SQL_SERVER_MÁY_MỚI` → Tên SQL Server trên máy mới (thường là `localhost\SQLEXPRESS` hoặc `.`)

### Bước 6: Chạy Ứng Dụng

**Nếu dùng IIS:**

1. Mở IIS Manager (`Win + R` → `inetmgr`)
2. Tạo Application Pool và Website (xem phần [Deploy Lên IIS](#deploy-lên-iis-internet-information-services))
3. Restart IIS: `iisreset`
4. Truy cập: http://localhost:5000/swagger (API) và http://localhost (Frontend)

**Nếu chạy trực tiếp:**

```bash
# Terminal 1 - Backend
cd GHGEmissions.API
dotnet run

# Terminal 2 - Frontend (nếu cần dev mode)
cd ghg-emissions-frontend
npm run dev
```

### Bước 7: Kiểm Tra

- [ ] API chạy được: http://localhost:5000/swagger
- [ ] Frontend chạy được: http://localhost
- [ ] Đăng nhập thành công với admin/Admin@123
- [ ] Dữ liệu hiển thị đúng (từ database đã restore)

### Xử Lý Lỗi Nhanh

**Lỗi kết nối database:**
```bash
# Kiểm tra SQL Server đang chạy
services.msc → Tìm "SQL Server" → Start

# Test connection
sqlcmd -S localhost\SQLEXPRESS -E
```

**Lỗi 502.5 trên IIS:**
```cmd
# Restart IIS
iisreset

# Kiểm tra logs
C:\inetpub\wwwroot\GHGEmissionsAPI\logs\stdout_*.log
```

**Lỗi CORS trên Frontend:**
- Kiểm tra `VITE_API_BASE_URL` trong `.env.production`
- Đảm bảo API đang chạy

---

## Checklist Chuyển Máy Nhanh

- [ ] Cài .NET 9.0 Hosting Bundle trên máy mới
- [ ] Cài SQL Server trên máy mới (hoặc kết nối SQL Server khác)
- [ ] Backup database từ máy cũ
- [ ] Restore database lên máy mới
- [ ] Copy source code/build files sang máy mới
- [ ] Sửa connection string trong appsettings.json
- [ ] Cài IIS và cấu hình (nếu dùng IIS)
- [ ] Test API và Frontend
- [ ] Đăng nhập và kiểm tra dữ liệu

**Thời gian ước tính:** 30-60 phút (tùy tốc độ mạng và kích thước database)

---

---

## Yêu Cầu Hệ Thống

### Phần Cứng Tối Thiểu
- CPU: Intel Core i5 hoặc tương đương
- RAM: 8GB (khuyến nghị 16GB)
- Ổ cứng: 20GB trống
- Kết nối mạng: Để tải packages

### Hệ Điều Hành
- Windows 10/11 (64-bit)
- Windows Server 2016 trở lên
- Hoặc Linux (Ubuntu 20.04+, CentOS 8+)

---

## Cài Đặt Môi Trường

### Bước 1: Cài Đặt .NET 9.0 SDK

**Windows:**

1. Truy cập: https://dotnet.microsoft.com/download/dotnet/9.0
2. Tải "SDK 9.0.x" (x64)
3. Chạy file cài đặt và làm theo hướng dẫn
4. Khởi động lại máy tính

**Kiểm tra cài đặt:**
```bash
dotnet --version
# Kết quả mong đợi: 9.0.x
```

**Linux (Ubuntu/Debian):**
```bash
wget https://dot.net/v1/dotnet-install.sh -O dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 9.0
```

### Bước 2: Cài Đặt SQL Server

**Windows - SQL Server Express (Miễn phí):**

1. Tải SQL Server 2019 Express: https://www.microsoft.com/sql-server/sql-server-downloads
2. Chọn "Basic" installation
3. Chấp nhận license và chọn thư mục cài đặt
4. Đợi cài đặt hoàn tất
5. Ghi nhớ tên server (thường là: `localhost\SQLEXPRESS` hoặc `.\SQLEXPRESS`)

**Cài đặt SQL Server Management Studio (SSMS) - Khuyến nghị:**
1. Tải SSMS: https://aka.ms/ssmsfullsetup
2. Cài đặt và khởi động
3. Kết nối đến server: `localhost\SQLEXPRESS`
4. Authentication: Windows Authentication

**Linux - SQL Server on Linux:**
```bash
# Ubuntu
wget -qO- https://packages.microsoft.com/keys/microsoft.asc | sudo apt-key add -
sudo add-apt-repository "$(wget -qO- https://packages.microsoft.com/config/ubuntu/20.04/mssql-server-2019.list)"
sudo apt-get update
sudo apt-get install -y mssql-server
sudo /opt/mssql/bin/mssql-conf setup
```

### Bước 3: Cài Đặt Node.js

**Windows:**

1. Truy cập: https://nodejs.org/
2. Tải phiên bản LTS (Long Term Support) - hiện tại là 20.x
3. Chạy file cài đặt
4. Chọn "Automatically install necessary tools" nếu được hỏi

**Kiểm tra cài đặt:**
```bash
node --version
# Kết quả mong đợi: v20.x.x

npm --version
# Kết quả mong đợi: 10.x.x
```

**Linux:**
```bash
# Ubuntu/Debian
curl -fsSL https://deb.nodesource.com/setup_20.x | sudo -E bash -
sudo apt-get install -y nodejs
```

### Bước 4: Cài Đặt Git (Tùy chọn nhưng khuyến nghị)

**Windows:**
1. Tải Git: https://git-scm.com/download/win
2. Cài đặt với các tùy chọn mặc định

**Linux:**
```bash
sudo apt-get install git
```

### Bước 5: Cài Đặt Visual Studio Code (Khuyến nghị)

1. Tải VS Code: https://code.visualstudio.com/
2. Cài đặt
3. Cài đặt các extensions hữu ích:
   - C# Dev Kit
   - ESLint
   - Prettier
   - GitLens

---

## Cài Đặt Database

### Bước 1: Tạo Database

**Cách 1: Sử dụng SSMS (Windows)**

1. Mở SQL Server Management Studio
2. Kết nối đến server
3. Chuột phải vào "Databases" → "New Database"
4. Đặt tên: `GHGEmissions2`
5. Click OK

**Cách 2: Sử dụng SQL Script**

```sql
CREATE DATABASE GHGEmissions2;
GO

USE GHGEmissions2;
GO
```

### Bước 2: Cấu Hình SQL Server Authentication (Nếu cần)

**Bật SQL Server Authentication:**

1. Trong SSMS, chuột phải vào Server → Properties
2. Chọn "Security"
3. Chọn "SQL Server and Windows Authentication mode"
4. Click OK
5. Restart SQL Server service

**Tạo user mới:**

```sql
USE master;
GO

CREATE LOGIN ghg_user WITH PASSWORD = 'YourStrongPassword123!';
GO

USE GHGEmissions2;
GO

CREATE USER ghg_user FOR LOGIN ghg_user;
GO

ALTER ROLE db_owner ADD MEMBER ghg_user;
GO
```

### Bước 3: Kiểm Tra Kết Nối

**Test connection string:**

```bash
# Windows
sqlcmd -S localhost\SQLEXPRESS -U ghg_user -P YourStrongPassword123!

# Nếu dùng Windows Authentication
sqlcmd -S localhost\SQLEXPRESS -E
```

---

## Cài Đặt Backend

### Bước 1: Copy Source Code

**Nếu có Git:**
```bash
git clone <repository-url>
cd <project-folder>
```

**Nếu không có Git:**
- Copy toàn bộ thư mục dự án vào máy mới
- Giải nén nếu là file zip

### Bước 2: Cấu Hình Connection String

Mở file `GHGEmissions.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=GHGEmissions2;User Id=ghg_user;Password=YourStrongPassword123!;Encrypt=false;TrustServerCertificate=true;Connection Timeout=30;MultipleActiveResultSets=true;",
    "ERPConnect": "Server=192.168.20.201;Database=TEST2024;User Id=query;Password=Query@123;TrustServerCertificate=true;Connection Timeout=30;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Jwt": {
    "Key": "YourSecretKeyHere_ChangeInProduction_MinimumLength32Characters_MakeItSecure123!",
    "Issuer": "GHGEmissionsAPI",
    "Audience": "GHGEmissionsClient",
    "ExpiryInMinutes": 60
  },
  "FileStorage": {
    "MaxFileSizeMB": 10,
    "AllowedExtensions": [".pdf", ".jpg", ".jpeg", ".png", ".xlsx", ".xls"],
    "StoragePath": "Uploads"
  },
  "ReportsPath": "Reports",
  "Cache": {
    "DefaultExpirationMinutes": 5
  }
}
```

**Lưu ý quan trọng:**
- Thay `localhost\\SQLEXPRESS` bằng tên SQL Server của bạn
- Thay `ghg_user` và `YourStrongPassword123!` bằng thông tin đăng nhập của bạn
- Nếu dùng Windows Authentication, dùng: `Integrated Security=true;` thay vì User Id và Password
- Đổi JWT Key thành chuỗi ngẫu nhiên dài ít nhất 32 ký tự

### Bước 3: Restore NuGet Packages

```bash
cd GHGEmissions.API
dotnet restore
```

### Bước 4: Chạy Database Migrations

```bash
# Từ thư mục gốc của project
cd GHGEmissions.Infrastructure

# Cài đặt EF Core tools nếu chưa có
dotnet tool install --global dotnet-ef

# Chạy migrations
dotnet ef database update --startup-project ../GHGEmissions.API
```

**Nếu gặp lỗi, thử:**
```bash
# Update EF Core tools
dotnet tool update --global dotnet-ef

# Hoặc chạy từ thư mục API
cd ../GHGEmissions.API
dotnet ef database update --project ../GHGEmissions.Infrastructure
```

### Bước 5: Tạo User Admin Mặc Định

Chạy script SQL trong SSMS hoặc sqlcmd:

```sql
USE GHGEmissions2;
GO

-- Script này sẽ được tự động tạo bởi migrations
-- Kiểm tra xem đã có user admin chưa
SELECT * FROM AspNetUsers WHERE UserName = 'admin';
```

Nếu chưa có, chạy script từ `DOCS/scripts/create_admin_user.sql`

### Bước 6: Build Backend

```bash
cd GHGEmissions.API
dotnet build
```

**Kiểm tra build thành công:**
- Không có lỗi (errors)
- Có thể có warnings nhưng không sao

---

## Cài Đặt Frontend

### Bước 1: Install Dependencies

```bash
cd ghg-emissions-frontend
npm install
```

**Nếu gặp lỗi, thử:**
```bash
# Xóa cache và node_modules
rm -rf node_modules package-lock.json
# Hoặc trên Windows
rmdir /s /q node_modules
del package-lock.json

# Install lại
npm install --legacy-peer-deps
```

### Bước 2: Cấu Hình API URL

Tạo/sửa file `.env.development`:

```env
# Development environment variables
VITE_API_BASE_URL=http://localhost:5000/api
```

Tạo/sửa file `.env.production`:

```env
# Production environment variables
VITE_API_BASE_URL=http://YOUR_SERVER_IP:5000/api
```

**Lưu ý:**
- Thay `localhost` bằng IP máy chạy backend nếu frontend và backend ở máy khác nhau
- Port mặc định của backend là 5000

### Bước 3: Kiểm Tra Cấu Hình

Mở file `ghg-emissions-frontend/src/constants/api.ts` để xem cấu hình:

```typescript
export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api';
```

---

## Chạy Ứng Dụng

### Chạy Development Mode

**Bước 1: Chạy Backend**

Mở terminal/command prompt thứ nhất:

```bash
cd GHGEmissions.API
dotnet run
```

**Kết quả mong đợi:**
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
```

**Test backend:**
- Mở browser: http://localhost:5000/swagger
- Bạn sẽ thấy Swagger UI với danh sách APIs

**Bước 2: Chạy Frontend**

Mở terminal/command prompt thứ hai:

```bash
cd ghg-emissions-frontend
npm run dev
```

**Kết quả mong đợi:**
```
  VITE v8.0.x  ready in xxx ms

  ➜  Local:   http://localhost:5173/
  ➜  Network: use --host to expose
  ➜  press h + enter to show help
```

**Bước 3: Truy Cập Ứng Dụng**

1. Mở browser: http://localhost:5173
2. Đăng nhập với:
   - Username: `admin`
   - Password: `Admin@123`

### Chạy Production Mode

**Build Backend:**
```bash
cd GHGEmissions.API
dotnet publish -c Release -o ./publish
```

**Chạy backend production:**
```bash
cd publish
dotnet GHGEmissions.API.dll --urls "http://0.0.0.0:5000"
```

**Build Frontend:**
```bash
cd ghg-emissions-frontend
npm run build
```

**Serve frontend production:**
```bash
# Cài đặt serve
npm install -g serve

# Chạy
serve -s dist -l 3000
```

Hoặc deploy lên IIS theo hướng dẫn trong `DEPLOYMENT_GUIDE.md`

---

## Xử Lý Lỗi Thường Gặp

### Lỗi Backend

#### 1. Không kết nối được database

**Lỗi:**
```
Microsoft.Data.SqlClient.SqlException: A network-related or instance-specific error
```

**Giải pháp:**
- Kiểm tra SQL Server đang chạy:
  ```bash
  # Windows
  services.msc
  # Tìm "SQL Server (SQLEXPRESS)" và start
  ```
- Kiểm tra connection string trong `appsettings.json`
- Kiểm tra firewall không block port 1433
- Enable TCP/IP trong SQL Server Configuration Manager

#### 2. Migration failed

**Lỗi:**
```
Build failed. Use dotnet build to see the errors.
```

**Giải pháp:**
```bash
# Build trước
cd GHGEmissions.API
dotnet build

# Sau đó chạy migration
cd ../GHGEmissions.Infrastructure
dotnet ef database update --startup-project ../GHGEmissions.API
```

#### 3. Port 5000 đã được sử dụng

**Giải pháp:**
```bash
# Chạy trên port khác
dotnet run --urls "http://localhost:5001"
```

Nhớ update `VITE_API_BASE_URL` trong frontend

### Lỗi Frontend

#### 1. npm install failed

**Lỗi:**
```
npm ERR! code ERESOLVE
```

**Giải pháp:**
```bash
npm install --legacy-peer-deps
```

#### 2. API calls failed (CORS error)

**Lỗi trong browser console:**
```
Access to XMLHttpRequest blocked by CORS policy
```

**Giải pháp:**
- Kiểm tra backend đang chạy
- Kiểm tra `VITE_API_BASE_URL` đúng
- Kiểm tra CORS configuration trong `Program.cs`:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ...

app.UseCors("AllowAll");
```

#### 3. Blank page sau khi build

**Giải pháp:**
- Check browser console (F12)
- Kiểm tra `base` trong `vite.config.ts`
- Rebuild:
  ```bash
  rm -rf dist
  npm run build
  ```

### Lỗi Database

#### 1. Login failed for user

**Giải pháp:**
- Kiểm tra username/password trong connection string
- Kiểm tra user có quyền truy cập database
- Thử dùng Windows Authentication:
  ```
  Server=localhost\\SQLEXPRESS;Database=GHGEmissions2;Integrated Security=true;
  ```

#### 2. Database không tồn tại

**Giải pháp:**
```sql
CREATE DATABASE GHGEmissions2;
GO
```

Sau đó chạy lại migrations

---

## Kiểm Tra Hoàn Tất

### Checklist

- [ ] .NET SDK 9.0 đã cài đặt (`dotnet --version`)
- [ ] SQL Server đang chạy
- [ ] Database `GHGEmissions2` đã tạo
- [ ] Node.js đã cài đặt (`node --version`)
- [ ] Backend build thành công (`dotnet build`)
- [ ] Migrations chạy thành công
- [ ] Backend chạy được (http://localhost:5000/swagger)
- [ ] Frontend dependencies đã install
- [ ] Frontend chạy được (http://localhost:5173)
- [ ] Đăng nhập thành công với admin/Admin@123
- [ ] Có thể xem dashboard và các trang khác

### Test Các Chức Năng Cơ Bản

1. **Login:** Đăng nhập với admin/Admin@123
2. **Dashboard:** Xem được biểu đồ và thống kê
3. **Emission Sources:** Xem danh sách nguồn phát thải
4. **Activities:** Thêm/sửa/xóa hoạt động
5. **Reports:** Xuất báo cáo

---

## Tài Liệu Tham Khảo

- [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md) - Hướng dẫn deploy production
- [DATABASE_FINAL_STRUCTURE.md](./DATABASE_FINAL_STRUCTURE.md) - Cấu trúc database
- [SYSTEM_FEATURES_COMPLETE.md](./SYSTEM_FEATURES_COMPLETE.md) - Danh sách tính năng
- [CREATE_TEST_USER_GUIDE.md](./CREATE_TEST_USER_GUIDE.md) - Tạo user test

---

## Hỗ Trợ

Nếu gặp vấn đề không có trong tài liệu:

1. Kiểm tra logs:
   - Backend: `GHGEmissions.API/logs/`
   - Browser console: F12 → Console tab

2. Kiểm tra các service đang chạy:
   - SQL Server
   - Backend API (port 5000)
   - Frontend dev server (port 5173)

3. Restart lại tất cả services và thử lại

---

**Chúc bạn cài đặt thành công! 🎉**


---

## Deploy Lên IIS (Internet Information Services)

### Yêu Cầu Trước Khi Deploy

- Windows Server 2016+ hoặc Windows 10/11 Pro
- IIS đã được cài đặt và kích hoạt
- .NET 9.0 Hosting Bundle
- SQL Server đã cài đặt và cấu hình

### Phần 1: Cài Đặt IIS

#### Bước 1: Kích Hoạt IIS trên Windows

**Windows Server:**

1. Mở Server Manager
2. Click "Add roles and features"
3. Chọn "Role-based or feature-based installation"
4. Chọn server hiện tại
5. Chọn "Web Server (IIS)"
6. Click "Add Features" khi được hỏi
7. Next → Next → Install

**Windows 10/11:**

1. Mở "Control Panel" → "Programs" → "Turn Windows features on or off"
2. Tìm và check "Internet Information Services"
3. Mở rộng và check thêm:
   - Web Management Tools → IIS Management Console
   - World Wide Web Services → Application Development Features → ASP.NET 4.8
   - World Wide Web Services → Common HTTP Features (tất cả)
   - World Wide Web Services → Security (tất cả)
4. Click OK và đợi cài đặt

**Kiểm tra IIS:**
- Mở browser: http://localhost
- Bạn sẽ thấy trang IIS mặc định

#### Bước 2: Cài Đặt .NET 9.0 Hosting Bundle

1. Tải .NET 9.0 Hosting Bundle:
   - Truy cập: https://dotnet.microsoft.com/download/dotnet/9.0
   - Tải "Hosting Bundle" (không phải SDK)
   - File tên: `dotnet-hosting-9.0.x-win.exe`

2. Chạy file cài đặt:
   - Double click file đã tải
   - Chấp nhận license
   - Click Install
   - Đợi hoàn tất

3. **QUAN TRỌNG:** Restart IIS sau khi cài đặt:
   ```cmd
   net stop was /y
   net start w3svc
   ```

**Kiểm tra cài đặt:**
```cmd
dotnet --list-runtimes
```
Phải thấy: `Microsoft.AspNetCore.App 9.0.x`

### Phần 2: Deploy Backend API

#### Bước 1: Build Backend

```bash
cd GHGEmissions.API

# Build Release
dotnet publish -c Release -o C:\inetpub\wwwroot\GHGEmissionsAPI
```

**Hoặc build vào thư mục tạm:**
```bash
dotnet publish -c Release -o ./publish
```
Sau đó copy thư mục `publish` vào `C:\inetpub\wwwroot\GHGEmissionsAPI`

#### Bước 2: Cấu Hình Production Settings

Sửa file `C:\inetpub\wwwroot\GHGEmissionsAPI\appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SQL_SERVER;Database=GHGEmissions2;User Id=ghg_user;Password=YourStrongPassword123!;Encrypt=false;TrustServerCertificate=true;Connection Timeout=30;MultipleActiveResultSets=true;",
    "ERPConnect": "Server=192.168.20.201;Database=TEST2024;User Id=query;Password=Query@123;TrustServerCertificate=true;Connection Timeout=30;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Error"
    }
  },
  "AllowedHosts": "*",
  "Jwt": {
    "Key": "Production_SecureKey_MinimumLength32Characters_ChangeThis_MakeItVerySecure123!",
    "Issuer": "GHGEmissionsAPI",
    "Audience": "GHGEmissionsClient",
    "ExpiryInMinutes": 480
  },
  "FileStorage": {
    "MaxFileSizeMB": 10,
    "AllowedExtensions": [".pdf", ".jpg", ".jpeg", ".png", ".xlsx", ".xls"],
    "StoragePath": "C:\\inetpub\\wwwroot\\GHGEmissionsAPI\\Uploads"
  },
  "ReportsPath": "C:\\inetpub\\wwwroot\\GHGEmissionsAPI\\Reports"
}
```

**Lưu ý:**
- Đổi JWT Key thành chuỗi ngẫu nhiên mạnh
- Sử dụng đường dẫn tuyệt đối cho StoragePath và ReportsPath
- Giảm log level xuống Warning/Error cho production

#### Bước 3: Tạo Application Pool

1. Mở IIS Manager (Win + R → `inetmgr`)
2. Click vào "Application Pools" (bên trái)
3. Click "Add Application Pool..." (bên phải)
4. Cấu hình:
   - Name: `GHGEmissionsAPI`
   - .NET CLR version: `No Managed Code`
   - Managed pipeline mode: `Integrated`
   - Start application pool immediately: ✓
5. Click OK

6. Cấu hình nâng cao cho Application Pool:
   - Chuột phải vào `GHGEmissionsAPI` → Advanced Settings
   - General:
     - Enable 32-Bit Applications: `False`
     - Start Mode: `AlwaysRunning`
   - Process Model:
     - Identity: `ApplicationPoolIdentity` (hoặc custom account nếu cần)
     - Idle Time-out: `0` (không timeout)
   - Recycling:
     - Regular Time Interval: `1740` (29 giờ)
   - Click OK

#### Bước 4: Tạo Website cho API

1. Trong IIS Manager, chuột phải vào "Sites" → "Add Website"
2. Cấu hình:
   - Site name: `GHGEmissionsAPI`
   - Application pool: `GHGEmissionsAPI`
   - Physical path: `C:\inetpub\wwwroot\GHGEmissionsAPI`
   - Binding:
     - Type: `http`
     - IP address: `All Unassigned`
     - Port: `5000`
     - Host name: (để trống hoặc nhập domain)
3. Click OK

#### Bước 5: Cấu Hình Permissions

**Cấp quyền cho Application Pool Identity:**

```cmd
# Mở Command Prompt as Administrator
cd C:\inetpub\wwwroot\GHGEmissionsAPI

# Cấp quyền Full Control
icacls . /grant "IIS AppPool\GHGEmissionsAPI:(OI)(CI)F" /T

# Cấp quyền cho thư mục Uploads và Reports
icacls Uploads /grant "IIS AppPool\GHGEmissionsAPI:(OI)(CI)F" /T
icacls Reports /grant "IIS AppPool\GHGEmissionsAPI:(OI)(CI)F" /T
```

#### Bước 6: Cấu Hình web.config

File `web.config` sẽ được tự động tạo khi publish. Kiểm tra nội dung:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" 
                  arguments=".\GHGEmissions.API.dll" 
                  stdoutLogEnabled="true" 
                  stdoutLogFile=".\logs\stdout" 
                  hostingModel="inprocess">
        <environmentVariables>
          <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
        </environmentVariables>
      </aspNetCore>
      <security>
        <requestFiltering>
          <requestLimits maxAllowedContentLength="10485760" />
        </requestFiltering>
      </security>
    </system.webServer>
  </location>
</configuration>
```

#### Bước 7: Kiểm Tra API

1. Restart IIS:
   ```cmd
   iisreset
   ```

2. Kiểm tra website:
   - Mở browser: http://localhost:5000/swagger
   - Hoặc: http://YOUR_SERVER_IP:5000/swagger

3. Kiểm tra logs nếu có lỗi:
   - `C:\inetpub\wwwroot\GHGEmissionsAPI\logs\stdout_*.log`

### Phần 3: Deploy Frontend

#### Bước 1: Build Frontend

```bash
cd ghg-emissions-frontend

# Cấu hình API URL cho production
# Sửa file .env.production
VITE_API_BASE_URL=http://YOUR_SERVER_IP:5000/api

# Build
npm run build
```

Kết quả: Thư mục `dist` chứa các file đã build

#### Bước 2: Copy Files vào IIS

```cmd
# Copy toàn bộ thư mục dist
xcopy /E /I ghg-emissions-frontend\dist C:\inetpub\wwwroot\GHGEmissionsFrontend
```

#### Bước 3: Cài Đặt URL Rewrite Module

**Tại sao cần:** React Router cần URL Rewrite để hoạt động đúng

1. Tải URL Rewrite Module:
   - https://www.iis.net/downloads/microsoft/url-rewrite
   - Chọn phiên bản phù hợp (x64)
2. Cài đặt
3. Restart IIS

#### Bước 4: Tạo web.config cho Frontend

Tạo file `C:\inetpub\wwwroot\GHGEmissionsFrontend\web.config`:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<configuration>
  <system.webServer>
    <rewrite>
      <rules>
        <rule name="React Routes" stopProcessing="true">
          <match url=".*" />
          <conditions logicalGrouping="MatchAll">
            <add input="{REQUEST_FILENAME}" matchType="IsFile" negate="true" />
            <add input="{REQUEST_FILENAME}" matchType="IsDirectory" negate="true" />
            <add input="{REQUEST_URI}" pattern="^/(api)" negate="true" />
          </conditions>
          <action type="Rewrite" url="/" />
        </rule>
      </rules>
    </rewrite>
    <staticContent>
      <mimeMap fileExtension=".json" mimeType="application/json" />
      <mimeMap fileExtension=".woff" mimeType="application/font-woff" />
      <mimeMap fileExtension=".woff2" mimeType="application/font-woff2" />
      <mimeMap fileExtension=".svg" mimeType="image/svg+xml" />
    </staticContent>
    <httpCompression>
      <dynamicTypes>
        <add mimeType="application/json" enabled="true" />
        <add mimeType="application/javascript" enabled="true" />
      </dynamicTypes>
      <staticTypes>
        <add mimeType="text/css" enabled="true" />
        <add mimeType="application/javascript" enabled="true" />
      </staticTypes>
    </httpCompression>
  </system.webServer>
</configuration>
```

#### Bước 5: Tạo Website cho Frontend

1. Trong IIS Manager, chuột phải vào "Sites" → "Add Website"
2. Cấu hình:
   - Site name: `GHGEmissionsFrontend`
   - Application pool: `DefaultAppPool` (hoặc tạo mới)
   - Physical path: `C:\inetpub\wwwroot\GHGEmissionsFrontend`
   - Binding:
     - Type: `http`
     - IP address: `All Unassigned`
     - Port: `80` (hoặc `8080` nếu port 80 đã dùng)
     - Host name: (để trống hoặc nhập domain)
3. Click OK

#### Bước 6: Kiểm Tra Frontend

1. Mở browser: http://localhost (hoặc http://YOUR_SERVER_IP)
2. Đăng nhập với admin/Admin@123
3. Kiểm tra các chức năng

### Phần 4: Cấu Hình Firewall

#### Mở Port cho API và Frontend

```cmd
# Mở Command Prompt as Administrator

# Mở port 5000 cho API
netsh advfirewall firewall add rule name="GHG API Port 5000" dir=in action=allow protocol=TCP localport=5000

# Mở port 80 cho Frontend
netsh advfirewall firewall add rule name="GHG Frontend Port 80" dir=in action=allow protocol=TCP localport=80

# Nếu dùng HTTPS (port 443)
netsh advfirewall firewall add rule name="GHG HTTPS Port 443" dir=in action=allow protocol=TCP localport=443
```

### Phần 5: Cấu Hình HTTPS (Khuyến nghị)

#### Bước 1: Tạo Self-Signed Certificate (Development)

```powershell
# Mở PowerShell as Administrator
New-SelfSignedCertificate -DnsName "localhost", "YOUR_SERVER_IP" -CertStoreLocation "cert:\LocalMachine\My" -NotAfter (Get-Date).AddYears(5)
```

#### Bước 2: Bind Certificate vào Website

1. Trong IIS Manager, chọn website
2. Click "Bindings..." (bên phải)
3. Click "Add..."
4. Cấu hình:
   - Type: `https`
   - IP address: `All Unassigned`
   - Port: `443`
   - SSL certificate: Chọn certificate vừa tạo
5. Click OK

#### Bước 3: Update Frontend API URL

Sửa `.env.production` và rebuild:
```env
VITE_API_BASE_URL=https://YOUR_SERVER_IP:5000/api
```

### Phần 6: Monitoring và Maintenance

#### Kiểm Tra Logs

**API Logs:**
```
C:\inetpub\wwwroot\GHGEmissionsAPI\logs\
```

**IIS Logs:**
```
C:\inetpub\logs\LogFiles\
```

#### Restart Services

```cmd
# Restart IIS
iisreset

# Restart specific Application Pool
%windir%\system32\inetsrv\appcmd recycle apppool /apppool.name:"GHGEmissionsAPI"

# Stop/Start website
%windir%\system32\inetsrv\appcmd stop site /site.name:"GHGEmissionsAPI"
%windir%\system32\inetsrv\appcmd start site /site.name:"GHGEmissionsAPI"
```

#### Update Application

**Update Backend:**
```bash
# Build mới
cd GHGEmissions.API
dotnet publish -c Release -o ./publish

# Stop website
iisreset /stop

# Copy files (backup trước)
xcopy /E /Y publish\* C:\inetpub\wwwroot\GHGEmissionsAPI\

# Start website
iisreset /start
```

**Update Frontend:**
```bash
# Build mới
cd ghg-emissions-frontend
npm run build

# Copy files
xcopy /E /Y dist\* C:\inetpub\wwwroot\GHGEmissionsFrontend\
```

### Xử Lý Lỗi IIS

#### 1. HTTP Error 500.19 - Internal Server Error

**Nguyên nhân:** web.config không hợp lệ hoặc thiếu module

**Giải pháp:**
- Cài đặt .NET Hosting Bundle
- Kiểm tra syntax web.config
- Restart IIS

#### 2. HTTP Error 502.5 - Process Failure

**Nguyên nhân:** Application không start được

**Giải pháp:**
- Kiểm tra logs: `C:\inetpub\wwwroot\GHGEmissionsAPI\logs\`
- Kiểm tra .NET runtime đã cài đặt
- Kiểm tra permissions
- Test chạy trực tiếp:
  ```cmd
  cd C:\inetpub\wwwroot\GHGEmissionsAPI
  dotnet GHGEmissions.API.dll
  ```

#### 3. HTTP Error 403 - Forbidden

**Nguyên nhân:** Thiếu quyền truy cập

**Giải pháp:**
```cmd
icacls C:\inetpub\wwwroot\GHGEmissionsAPI /grant "IIS AppPool\GHGEmissionsAPI:(OI)(CI)F" /T
```

#### 4. Frontend không load được

**Nguyên nhân:** Thiếu URL Rewrite hoặc web.config

**Giải pháp:**
- Cài đặt URL Rewrite Module
- Kiểm tra web.config có đúng không
- Check browser console (F12) xem lỗi gì

### Checklist Deploy IIS

- [ ] IIS đã cài đặt và chạy
- [ ] .NET 9.0 Hosting Bundle đã cài đặt
- [ ] SQL Server đã cấu hình và database đã tạo
- [ ] Backend đã build và copy vào IIS
- [ ] Application Pool đã tạo và cấu hình
- [ ] Website API đã tạo và chạy (port 5000)
- [ ] Permissions đã cấp cho Application Pool
- [ ] API test thành công (http://localhost:5000/swagger)
- [ ] Frontend đã build và copy vào IIS
- [ ] URL Rewrite Module đã cài đặt
- [ ] web.config cho frontend đã tạo
- [ ] Website Frontend đã tạo và chạy (port 80)
- [ ] Firewall đã mở port 5000 và 80
- [ ] Frontend test thành công và kết nối được API
- [ ] HTTPS đã cấu hình (nếu cần)

---

**Chúc bạn deploy thành công trên IIS! 🚀**
