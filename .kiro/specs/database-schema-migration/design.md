# Thiết Kế Bugfix: Database Schema Migration

## Tổng Quan

Bugfix này cập nhật toàn bộ backend .NET API và frontend React TypeScript để khớp với cấu trúc database GHGEmissions2 đã được tối ưu hóa từ 15 bảng xuống 10 bảng. Chiến lược sửa lỗi tập trung vào việc:

1. **Cập nhật Entity Models**: Thay thế các entity cũ (Emission, Attachment, Verification, Scope, Category) bằng các entity mới (Activities, EmissionCategories, Locations)
2. **Cập nhật DTOs**: Điều chỉnh Data Transfer Objects để phản ánh cấu trúc mới
3. **Cập nhật Controllers & Services**: Sửa đổi business logic để làm việc với schema mới
4. **Cập nhật Frontend Types**: Đồng bộ TypeScript interfaces với DTOs mới
5. **Migration Data Handling**: Xử lý attachments và verifications dưới dạng JSON trong Activities

Cách tiếp cận này đảm bảo tính nhất quán end-to-end từ database → backend → frontend, đồng thời bảo toàn tất cả chức năng hiện có.

## Thuật Ngữ

- **Bug_Condition (C)**: Điều kiện kích hoạt lỗi - khi code backend/frontend tham chiếu đến schema database cũ (15 bảng) không còn tồn tại
- **Property (P)**: Hành vi mong muốn - code phải sử dụng schema database mới (10 bảng) với cấu trúc đã tối ưu
- **Preservation**: Các chức năng hiện có (authentication, audit logging, emission calculation, reporting) phải hoạt động giống hệt như trước
- **Activities**: Bảng trung tâm mới gộp Emissions + Attachments + Verifications (13 cột)
- **EmissionCategories**: Bảng mới gộp Scopes + Categories (5 cột, có ScopeName)
- **Locations**: Bảng master data mới tách từ EmissionSources (6 cột)
- **AttachmentsJson**: Cột nvarchar(MAX) trong Activities lưu trữ file đính kèm dưới dạng JSON array
- **Entity Framework DbContext**: Lớp ApplicationDbContext trong backend quản lý mapping giữa C# entities và database tables


## Chi Tiết Lỗi

### Điều Kiện Lỗi (Fault Condition)

Lỗi xảy ra khi backend hoặc frontend cố gắng tương tác với database sử dụng schema cũ không còn tồn tại. Cụ thể, lỗi xuất hiện khi code tham chiếu đến các bảng đã bị xóa (Emissions, Attachments, Verifications, Scopes, Categories) hoặc các cột đã bị xóa (IsActive, CreatedAt, UpdatedAt).

**Đặc Tả Hình Thức:**
```
FUNCTION isBugCondition(codeOperation)
  INPUT: codeOperation of type DatabaseOperation
  OUTPUT: boolean
  
  RETURN (codeOperation.referencesTable IN ['Emissions', 'Attachments', 'Verifications', 'Scopes', 'Categories'])
         OR (codeOperation.referencesColumn IN ['IsActive', 'CreatedAt', 'UpdatedAt'])
         OR (codeOperation.usesEntity = 'Activities' AND codeOperation.expectsColumnCount = 22)
         OR (codeOperation.usesEntity = 'EmissionCategories' AND codeOperation.expectsColumnCount = 7)
         OR (codeOperation.queriesLocationFrom = 'EmissionSources')
END FUNCTION
```

### Ví Dụ

**Ví dụ 1 - Backend Entity Mapping Lỗi:**
- **Input**: Backend API cố gắng query `DbSet<Emission>` từ ApplicationDbContext
- **Hành vi hiện tại**: EntityFramework báo lỗi "Invalid object name 'Emissions'" vì bảng không tồn tại
- **Hành vi mong đợi**: Backend query `DbSet<Activity>` với 13 cột mới

**Ví dụ 2 - Frontend Type Mismatch:**
- **Input**: Frontend gọi API endpoint `/api/attachments` với AttachmentDto
- **Hành vi hiện tại**: API trả về 404 hoặc 500 error vì endpoint không còn hợp lệ
- **Hành vi mong đợi**: Frontend truy cập attachments qua `/api/activities` với ActivityDto chứa AttachmentsJson

**Ví dụ 3 - Cột Đã Xóa:**
- **Input**: Backend cố gắng truy cập `activity.IsActive` hoặc `activity.CreatedAt`
- **Hành vi hiện tại**: Compilation error hoặc runtime exception vì property không tồn tại
- **Hành vi mong đợi**: Code không tham chiếu đến các cột đã xóa

**Ví dụ 4 - Location Data Access:**
- **Input**: Backend cố gắng lấy location data từ EmissionSources entity
- **Hành vi hiện tại**: Không có location properties trong EmissionSources
- **Hành vi mong đợi**: Backend query bảng Locations riêng biệt với LocationId foreign key


## Hành Vi Mong Đợi

### Yêu Cầu Bảo Toàn (Preservation Requirements)

**Các Hành Vi Không Thay Đổi:**
- Hệ thống authentication/authorization với AspNetUsers và AspNetRoles phải hoạt động giống hệt
- Audit logging với bảng AuditLogs (8 cột) phải tiếp tục ghi lại các hành động
- Tính toán phát thải CO2 sử dụng bảng Fuels và EmissionFactor phải cho kết quả giống nhau
- Tạo báo cáo với bảng Reports (7 cột) phải hoạt động bình thường
- Tham chiếu nguồn dữ liệu với bảng DataSources (4 cột) phải không thay đổi
- Business logic tính toán và validation phải tạo ra kết quả giống hệt
- UI/UX cho các tính năng không bị ảnh hưởng trực tiếp phải giữ nguyên

**Phạm Vi:**
Tất cả các thao tác KHÔNG liên quan đến schema migration (user management, audit logging, fuel data, reporting, data sources) phải hoạt động chính xác như trước. Chỉ các thao tác liên quan đến Activities, EmissionCategories, và Locations mới có thay đổi về cách truy cập dữ liệu.

## Nguyên Nhân Gốc Rễ Giả Thuyết

Dựa trên phân tích lỗi, các nguyên nhân có khả năng cao nhất là:

