# Kế Hoạch Triển Khai - Database Schema Migration Bugfix

## Tổng Quan

Bugfix này cập nhật toàn bộ backend .NET API và frontend React TypeScript để khớp với cấu trúc database GHGEmissions2 đã được tối ưu hóa từ 15 bảng xuống 10 bảng. Các thay đổi chính:
- Gộp Emissions + Attachments + Verifications → Activities (13 cột)
- Gộp Scopes + Categories → EmissionCategories (5 cột, thêm ScopeName)
- Tạo bảng Locations mới (6 cột, tách từ EmissionSources)
- Xóa 17 cột không dùng (IsActive, CreatedAt, UpdatedAt)

## Danh Sách Tasks

- [x] 1. Viết test khám phá điều kiện lỗi (Bug Condition Exploration)
  - **Property 1: Fault Condition** - Backend và Frontend Tham Chiếu Schema Cũ
  - **QUAN TRỌNG**: Test này PHẢI FAIL trên code chưa sửa - failure xác nhận lỗi tồn tại
  - **KHÔNG cố gắng sửa test hoặc code khi test fail**
  - **LƯU Ý**: Test này mã hóa hành vi mong đợi - nó sẽ validate fix khi pass sau khi implementation
  - **MỤC TIÊU**: Phát hiện counterexamples chứng minh lỗi tồn tại
  - **Phương Pháp Scoped PBT**: Với lỗi deterministic, scope property đến các trường hợp fail cụ thể để đảm bảo tái tạo được
  - Test implementation chi tiết từ Fault Condition trong design:
    - Backend cố gắng query `DbSet<Emission>` từ ApplicationDbContext (sẽ fail với SqlException "Invalid object name 'Emissions'")
    - Backend cố gắng truy cập `activity.IsActive` hoặc `activity.CreatedAt` (sẽ fail với MissingMemberException)
    - Frontend gọi endpoint `/api/emissions` (sẽ fail với 404/500 error)
    - Backend cố gắng query bảng Attachments riêng biệt (sẽ fail với SqlException)
    - Backend cố gắng sử dụng Activities với 22 cột thay vì 13 cột
    - Backend cố gắng query location data từ EmissionSources thay vì bảng Locations riêng
  - Test assertions phải khớp với Expected Behavior Properties từ design:
    - Hệ thống phải sử dụng cấu trúc 10 bảng mới (Activities, EmissionSources, EmissionCategories, Fuels, Locations, DataSources, Reports, AuditLogs, AspNetUsers, AspNetRoles)
    - Activities phải có đúng 13 cột với AttachmentsJson
    - EmissionCategories phải có 5 cột với ScopeName
    - Locations phải là bảng riêng biệt với 6 cột
  - Chạy test trên code CHƯA SỬA
  - **KẾT QUẢ MONG ĐỢI**: Test FAIL (đúng - chứng minh lỗi tồn tại)
  - Ghi lại counterexamples tìm được để hiểu nguyên nhân gốc rễ
  - Đánh dấu task hoàn thành khi test đã viết, chạy, và failure được ghi lại
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 1.6, 1.7, 1.8_

- [x] 2. Viết property tests bảo toàn (Preservation Tests) - TRƯỚC KHI implement fix
  - **Property 2: Preservation** - Chức Năng Hiện Có Không Thay Đổi
  - **QUAN TRỌNG**: Tuân theo phương pháp observation-first
  - Quan sát hành vi trên code CHƯA SỬA cho các inputs không bị lỗi
  - Viết property-based tests capture các patterns hành vi quan sát được từ Preservation Requirements:
    - Authentication/authorization với AspNetUsers và AspNetRoles hoạt động giống hệt
    - Audit logging với bảng AuditLogs (8 cột) tiếp tục ghi lại các hành động
    - Tính toán phát thải CO2 sử dụng bảng Fuels cho kết quả giống nhau
    - Tạo báo cáo với bảng Reports (7 cột) hoạt động bình thường
    - Tham chiếu nguồn dữ liệu với bảng DataSources (4 cột) không thay đổi
    - Business logic tính toán và validation tạo ra kết quả giống hệt
  - Property-based testing tạo nhiều test cases tự động cho đảm bảo mạnh mẽ hơn
  - Chạy tests trên code CHƯA SỬA
  - **KẾT QUẢ MONG ĐỢI**: Tests PASS (xác nhận hành vi baseline cần bảo toàn)
  - Đánh dấu task hoàn thành khi tests đã viết, chạy, và pass trên code chưa sửa
  - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7_