### 1. **Entity Models Lỗi Thời**
Backend vẫn định nghĩa các entity classes cho các bảng đã bị xóa:
- `Emission.cs` tham chiếu đến bảng Emissions (không tồn tại)
- `Attachment.cs` tham chiếu đến bảng Attachments (không tồn tại)
- `Verification.cs` tham chiếu đến bảng Verifications (không tồn tại)
- `Scope.cs` và `Category.cs` tham chiếu đến các bảng riêng biệt (đã gộp)
- `Activity.cs` có 22 properties thay vì 13 properties mới

### 2. **DbContext Configuration Không Khớp**
ApplicationDbContext vẫn có các DbSet cho entities cũ:
```csharp
public DbSet<Emission> Emissions { get; set; }
public DbSet<Attachment> Attachments { get; set; }
public DbSet<Verification> Verifications { get; set; }
```
Các DbSet này cần được xóa hoặc thay thế bằng DbSet mới.

### 3. **DTOs Không Đồng Bộ**
Data Transfer Objects vẫn phản ánh cấu trúc cũ:
- `EmissionDto` với các properties không còn tồn tại
- `AttachmentDto` và `VerificationDto` riêng biệt thay vì JSON trong ActivityDto
- `ScopeDto` và `CategoryDto` riêng biệt thay vì EmissionCategoryDto gộp

### 4. **Controllers & Services Sử Dụng Logic Cũ**
Controllers và services vẫn thực hiện queries và mappings dựa trên schema cũ:
- `EmissionsController` query từ `_context.Emissions`
- `AttachmentsController` và `VerificationsController` tồn tại riêng
- Services không xử lý AttachmentsJson serialization/deserialization

### 5. **Frontend Types Không Cập Nhật**
TypeScript interfaces và types vẫn tham chiếu đến cấu trúc API cũ:
- `Emission.ts`, `Attachment.ts`, `Verification.ts` interfaces riêng biệt
- API calls đến endpoints không còn tồn tại
- State management với data structures cũ


## Thuộc Tính Đúng Đắn (Correctness Properties)

Property 1: Fault Condition - Backend và Frontend Sử Dụng Schema Mới

_Với mọi_ thao tác database từ backend hoặc API call từ frontend, hệ thống SAU KHI SỬA PHẢI tham chiếu đến cấu trúc 10 bảng mới (Activities, EmissionSources, EmissionCategories, Fuels, Locations, DataSources, Reports, AuditLogs, AspNetUsers, AspNetRoles) với đúng số cột và cấu trúc cho mỗi bảng, và KHÔNG cố gắng truy cập các bảng hoặc cột đã bị xóa.

**Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 2.7, 2.8**

Property 2: Preservation - Chức Năng Hiện Có Không Thay Đổi

_Với mọi_ thao tác KHÔNG liên quan trực tiếp đến schema migration (authentication, audit logging, fuel data management, reporting, data source references), hệ thống SAU KHI SỬA PHẢI tạo ra kết quả và hành vi giống hệt như hệ thống TRƯỚC KHI SỬA, bảo toàn tất cả business logic, tính toán, và trải nghiệm người dùng hiện có.

**Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7**

## Triển Khai Sửa Lỗi

### Các Thay Đổi Cần Thiết

Giả sử phân tích nguyên nhân gốc rễ của chúng ta là đúng, các thay đổi sau đây cần được thực hiện:

### A. Backend - Entity Models (.NET)

**File**: `Models/Activity.cs`

**Thay Đổi Cụ Thể**:
1. **Cập nhật Activity Entity**: Giảm từ 22 properties xuống 13 properties
   ```csharp
   public class Activity
   {
       public int ActivityId { get; set; }
       public int SourceId { get; set; }
       public int FuelId { get; set; }
       public decimal Quantity { get; set; }
       public string EquipmentName { get; set; }
       public int DataSourceId { get; set; }
       public int CreatedBy { get; set; }
       public int Year { get; set; }
       public int Month { get; set; }
       public decimal? CO2eq { get; set; }
       public string? CalculationMethod { get; set; }
       public string? AttachmentsJson { get; set; }
       public int? LocationId { get; set; }
       
       // Navigation properties
       public EmissionSource EmissionSource { get; set; }
       public Fuel Fuel { get; set; }
       public DataSource DataSource { get; set; }
       public Location Location { get; set; }
       public AspNetUser User { get; set; }
   }
   ```

2. **Xóa các Entity cũ**: Xóa hoàn toàn các file:
   - `Models/Emission.cs`
   - `Models/Attachment.cs`
   - `Models/Verification.cs`
   - `Models/Scope.cs`
   - `Models/Category.cs`

3. **Tạo EmissionCategory Entity mới**:
   ```csharp
   public class EmissionCategory
   {
       public int CategoryId { get; set; }
       public string CategoryName { get; set; }
       public string? Description { get; set; }
       public string? Icon { get; set; }
       public string ScopeName { get; set; }
       
       // Navigation property
       public ICollection<EmissionSource> EmissionSources { get; set; }
   }
   ```

4. **Tạo Location Entity mới**:
   ```csharp
   public class Location
   {
       public int LocationId { get; set; }
       public string LocationCode { get; set; }
       public string LocationName { get; set; }
       public string? Description { get; set; }
       public string? Address { get; set; }
       public int DisplayOrder { get; set; }
       
       // Navigation property
       public ICollection<Activity> Activities { get; set; }
   }
   ```

5. **Cập nhật EmissionSource Entity**: Xóa location-related properties, thêm CategoryId FK
   ```csharp
   public class EmissionSource
   {
       public int SourceId { get; set; }
       public string SourceName { get; set; }
       public int CategoryId { get; set; }
       public string? Description { get; set; }
       
       // Navigation properties
       public EmissionCategory EmissionCategory { get; set; }
       public ICollection<Activity> Activities { get; set; }
   }
   ```


### B. Backend - DbContext Configuration

**File**: `Data/ApplicationDbContext.cs`

**Thay Đổi Cụ Thể**:
1. **Xóa DbSets cũ**:
   ```csharp
   // XÓA các dòng này:
   // public DbSet<Emission> Emissions { get; set; }
   // public DbSet<Attachment> Attachments { get; set; }
   // public DbSet<Verification> Verifications { get; set; }
   // public DbSet<Scope> Scopes { get; set; }
   // public DbSet<Category> Categories { get; set; }
   ```

2. **Thêm/Cập nhật DbSets mới**:
   ```csharp
   public DbSet<Activity> Activities { get; set; }
   public DbSet<EmissionSource> EmissionSources { get; set; }
   public DbSet<EmissionCategory> EmissionCategories { get; set; }
   public DbSet<Fuel> Fuels { get; set; }
   public DbSet<Location> Locations { get; set; }
   public DbSet<DataSource> DataSources { get; set; }
   public DbSet<Report> Reports { get; set; }
   public DbSet<AuditLog> AuditLogs { get; set; }
   ```

3. **Cấu hình Entity Relationships trong OnModelCreating**:
   ```csharp
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
       base.OnModelCreating(modelBuilder);
       
       // Activities relationships
       modelBuilder.Entity<Activity>()
           .HasOne(a => a.EmissionSource)
           .WithMany(es => es.Activities)
           .HasForeignKey(a => a.SourceId)
           .OnDelete(DeleteBehavior.Restrict);
           
       modelBuilder.Entity<Activity>()
           .HasOne(a => a.Fuel)
           .WithMany()
           .HasForeignKey(a => a.FuelId)
           .OnDelete(DeleteBehavior.Restrict);
           
       modelBuilder.Entity<Activity>()
           .HasOne(a => a.DataSource)
           .WithMany()
           .HasForeignKey(a => a.DataSourceId)
           .OnDelete(DeleteBehavior.Restrict);
           
       modelBuilder.Entity<Activity>()
           .HasOne(a => a.Location)
           .WithMany(l => l.Activities)
           .HasForeignKey(a => a.LocationId)
           .OnDelete(DeleteBehavior.SetNull);
           
       modelBuilder.Entity<Activity>()
           .HasOne(a => a.User)
           .WithMany()
           .HasForeignKey(a => a.CreatedBy)
           .OnDelete(DeleteBehavior.Restrict);
       
       // EmissionSources relationship
       modelBuilder.Entity<EmissionSource>()
           .HasOne(es => es.EmissionCategory)
           .WithMany(ec => ec.EmissionSources)
           .HasForeignKey(es => es.CategoryId)
           .OnDelete(DeleteBehavior.Restrict);
       
       // Table names (nếu cần explicit mapping)
       modelBuilder.Entity<Activity>().ToTable("Activities");
       modelBuilder.Entity<EmissionCategory>().ToTable("EmissionCategories");
       modelBuilder.Entity<Location>().ToTable("Locations");
   }
   ```


### C. Backend - DTOs (Data Transfer Objects)

**File**: `DTOs/ActivityDto.cs`

**Thay Đổi Cụ Thể**:
1. **Tạo ActivityDto mới** với cấu trúc gộp attachments:
   ```csharp
   public class ActivityDto
   {
       public int ActivityId { get; set; }
       public int SourceId { get; set; }
       public string SourceName { get; set; }
       public int FuelId { get; set; }
       public string FuelName { get; set; }
       public decimal Quantity { get; set; }
       public string EquipmentName { get; set; }
       public int DataSourceId { get; set; }
       public string DataSourceName { get; set; }
       public int CreatedBy { get; set; }
       public string CreatedByName { get; set; }
       public int Year { get; set; }
       public int Month { get; set; }
       public decimal? CO2eq { get; set; }
       public string? CalculationMethod { get; set; }
       public int? LocationId { get; set; }
       public string? LocationName { get; set; }
       
       // Attachments as array (deserialized from JSON)
       public List<AttachmentInfo>? Attachments { get; set; }
   }
   
   public class AttachmentInfo
   {
       public string FileName { get; set; }
       public string FilePath { get; set; }
       public string FileType { get; set; }
       public long FileSize { get; set; }
       public DateTime UploadedAt { get; set; }
   }
   ```

2. **Xóa DTOs cũ**:
   - `DTOs/EmissionDto.cs`
   - `DTOs/AttachmentDto.cs` (nếu tồn tại riêng)
   - `DTOs/VerificationDto.cs`
   - `DTOs/ScopeDto.cs`
   - `DTOs/CategoryDto.cs`

3. **Tạo EmissionCategoryDto mới**:
   ```csharp
   public class EmissionCategoryDto
   {
       public int CategoryId { get; set; }
       public string CategoryName { get; set; }
       public string? Description { get; set; }
       public string? Icon { get; set; }
       public string ScopeName { get; set; }
   }
   ```

4. **Tạo LocationDto mới**:
   ```csharp
   public class LocationDto
   {
       public int LocationId { get; set; }
       public string LocationCode { get; set; }
       public string LocationName { get; set; }
       public string? Description { get; set; }
       public string? Address { get; set; }
       public int DisplayOrder { get; set; }
   }
   ```

5. **Cập nhật EmissionSourceDto**:
   ```csharp
   public class EmissionSourceDto
   {
       public int SourceId { get; set; }
       public string SourceName { get; set; }
       public int CategoryId { get; set; }
       public string CategoryName { get; set; }
       public string ScopeName { get; set; }
       public string? Description { get; set; }
   }
   ```


### D. Backend - Controllers

**File**: `Controllers/ActivitiesController.cs`

**Thay Đổi Cụ Thể**:
1. **Cập nhật GET endpoint** để include relationships và deserialize AttachmentsJson:
   ```csharp
   [HttpGet]
   public async Task<ActionResult<IEnumerable<ActivityDto>>> GetActivities()
   {
       var activities = await _context.Activities
           .Include(a => a.EmissionSource)
               .ThenInclude(es => es.EmissionCategory)
           .Include(a => a.Fuel)
           .Include(a => a.DataSource)
           .Include(a => a.Location)
           .Include(a => a.User)
           .ToListAsync();
       
       var activityDtos = activities.Select(a => new ActivityDto
       {
           ActivityId = a.ActivityId,
           SourceId = a.SourceId,
           SourceName = a.EmissionSource.SourceName,
           FuelId = a.FuelId,
           FuelName = a.Fuel.FuelName,
           Quantity = a.Quantity,
           EquipmentName = a.EquipmentName,
           DataSourceId = a.DataSourceId,
           DataSourceName = a.DataSource.SourceName,
           CreatedBy = a.CreatedBy,
           CreatedByName = a.User.UserName,
           Year = a.Year,
           Month = a.Month,
           CO2eq = a.CO2eq,
           CalculationMethod = a.CalculationMethod,
           LocationId = a.LocationId,
           LocationName = a.Location?.LocationName,
           Attachments = string.IsNullOrEmpty(a.AttachmentsJson) 
               ? null 
               : JsonSerializer.Deserialize<List<AttachmentInfo>>(a.AttachmentsJson)
       }).ToList();
       
       return Ok(activityDtos);
   }
   ```