- [x] 3. Sửa lỗi Database Schema Migration

  - [x] 3.1 Cập nhật Backend Entity Models
    - Cập nhật `Models/Activity.cs`: Giảm từ 22 properties xuống 13 properties
      - Properties: ActivityId, SourceId, FuelId, Quantity, EquipmentName, DataSourceId, CreatedBy, Year, Month, CO2eq, CalculationMethod, AttachmentsJson, LocationId
      - Navigation properties: EmissionSource, Fuel, DataSource, Location, User
    - Xóa các entity cũ: `Emission.cs`, `Attachment.cs`, `Verification.cs`, `Scope.cs`, `Category.cs`
    - Tạo `Models/EmissionCategory.cs` mới với 5 cột: CategoryId, CategoryName, Description, Icon, ScopeName
    - Tạo `Models/Location.cs` mới với 6 cột: LocationId, LocationCode, LocationName, Description, Address, DisplayOrder
    - Cập nhật `Models/EmissionSource.cs`: Xóa location-related properties, thêm CategoryId FK
    - _Bug_Condition: isBugCondition(operation) where operation.referencesTable IN ['Emissions', 'Attachments', 'Verifications', 'Scopes', 'Categories'] OR operation.referencesColumn IN ['IsActive', 'CreatedAt', 'UpdatedAt']_
    - _Expected_Behavior: Hệ thống sử dụng 10 bảng mới với đúng cấu trúc cột_
    - _Preservation: Authentication, audit logging, fuel data, reporting, data sources không thay đổi_
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.7, 2.8_

  - [x] 3.2 Cập nhật Backend DbContext Configuration
    - Xóa DbSets cũ trong `Data/ApplicationDbContext.cs`: Emissions, Attachments, Verifications, Scopes, Categories
    - Thêm/Cập nhật DbSets mới: Activities, EmissionSources, EmissionCategories, Fuels, Locations, DataSources, Reports, AuditLogs
    - Cấu hình Entity Relationships trong OnModelCreating:
      - Activities relationships: EmissionSource, Fuel, DataSource, Location, User
      - EmissionSources relationship: EmissionCategory
      - Configure foreign keys và delete behaviors
    - _Bug_Condition: DbContext tham chiếu đến các bảng không tồn tại_
    - _Expected_Behavior: DbContext map đúng đến 10 bảng mới với relationships đúng_
    - _Preservation: Các bảng không thay đổi (AspNetUsers, AspNetRoles, AuditLogs, Fuels, DataSources, Reports) vẫn hoạt động_
    - _Requirements: 2.1, 2.2, 2.8_

  - [x] 3.3 Cập nhật Backend DTOs (Data Transfer Objects)
    - Tạo `DTOs/ActivityDto.cs` mới với cấu trúc gộp attachments
      - Properties: ActivityId, SourceId, SourceName, FuelId, FuelName, Quantity, EquipmentName, DataSourceId, DataSourceName, CreatedBy, CreatedByName, Year, Month, CO2eq, CalculationMethod, LocationId, LocationName
      - Attachments as List<AttachmentInfo> (deserialized from JSON)
    - Tạo `DTOs/AttachmentInfo.cs`: FileName, FilePath, FileType, FileSize, UploadedAt
    - Xóa DTOs cũ: `EmissionDto.cs`, `AttachmentDto.cs`, `VerificationDto.cs`, `ScopeDto.cs`, `CategoryDto.cs`
    - Tạo `DTOs/EmissionCategoryDto.cs` mới: CategoryId, CategoryName, Description, Icon, ScopeName
    - Tạo `DTOs/LocationDto.cs` mới: LocationId, LocationCode, LocationName, Description, Address, DisplayOrder
    - Cập nhật `DTOs/EmissionSourceDto.cs`: Thêm CategoryId, CategoryName, ScopeName
    - _Bug_Condition: DTOs tham chiếu đến cấu trúc database cũ_
    - _Expected_Behavior: DTOs phản ánh đúng cấu trúc 10 bảng mới_
    - _Preservation: DTOs cho các bảng không thay đổi vẫn hoạt động_
    - _Requirements: 2.1, 2.3, 2.4, 2.5, 2.6, 2.7_

  - [x] 3.4 Cập nhật Backend Controllers
    - Cập nhật `Controllers/ActivitiesController.cs`:
      - GET endpoint: Include relationships, deserialize AttachmentsJson
      - POST endpoint: Serialize attachments thành JSON
      - PUT endpoint: Update với AttachmentsJson
      - DELETE endpoint: Xóa activity và attachments
      - Upload attachment endpoint: Thêm vào AttachmentsJson
      - Delete attachment endpoint: Xóa từ AttachmentsJson
    - Xóa Controllers cũ: `EmissionsController.cs`, `AttachmentsController.cs`, `VerificationsController.cs`, `ScopesController.cs`, `CategoriesController.cs`
    - Tạo `Controllers/EmissionCategoriesController.cs` mới: CRUD cho EmissionCategories
    - Tạo `Controllers/LocationsController.cs` mới: CRUD cho Locations
    - Cập nhật `Controllers/EmissionSourcesController.cs`: Include EmissionCategory với ScopeName
    - _Bug_Condition: Controllers query từ các bảng không tồn tại_
    - _Expected_Behavior: Controllers làm việc với schema mới, xử lý AttachmentsJson_
    - _Preservation: Controllers cho authentication, audit, reporting không thay đổi_
    - _Requirements: 2.1, 2.3, 2.4, 2.6, 2.7, 2.8_

  - [x] 3.5 Cập nhật Backend Services
    - Cập nhật `Services/EmissionCalculationService.cs`:
      - CalculateEmissions method: Làm việc với Activity entity
      - GetEmissionsByScope method: Group by EmissionCategory.ScopeName
    - Cập nhật `Services/AttachmentService.cs`:
      - UploadAttachment method: Lưu vào AttachmentsJson
      - DeleteAttachment method: Xóa từ AttachmentsJson
      - GetAttachments method: Deserialize từ AttachmentsJson
    - Tạo `Services/LocationService.cs` mới: CRUD operations cho Locations
    - Tạo `Services/EmissionCategoryService.cs` mới: Query operations cho EmissionCategories
    - _Bug_Condition: Services sử dụng entities và logic cũ_
    - _Expected_Behavior: Services làm việc với schema mới, xử lý JSON serialization_
    - _Preservation: Calculation logic cho kết quả giống nhau_
    - _Requirements: 2.1, 2.3, 2.6, 2.8, 3.3, 3.6_

  - [x] 3.6 Cập nhật Frontend TypeScript Types/Interfaces
    - Tạo `src/types/Activity.ts` mới:
      - Activity interface: activityId, sourceId, sourceName, fuelId, fuelName, quantity, equipmentName, dataSourceId, dataSourceName, createdBy, createdByName, year, month, co2eq, calculationMethod, locationId, locationName, attachments
      - AttachmentInfo interface: fileName, filePath, fileType, fileSize, uploadedAt
      - CreateActivityRequest interface
    - Xóa types cũ: `Emission.ts`, `Attachment.ts`, `Verification.ts`, `Scope.ts`, `Category.ts`
    - Tạo `src/types/EmissionCategory.ts` mới: categoryId, categoryName, description, icon, scopeName
    - Tạo `src/types/Location.ts` mới: locationId, locationCode, locationName, description, address, displayOrder
    - Cập nhật `src/types/EmissionSource.ts`: Thêm categoryId, categoryName, scopeName
    - _Bug_Condition: Frontend types tham chiếu đến cấu trúc API cũ_
    - _Expected_Behavior: Types khớp với DTOs backend mới_
    - _Preservation: Types cho authentication, audit không thay đổi_
    - _Requirements: 2.5, 2.6_

  - [x] 3.7 Cập nhật Frontend API Services
    - Cập nhật `src/services/activityService.ts`:
      - getActivities(), getActivityById(), createActivity(), updateActivity(), deleteActivity()
      - uploadAttachment(), deleteAttachment()
      - getActivitiesByYear(), getActivitiesByScope()
    - Xóa services cũ: `emissionService.ts`, `attachmentService.ts`, `verificationService.ts`, `scopeService.ts`, `categoryService.ts`
    - Tạo `src/services/emissionCategoryService.ts` mới: getCategories(), getCategoryById(), getCategoriesByScope()
    - Tạo `src/services/locationService.ts` mới: getLocations(), getLocationById()
    - Cập nhật `src/services/emissionSourceService.ts`: Include category và scope information
    - _Bug_Condition: API services gọi endpoints không tồn tại_
    - _Expected_Behavior: Services gọi đúng endpoints mới với DTOs mới_
    - _Preservation: Services cho authentication, user management không thay đổi_
    - _Requirements: 2.5, 2.6_

  - [x] 3.8 Cập nhật Frontend React Components
    - Cập nhật `src/components/ActivityList.tsx`: Sử dụng Activity type mới, hiển thị attachments và location
    - Cập nhật `src/components/ActivityForm.tsx`: Form tạo Activity với file upload cho attachments, location selector
    - Tạo `src/components/AttachmentList.tsx` mới: Hiển thị và quản lý attachments trong Activity
    - Xóa components cũ: `EmissionList.tsx`, `EmissionForm.tsx`, `VerificationList.tsx`
    - Tạo `src/components/EmissionCategoryList.tsx` mới: Hiển thị categories với scope
    - Tạo `src/components/LocationList.tsx` mới: Hiển thị và quản lý locations
    - Cập nhật `src/components/EmissionSourceList.tsx`: Hiển thị category và scope information
    - _Bug_Condition: Components sử dụng types và services cũ_
    - _Expected_Behavior: Components làm việc với schema mới, UI phản ánh cấu trúc mới_
    - _Preservation: UI/UX cho các tính năng không bị ảnh hưởng giữ nguyên_
    - _Requirements: 2.5, 2.6, 3.7_

  - [x] 3.9 Cập nhật Frontend State Management
    - Cập nhật `src/store/activitySlice.ts` (nếu dùng Redux): Làm việc với Activity type mới
      - fetchActivities, createActivity, updateActivity, deleteActivity actions
      - State: activities, selectedActivity, loading, error
    - Xóa slices cũ: `emissionSlice.ts`, `attachmentSlice.ts`, `verificationSlice.ts`
    - Tạo `src/store/emissionCategorySlice.ts` mới (nếu cần)
    - Tạo `src/store/locationSlice.ts` mới (nếu cần)
    - Hoặc cập nhật Context API nếu không dùng Redux
    - _Bug_Condition: State management sử dụng data structures cũ_
    - _Expected_Behavior: State management phản ánh schema mới_
    - _Preservation: State cho authentication, user profile không thay đổi_
    - _Requirements: 2.5, 2.6_

  - [x] 3.10 Xác minh test khám phá điều kiện lỗi giờ pass
    - **Property 1: Expected Behavior** - Backend và Frontend Sử Dụng Schema Mới
    - **QUAN TRỌNG**: Chạy lại test GIỐNG HỆT từ task 1 - KHÔNG viết test mới
    - Test từ task 1 mã hóa hành vi mong đợi
    - Khi test này pass, nó xác nhận hành vi mong đợi được thỏa mãn
    - Chạy bug condition exploration test từ bước 1
    - **KẾT QUẢ MONG ĐỢI**: Test PASS (xác nhận lỗi đã được sửa)
    - _Requirements: Expected Behavior Properties từ design - 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 2.7, 2.8_

  - [x] 3.11 Xác minh preservation tests vẫn pass
    - **Property 2: Preservation** - Chức Năng Hiện Có Không Thay Đổi
    - **QUAN TRỌNG**: Chạy lại tests GIỐNG HỆT từ task 2 - KHÔNG viết tests mới
    - Chạy preservation property tests từ bước 2
    - **KẾT QUẢ MONG ĐỢI**: Tests PASS (xác nhận không có regressions)
    - Xác nhận tất cả tests vẫn pass sau fix (không có regressions)
    - _Requirements: Preservation Requirements từ design - 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7_