2. **Cập nhật POST endpoint** để serialize attachments thành JSON:
   ```csharp
   [HttpPost]
   public async Task<ActionResult<ActivityDto>> CreateActivity(ActivityDto activityDto)
   {
       var activity = new Activity
       {
           SourceId = activityDto.SourceId,
           FuelId = activityDto.FuelId,
           Quantity = activityDto.Quantity,
           EquipmentName = activityDto.EquipmentName,
           DataSourceId = activityDto.DataSourceId,
           CreatedBy = activityDto.CreatedBy,
           Year = activityDto.Year,
           Month = activityDto.Month,
           CO2eq = activityDto.CO2eq,
           CalculationMethod = activityDto.CalculationMethod,
           LocationId = activityDto.LocationId,
           AttachmentsJson = activityDto.Attachments != null 
               ? JsonSerializer.Serialize(activityDto.Attachments) 
               : null
       };
       
       _context.Activities.Add(activity);
       await _context.SaveChangesAsync();
       
       return CreatedAtAction(nameof(GetActivity), new { id = activity.ActivityId }, activityDto);
   }
   ```

3. **Xóa Controllers cũ**:
   - `Controllers/EmissionsController.cs`
   - `Controllers/AttachmentsController.cs`
   - `Controllers/VerificationsController.cs`
   - `Controllers/ScopesController.cs`
   - `Controllers/CategoriesController.cs`

4. **Tạo Controllers mới**:
   - `Controllers/EmissionCategoriesController.cs` (CRUD cho EmissionCategories)
   - `Controllers/LocationsController.cs` (CRUD cho Locations)


### E. Backend - Services

**File**: `Services/EmissionCalculationService.cs`

**Thay Đổi Cụ Thể**:
1. **Cập nhật CalculateEmissions method** để làm việc với Activity entity:
   ```csharp
   public async Task<decimal> CalculateEmissions(int activityId)
   {
       var activity = await _context.Activities
           .Include(a => a.Fuel)
           .FirstOrDefaultAsync(a => a.ActivityId == activityId);
       
       if (activity == null)
           throw new NotFoundException("Activity not found");
       
       // Tính toán: Quantity * EmissionFactor
       var co2eq = activity.Quantity * activity.Fuel.EmissionFactor;
       
       // Cập nhật CO2eq vào Activity
       activity.CO2eq = co2eq;
       activity.CalculationMethod = "Direct Calculation";
       await _context.SaveChangesAsync();
       
       return co2eq;
   }
   ```

2. **Cập nhật GetEmissionsByScope method**:
   ```csharp
   public async Task<Dictionary<string, decimal>> GetEmissionsByScope(int year)
   {
       var emissions = await _context.Activities
           .Include(a => a.EmissionSource)
               .ThenInclude(es => es.EmissionCategory)
           .Where(a => a.Year == year && a.CO2eq.HasValue)
           .GroupBy(a => a.EmissionSource.EmissionCategory.ScopeName)
           .Select(g => new { Scope = g.Key, Total = g.Sum(a => a.CO2eq.Value) })
           .ToDictionaryAsync(x => x.Scope, x => x.Total);
       
       return emissions;
   }
   ```

**File**: `Services/AttachmentService.cs`

**Thay Đổi Cụ Thể**:
1. **Cập nhật UploadAttachment method** để lưu vào AttachmentsJson:
   ```csharp
   public async Task<AttachmentInfo> UploadAttachment(int activityId, IFormFile file)
   {
       var activity = await _context.Activities.FindAsync(activityId);
       if (activity == null)
           throw new NotFoundException("Activity not found");
       
       // Lưu file vào disk
       var filePath = await SaveFileToDisk(file);
       
       // Tạo attachment info
       var attachmentInfo = new AttachmentInfo
       {
           FileName = file.FileName,
           FilePath = filePath,
           FileType = file.ContentType,
           FileSize = file.Length,
           UploadedAt = DateTime.UtcNow
       };
       
       // Deserialize existing attachments
       var attachments = string.IsNullOrEmpty(activity.AttachmentsJson)
           ? new List<AttachmentInfo>()
           : JsonSerializer.Deserialize<List<AttachmentInfo>>(activity.AttachmentsJson);
       
       // Add new attachment
       attachments.Add(attachmentInfo);
       
       // Serialize back to JSON
       activity.AttachmentsJson = JsonSerializer.Serialize(attachments);
       await _context.SaveChangesAsync();
       
       return attachmentInfo;
   }
   ```

2. **Cập nhật DeleteAttachment method**:
   ```csharp
   public async Task DeleteAttachment(int activityId, string fileName)
   {
       var activity = await _context.Activities.FindAsync(activityId);
       if (activity == null)
           throw new NotFoundException("Activity not found");
       
       if (string.IsNullOrEmpty(activity.AttachmentsJson))
           throw new NotFoundException("No attachments found");
       
       var attachments = JsonSerializer.Deserialize<List<AttachmentInfo>>(activity.AttachmentsJson);
       var attachment = attachments.FirstOrDefault(a => a.FileName == fileName);
       
       if (attachment == null)
           throw new NotFoundException("Attachment not found");
       
       // Delete file from disk
       DeleteFileFromDisk(attachment.FilePath);
       
       // Remove from list
       attachments.Remove(attachment);
       
       // Update JSON
       activity.AttachmentsJson = attachments.Any() 
           ? JsonSerializer.Serialize(attachments) 
           : null;
       await _context.SaveChangesAsync();
   }
   ```


### F. Frontend - TypeScript Types/Interfaces

**File**: `src/types/Activity.ts`

**Thay Đổi Cụ Thể**:
1. **Tạo Activity interface mới**:
   ```typescript
   export interface Activity {
     activityId: number;
     sourceId: number;
     sourceName: string;
     fuelId: number;
     fuelName: string;
     quantity: number;
     equipmentName: string;
     dataSourceId: number;
     dataSourceName: string;
     createdBy: number;
     createdByName: string;
     year: number;
     month: number;
     co2eq?: number;
     calculationMethod?: string;
     locationId?: number;
     locationName?: string;
     attachments?: AttachmentInfo[];
   }
   
   export interface AttachmentInfo {
     fileName: string;
     filePath: string;
     fileType: string;
     fileSize: number;
     uploadedAt: string;
   }
   
   export interface CreateActivityRequest {
     sourceId: number;
     fuelId: number;
     quantity: number;
     equipmentName: string;
     dataSourceId: number;
     createdBy: number;
     year: number;
     month: number;
     locationId?: number;
     attachments?: AttachmentInfo[];
   }
   ```

2. **Xóa types cũ**:
   - `src/types/Emission.ts`
   - `src/types/Attachment.ts`
   - `src/types/Verification.ts`
   - `src/types/Scope.ts`
   - `src/types/Category.ts`

**File**: `src/types/EmissionCategory.ts`

**Thay Đổi Cụ Thể**:
1. **Tạo EmissionCategory interface mới**:
   ```typescript
   export interface EmissionCategory {
     categoryId: number;
     categoryName: string;
     description?: string;
     icon?: string;
     scopeName: string;
   }
   ```

**File**: `src/types/Location.ts`

**Thay Đổi Cụ Thể**:
1. **Tạo Location interface mới**:
   ```typescript
   export interface Location {
     locationId: number;
     locationCode: string;
     locationName: string;
     description?: string;
     address?: string;
     displayOrder: number;
   }
   ```

**File**: `src/types/EmissionSource.ts`

**Thay Đổi Cụ Thể**:
1. **Cập nhật EmissionSource interface**:
   ```typescript
   export interface EmissionSource {
     sourceId: number;
     sourceName: string;
     categoryId: number;
     categoryName: string;
     scopeName: string;
     description?: string;
   }
   ```


### G. Frontend - API Services

**File**: `src/services/activityService.ts`

**Thay Đổi Cụ Thể**:
1. **Cập nhật API service methods**:
   ```typescript
   import axios from 'axios';
   import { Activity, CreateActivityRequest, AttachmentInfo } from '../types/Activity';
   
   const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api';
   
   export const activityService = {
     // Get all activities
     async getActivities(): Promise<Activity[]> {
       const response = await axios.get<Activity[]>(`${API_BASE_URL}/activities`);
       return response.data;
     },
     
     // Get activity by ID
     async getActivityById(id: number): Promise<Activity> {
       const response = await axios.get<Activity>(`${API_BASE_URL}/activities/${id}`);
       return response.data;
     },
     
     // Create new activity
     async createActivity(activity: CreateActivityRequest): Promise<Activity> {
       const response = await axios.post<Activity>(`${API_BASE_URL}/activities`, activity);
       return response.data;
     },
     
     // Update activity
     async updateActivity(id: number, activity: Partial<Activity>): Promise<Activity> {
       const response = await axios.put<Activity>(`${API_BASE_URL}/activities/${id}`, activity);
       return response.data;
     },
     
     // Delete activity
     async deleteActivity(id: number): Promise<void> {
       await axios.delete(`${API_BASE_URL}/activities/${id}`);
     },
     
     // Upload attachment
     async uploadAttachment(activityId: number, file: File): Promise<AttachmentInfo> {
       const formData = new FormData();
       formData.append('file', file);
       
       const response = await axios.post<AttachmentInfo>(
         `${API_BASE_URL}/activities/${activityId}/attachments`,
         formData,
         {
           headers: { 'Content-Type': 'multipart/form-data' }
         }
       );
       return response.data;
     },
     
     // Delete attachment
     async deleteAttachment(activityId: number, fileName: string): Promise<void> {
       await axios.delete(`${API_BASE_URL}/activities/${activityId}/attachments/${fileName}`);
     },
     
     // Get activities by year
     async getActivitiesByYear(year: number): Promise<Activity[]> {
       const response = await axios.get<Activity[]>(`${API_BASE_URL}/activities/year/${year}`);
       return response.data;
     },
     
     // Get activities by scope
     async getActivitiesByScope(scopeName: string): Promise<Activity[]> {
       const response = await axios.get<Activity[]>(`${API_BASE_URL}/activities/scope/${scopeName}`);
       return response.data;
     }
   };
   ```

2. **Xóa services cũ**:
   - `src/services/emissionService.ts`
   - `src/services/attachmentService.ts`
   - `src/services/verificationService.ts`
   - `src/services/scopeService.ts`
   - `src/services/categoryService.ts`

**File**: `src/services/emissionCategoryService.ts`

**Thay Đổi Cụ Thể**:
1. **Tạo service mới**:
   ```typescript
   import axios from 'axios';
   import { EmissionCategory } from '../types/EmissionCategory';
   
   const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api';
   
   export const emissionCategoryService = {
     async getCategories(): Promise<EmissionCategory[]> {
       const response = await axios.get<EmissionCategory[]>(`${API_BASE_URL}/emissioncategories`);
       return response.data;
     },
     
     async getCategoryById(id: number): Promise<EmissionCategory> {
       const response = await axios.get<EmissionCategory>(`${API_BASE_URL}/emissioncategories/${id}`);
       return response.data;
     },
     
     async getCategoriesByScope(scopeName: string): Promise<EmissionCategory[]> {
       const response = await axios.get<EmissionCategory[]>(`${API_BASE_URL}/emissioncategories/scope/${scopeName}`);
       return response.data;
     }
   };
   ```

**File**: `src/services/locationService.ts`

**Thay Đổi Cụ Thể**:
1. **Tạo service mới**:
   ```typescript
   import axios from 'axios';
   import { Location } from '../types/Location';
   
   const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api';
   
   export const locationService = {
     async getLocations(): Promise<Location[]> {
       const response = await axios.get<Location[]>(`${API_BASE_URL}/locations`);
       return response.data;
     },
     
     async getLocationById(id: number): Promise<Location> {
       const response = await axios.get<Location>(`${API_BASE_URL}/locations/${id}`);
       return response.data;
     }
   };
   ```


### H. Frontend - React Components

**File**: `src/components/ActivityList.tsx`