- [ ] 4. Checkpoint - Đảm bảo tất cả tests pass
  - Chạy toàn bộ test suite (unit tests, integration tests, property-based tests)
  - Xác minh không có compilation errors hoặc warnings
  - Xác minh API endpoints hoạt động đúng với Postman/Swagger
  - Xác minh frontend UI hiển thị và tương tác đúng
  - Kiểm tra database queries thực thi đúng
  - Hỏi user nếu có câu hỏi phát sinh

## Ghi Chú Quan Trọng

### Thứ Tự Thực Hiện
1. **TRƯỚC TIÊN**: Viết exploration test (task 1) - test sẽ FAIL, đây là điều mong đợi
2. **THỨ HAI**: Viết preservation tests (task 2) - tests sẽ PASS trên code chưa sửa
3. **THỨ BA**: Implement fix (task 3) - cập nhật toàn bộ backend và frontend
4. **THỨ TƯ**: Verify tests (tasks 3.10, 3.11) - exploration test giờ PASS, preservation tests vẫn PASS
5. **CUỐI CÙNG**: Checkpoint (task 4) - đảm bảo mọi thứ hoạt động

### Property-Based Testing
- Task 1 và 2 sử dụng format **Property N:** để enable hover status
- Exploration test (Property 1) xác nhận lỗi tồn tại TRƯỚC khi sửa
- Preservation tests (Property 2) đảm bảo không có regressions
- Property-based testing được khuyến nghị cho preservation vì coverage tốt hơn

### Phạm Vi Thay Đổi
- **Backend**: Entity Models, DbContext, DTOs, Controllers, Services
- **Frontend**: Types, API Services, Components, State Management
- **Không thay đổi**: Authentication, Audit Logging, Fuel Data, Reporting, Data Sources

### Testing Strategy
- Unit tests cho từng component riêng lẻ
- Integration tests cho full flow end-to-end
- Property-based tests cho preservation checking
- Manual testing với Postman/Swagger và UI