**Thay Đổi Cụ Thể**:
1. **Cập nhật component để sử dụng Activity type mới**:
   ```typescript
   import React, { useEffect, useState } from 'react';
   import { Activity } from '../types/Activity';
   import { activityService } from '../services/activityService';
   
   export const ActivityList: React.FC = () => {
     const [activities, setActivities] = useState<Activity[]>([]);
     const [loading, setLoading] = useState(true);
     const [error, setError] = useState<string | null>(null);
     
     useEffect(() => {
       loadActivities();
     }, []);
     
     const loadActivities = async () => {
       try {
         setLoading(true);
         const data = await activityService.getActivities();
         setActivities(data);
       } catch (err) {
         setError('Không thể tải danh sách hoạt động');
         console.error(err);
       } finally {
         setLoading(false);
       }
     };
     
     if (loading) return <div>Đang tải...</div>;
     if (error) return <div>Lỗi: {error}</div>;
     
     return (
       <div className="activity-list">
         <h2>Danh Sách Hoạt Động Phát Thải</h2>
         <table>
           <thead>
             <tr>
               <th>ID</th>
               <th>Nguồn Phát Thải</th>
               <th>Nhiên Liệu</th>
               <th>Số Lượng</th>
               <th>Thiết Bị</th>
               <th>Năm</th>
               <th>Tháng</th>
               <th>CO₂eq (kg)</th>
               <th>Địa Điểm</th>
               <th>File Đính Kèm</th>
             </tr>
           </thead>
           <tbody>
             {activities.map(activity => (
               <tr key={activity.activityId}>
                 <td>{activity.activityId}</td>
                 <td>{activity.sourceName}</td>
                 <td>{activity.fuelName}</td>
                 <td>{activity.quantity}</td>
                 <td>{activity.equipmentName}</td>
                 <td>{activity.year}</td>
                 <td>{activity.month}</td>
                 <td>{activity.co2eq?.toFixed(2) || 'N/A'}</td>
                 <td>{activity.locationName || 'N/A'}</td>
                 <td>{activity.attachments?.length || 0} file(s)</td>
               </tr>
             ))}
           </tbody>
         </table>
       </div>
     );
   };
   ```

**File**: `src/components/ActivityForm.tsx`

**Thay Đổi Cụ Thể**:
1. **Cập nhật form để tạo Activity với attachments**:
   ```typescript
   import React, { useState, useEffect } from 'react';
   import { CreateActivityRequest, AttachmentInfo } from '../types/Activity';
   import { activityService } from '../services/activityService';
   import { EmissionSource } from '../types/EmissionSource';
   import { Fuel } from '../types/Fuel';
   import { Location } from '../types/Location';
   
   export const ActivityForm: React.FC = () => {
     const [formData, setFormData] = useState<CreateActivityRequest>({
       sourceId: 0,
       fuelId: 0,
       quantity: 0,
       equipmentName: '',
       dataSourceId: 1,
       createdBy: 1,
       year: new Date().getFullYear(),
       month: new Date().getMonth() + 1,
       attachments: []
     });
     
     const [files, setFiles] = useState<File[]>([]);
     
     const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
       if (e.target.files) {
         setFiles(Array.from(e.target.files));
       }
     };
     
     const handleSubmit = async (e: React.FormEvent) => {
       e.preventDefault();
       
       try {
         // Create activity first
         const activity = await activityService.createActivity(formData);
         
         // Upload attachments if any
         if (files.length > 0) {
           for (const file of files) {
             await activityService.uploadAttachment(activity.activityId, file);
           }
         }
         
         alert('Tạo hoạt động thành công!');
         // Reset form or redirect
       } catch (err) {
         console.error(err);
         alert('Lỗi khi tạo hoạt động');
       }
     };
     
     return (
       <form onSubmit={handleSubmit}>
         {/* Form fields */}
         <div>
           <label>File Đính Kèm:</label>
           <input type="file" multiple onChange={handleFileChange} />
         </div>
         <button type="submit">Tạo Hoạt Động</button>
       </form>
     );
   };
   ```

2. **Xóa components cũ**:
   - `src/components/EmissionList.tsx`
   - `src/components/EmissionForm.tsx`
   - `src/components/AttachmentList.tsx`
   - `src/components/VerificationList.tsx`


### I. Frontend - State Management (nếu sử dụng Redux/Context)

**File**: `src/store/activitySlice.ts` (nếu dùng Redux Toolkit)

**Thay Đổi Cụ Thể**:
1. **Cập nhật slice để làm việc với Activity type mới**:
   ```typescript
   import { createSlice, createAsyncThunk, PayloadAction } from '@reduxjs/toolkit';
   import { Activity } from '../types/Activity';
   import { activityService } from '../services/activityService';
   
   interface ActivityState {
     activities: Activity[];
     selectedActivity: Activity | null;
     loading: boolean;
     error: string | null;
   }
   
   const initialState: ActivityState = {
     activities: [],
     selectedActivity: null,
     loading: false,
     error: null
   };
   
   export const fetchActivities = createAsyncThunk(
     'activities/fetchAll',
     async () => {
       return await activityService.getActivities();
     }
   );
   
   export const createActivity = createAsyncThunk(
     'activities/create',
     async (activity: CreateActivityRequest) => {
       return await activityService.createActivity(activity);
     }
   );
   
   const activitySlice = createSlice({
     name: 'activities',
     initialState,
     reducers: {
       setSelectedActivity: (state, action: PayloadAction<Activity | null>) => {
         state.selectedActivity = action.payload;
       }
     },
     extraReducers: (builder) => {
       builder
         .addCase(fetchActivities.pending, (state) => {
           state.loading = true;
           state.error = null;
         })
         .addCase(fetchActivities.fulfilled, (state, action) => {
           state.loading = false;
           state.activities = action.payload;
         })
         .addCase(fetchActivities.rejected, (state, action) => {
           state.loading = false;
           state.error = action.error.message || 'Lỗi khi tải activities';
         });
     }
   });
   
   export const { setSelectedActivity } = activitySlice.actions;
   export default activitySlice.reducer;
   ```

2. **Xóa slices cũ**:
   - `src/store/emissionSlice.ts`
   - `src/store/attachmentSlice.ts`
   - `src/store/verificationSlice.ts`


## Chiến Lược Kiểm Thử

### Phương Pháp Validation

Chiến lược kiểm thử tuân theo phương pháp hai giai đoạn: đầu tiên, phát hiện các counterexamples chứng minh lỗi trên code CHƯA SỬA, sau đó xác minh fix hoạt động đúng và bảo toàn hành vi hiện có.

### Exploratory Fault Condition Checking

**Mục Tiêu**: Phát hiện counterexamples chứng minh lỗi TRƯỚC KHI implement fix. Xác nhận hoặc bác bỏ phân tích nguyên nhân gốc rễ. Nếu bác bỏ, cần phân tích lại.

**Kế Hoạch Kiểm Thử**: Viết tests mô phỏng các thao tác database và API calls sử dụng schema cũ. Chạy tests trên code CHƯA SỬA để quan sát failures và hiểu rõ nguyên nhân gốc rễ.

**Test Cases**:

1. **Backend Entity Query Test**: Cố gắng query `DbSet<Emission>` từ ApplicationDbContext (sẽ fail trên code chưa sửa)
   ```csharp
   [Fact]
   public async Task QueryEmissions_ShouldFail_WhenTableDoesNotExist()
   {
       // Arrange
       var context = new ApplicationDbContext(options);
       
       // Act & Assert
       await Assert.ThrowsAsync<SqlException>(async () => 
       {
           var emissions = await context.Emissions.ToListAsync();
       });
   }
   ```

2. **Backend Column Access Test**: Cố gắng truy cập `activity.IsActive` hoặc `activity.CreatedAt` (sẽ fail trên code chưa sửa)
   ```csharp
   [Fact]
   public void AccessDeletedColumn_ShouldFail_WhenColumnDoesNotExist()
   {
       // Arrange
       var activity = new Activity();
       
       // Act & Assert
       Assert.Throws<MissingMemberException>(() => 
       {
           var isActive = activity.IsActive; // Property không tồn tại
       });
   }
   ```

3. **Frontend API Call Test**: Gọi endpoint `/api/emissions` (sẽ fail trên code chưa sửa)
   ```typescript
   test('should fail when calling old emissions endpoint', async () => {
     await expect(
       axios.get('/api/emissions')
     ).rejects.toThrow();
   });
   ```

4. **Attachment Handling Test**: Cố gắng query bảng Attachments riêng biệt (sẽ fail trên code chưa sửa)
   ```csharp
   [Fact]
   public async Task QueryAttachments_ShouldFail_WhenTableDoesNotExist()
   {
       var context = new ApplicationDbContext(options);
       await Assert.ThrowsAsync<SqlException>(async () => 
       {
           var attachments = await context.Attachments.ToListAsync();
       });
   }
   ```

**Expected Counterexamples**:
- EntityFramework báo lỗi "Invalid object name" cho các bảng đã xóa
- Compilation errors cho các properties không tồn tại
- API 404/500 errors cho endpoints cũ
- Nguyên nhân có thể: entity models lỗi thời, DbContext không đồng bộ, DTOs không khớp

### Fix Checking

**Mục Tiêu**: Xác minh rằng với mọi thao tác database nơi điều kiện lỗi xảy ra (tham chiếu schema cũ), hệ thống sau khi sửa tạo ra hành vi mong đợi (sử dụng schema mới).

**Pseudocode:**
```
FOR ALL operation WHERE isBugCondition(operation) DO
  result := executeOperation_fixed(operation)
  ASSERT expectedBehavior(result)
END FOR
```

**Test Cases**:

1. **Backend Activity CRUD Test**: Xác minh CRUD operations trên Activities với 13 cột
   ```csharp
   [Fact]
   public async Task CreateActivity_ShouldSucceed_WithNewSchema()
   {
       // Arrange
       var context = new ApplicationDbContext(options);
       var activity = new Activity
       {
           SourceId = 1,
           FuelId = 1,
           Quantity = 100,
           EquipmentName = "Test Equipment",
           DataSourceId = 1,
           CreatedBy = 1,
           Year = 2024,
           Month = 1,
           LocationId = 1,
           AttachmentsJson = "[{\"fileName\":\"test.pdf\"}]"
       };
       
       // Act
       context.Activities.Add(activity);
       await context.SaveChangesAsync();
       
       // Assert
       var saved = await context.Activities.FindAsync(activity.ActivityId);
       Assert.NotNull(saved);
       Assert.Equal(13, typeof(Activity).GetProperties().Length); // 13 properties
   }
   ```

2. **Backend EmissionCategory Query Test**: Xác minh query EmissionCategories với ScopeName
   ```csharp
   [Fact]
   public async Task QueryEmissionCategories_ShouldSucceed_WithScopeName()
   {
       var context = new ApplicationDbContext(options);
       var categories = await context.EmissionCategories
           .Where(c => c.ScopeName == "Phạm vi 1")
           .ToListAsync();
       
       Assert.NotEmpty(categories);
       Assert.All(categories, c => Assert.NotNull(c.ScopeName));
   }
   ```

3. **Backend Location Query Test**: Xác minh query Locations riêng biệt
   ```csharp
   [Fact]
   public async Task QueryLocations_ShouldSucceed_AsIndependentTable()
   {
       var context = new ApplicationDbContext(options);
       var locations = await context.Locations.ToListAsync();
       
       Assert.NotEmpty(locations);
       Assert.All(locations, l => 
       {
           Assert.NotNull(l.LocationCode);
           Assert.NotNull(l.LocationName);
       });
   }
   ```

4. **Frontend Activity API Test**: Xác minh API calls với ActivityDto mới
   ```typescript
   test('should successfully fetch activities with new schema', async () => {
     const activities = await activityService.getActivities();
     
     expect(activities).toBeDefined();
     expect(activities.length).toBeGreaterThan(0);
     expect(activities[0]).toHaveProperty('activityId');
     expect(activities[0]).toHaveProperty('attachments');
   });
   ```

5. **Attachment JSON Handling Test**: Xác minh attachments được serialize/deserialize đúng
   ```csharp
   [Fact]
   public async Task HandleAttachments_ShouldSucceed_AsJsonInActivity()
   {
       var context = new ApplicationDbContext(options);
       var attachments = new List<AttachmentInfo>
       {
           new AttachmentInfo { FileName = "test.pdf", FilePath = "/uploads/test.pdf" }
       };
       
       var activity = new Activity
       {
           // ... other properties
           AttachmentsJson = JsonSerializer.Serialize(attachments)
       };
       
       context.Activities.Add(activity);
       await context.SaveChangesAsync();
       
       var saved = await context.Activities.FindAsync(activity.ActivityId);
       var deserializedAttachments = JsonSerializer.Deserialize<List<AttachmentInfo>>(saved.AttachmentsJson);
       
       Assert.Single(deserializedAttachments);
       Assert.Equal("test.pdf", deserializedAttachments[0].FileName);
   }
   ```


### Preservation Checking

**Mục Tiêu**: Xác minh rằng với mọi thao tác KHÔNG liên quan đến schema migration (authentication, audit logging, fuel data, reporting), hệ thống sau khi sửa tạo ra kết quả giống hệt hệ thống trước khi sửa.

**Pseudocode:**
```
FOR ALL operation WHERE NOT isBugCondition(operation) DO
  ASSERT executeOperation_original(operation) = executeOperation_fixed(operation)
END FOR
```

**Phương Pháp Kiểm Thử**: Property-based testing được khuyến nghị cho preservation checking vì:
- Tự động tạo nhiều test cases trên toàn bộ input domain
- Phát hiện edge cases mà unit tests thủ công có thể bỏ sót
- Cung cấp đảm bảo mạnh mẽ rằng hành vi không thay đổi cho tất cả inputs không bị lỗi

**Kế Hoạch Kiểm Thử**: Quan sát hành vi trên code CHƯA SỬA trước cho các chức năng không bị ảnh hưởng, sau đó viết property-based tests để capture hành vi đó.

**Test Cases**:

1. **Authentication Preservation**: Xác minh login/register tiếp tục hoạt động
   ```csharp
   [Fact]
   public async Task UserAuthentication_ShouldRemainUnchanged()
   {
       // Arrange
       var userManager = GetUserManager();
       var user = new AspNetUser { UserName = "testuser", Email = "test@example.com" };
       
       // Act
       var result = await userManager.CreateAsync(user, "Password123!");
       
       // Assert
       Assert.True(result.Succeeded);
       var savedUser = await userManager.FindByNameAsync("testuser");
       Assert.NotNull(savedUser);
   }
   ```

2. **Audit Logging Preservation**: Xác minh audit logs tiếp tục ghi đúng
   ```csharp
   [Fact]
   public async Task AuditLogging_ShouldRemainUnchanged()
   {
       var context = new ApplicationDbContext(options);
       var auditLog = new AuditLog
       {
           UserId = 1,
           Action = "CREATE",
           TableName = "Activities",
           RecordId = 1,
           Changes = "{\"field\":\"value\"}",
           Timestamp = DateTime.UtcNow
       };
       
       context.AuditLogs.Add(auditLog);
       await context.SaveChangesAsync();
       
       var saved = await context.AuditLogs.FindAsync(auditLog.LogId);
       Assert.NotNull(saved);
       Assert.Equal(8, typeof(AuditLog).GetProperties().Length); // 8 cột không đổi
   }
   ```

3. **Emission Calculation Preservation**: Xác minh tính toán CO2 cho kết quả giống nhau
   ```csharp
   [Theory]
   [InlineData(100, 2.5, 250)]  // quantity * emissionFactor = expected CO2eq
   [InlineData(50, 3.0, 150)]
   [InlineData(200, 1.5, 300)]
   public async Task EmissionCalculation_ShouldProduceSameResults(
       decimal quantity, decimal emissionFactor, decimal expectedCO2eq)
   {
       // Arrange
       var service = new EmissionCalculationService(context);
       var activity = CreateTestActivity(quantity, emissionFactor);
       
       // Act
       var result = await service.CalculateEmissions(activity.ActivityId);
       
       // Assert
       Assert.Equal(expectedCO2eq, result);
   }
   ```

4. **Fuel Data Access Preservation**: Xác minh truy cập Fuels không thay đổi
   ```csharp
   [Fact]
   public async Task FuelDataAccess_ShouldRemainUnchanged()
   {
       var context = new ApplicationDbContext(options);
       var fuels = await context.Fuels.ToListAsync();
       
       Assert.NotEmpty(fuels);
       Assert.All(fuels, f => 
       {
           Assert.NotNull(f.FuelName);
           Assert.NotNull(f.Unit);
           Assert.True(f.EmissionFactor > 0);
       });
   }
   ```

5. **Report Generation Preservation**: Xác minh tạo báo cáo tiếp tục hoạt động
   ```csharp
   [Fact]
   public async Task ReportGeneration_ShouldRemainUnchanged()
   {
       var context = new ApplicationDbContext(options);
       var report = new Report
       {
           Title = "Test Report",
           Period = "2024-Q1",
           GeneratedBy = 1,
           FilePath = "/reports/test.pdf",
           Format = "PDF"
       };
       
       context.Reports.Add(report);
       await context.SaveChangesAsync();
       
       var saved = await context.Reports.FindAsync(report.ReportId);
       Assert.NotNull(saved);
       Assert.Equal(7, typeof(Report).GetProperties().Length); // 7 cột không đổi
   }
   ```

6. **DataSource Reference Preservation**: Xác minh tham chiếu DataSources không đổi
   ```csharp
   [Fact]
   public async Task DataSourceReference_ShouldRemainUnchanged()
   {
       var context = new ApplicationDbContext(options);
       var dataSources = await context.DataSources.ToListAsync();
       
       Assert.NotEmpty(dataSources);
       Assert.All(dataSources, ds => 
       {
           Assert.NotNull(ds.SourceName);
           Assert.NotNull(ds.ReliabilityLevel);
       });
   }
   ```

7. **Property-Based Test - Business Logic Preservation**:
   ```csharp
   [Property]
   public Property BusinessLogic_ShouldProduceSameResults_ForNonMigratedOperations()
   {
       return Prop.ForAll(
           Arb.Generate<int>().Where(year => year >= 2020 && year <= 2030),
           async (year) =>
           {
               // Test that emission calculations by year produce consistent results
               var service = new EmissionCalculationService(context);
               var emissionsByScope = await service.GetEmissionsByScope(year);
               
               // Verify structure and calculations remain consistent
               Assert.NotNull(emissionsByScope);
               Assert.True(emissionsByScope.All(kvp => kvp.Value >= 0));
           }
       );
   }
   ```

### Unit Tests

- Test CRUD operations cho Activities với 13 cột mới
- Test CRUD operations cho EmissionCategories với ScopeName
- Test CRUD operations cho Locations
- Test JSON serialization/deserialization cho AttachmentsJson
- Test foreign key relationships giữa các bảng
- Test edge cases (null LocationId, empty AttachmentsJson)
- Test authentication và authorization không thay đổi
- Test audit logging tiếp tục hoạt động
- Test emission calculations cho kết quả đúng

### Property-Based Tests

- Generate random Activities và verify chúng được lưu/query đúng với schema mới
- Generate random EmissionCategories và verify ScopeName được xử lý đúng
- Generate random Locations và verify relationships với Activities
- Generate random attachment arrays và verify JSON serialization/deserialization
- Test preservation: generate random operations không liên quan migration và verify hành vi giống nhau
- Test emission calculations với nhiều combinations của quantity và emission factors

### Integration Tests

- Test full flow: tạo Activity → upload attachments → calculate emissions → generate report
- Test switching giữa các scopes và categories với cấu trúc mới
- Test location assignment cho activities
- Test API endpoints end-to-end từ frontend đến database
- Test authentication flow không bị ảnh hưởng
- Test audit logging ghi lại đúng các thay đổi
- Test data migration scenarios (nếu có data cũ cần migrate)

