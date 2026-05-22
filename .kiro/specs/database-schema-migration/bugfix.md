# Tài Liệu Yêu Cầu Bugfix

## Giới Thiệu

Cơ sở dữ liệu GHGEmissions2 đã được tái cấu trúc và tối ưu hóa từ 15 bảng xuống còn 10 bảng (giảm 33%), nhưng backend .NET API và frontend React TypeScript vẫn đang tham chiếu đến schema cũ của database. Sự không khớp này khiến toàn bộ ứng dụng bị lỗi khi cố gắng tương tác với database. Các entity models, DTOs, controllers, services của backend và type definitions của frontend cần được cập nhật để phù hợp với cấu trúc database mới.

Các thay đổi schema chính bao gồm:
- Gộp Emissions + Attachments + Verifications → Activities (13 cột)
- Gộp Scopes + Categories → EmissionCategories (5 cột, thêm ScopeName)
- Tạo bảng Locations mới (6 cột, tách từ EmissionSources)
- Xóa 17 cột không dùng (IsActive, CreatedAt, UpdatedAt trên nhiều bảng)
- Giảm Activities từ 22 cột xuống 13 cột
- Giảm EmissionCategories từ 7 cột xuống 5 cột

## Phân Tích Lỗi

### Hành Vi Hiện Tại (Lỗi)

1.1 KHI backend API cố gắng query hoặc map dữ liệu bằng các entity models cũ (Emission, Attachment, Verification, Scope, Category) THÌ hệ thống bị lỗi vì các bảng này không còn tồn tại trong database

1.2 KHI backend API cố gắng truy cập các cột đã bị xóa (IsActive, CreatedAt, UpdatedAt) trên bất kỳ entity nào THÌ hệ thống báo lỗi database query vì các cột này đã bị xóa

1.3 KHI backend API cố gắng sử dụng entity Activities cũ với 22 cột THÌ hệ thống bị lỗi vì bảng Activities hiện chỉ có 13 cột với cấu trúc khác

1.4 KHI backend API cố gắng sử dụng các entity Scope và Category riêng biệt THÌ hệ thống bị lỗi vì chúng đã được gộp vào EmissionCategories với cấu trúc mới bao gồm ScopeName

1.5 KHI frontend cố gắng sử dụng các TypeScript types/interfaces cũ tham chiếu đến các bảng hoặc cột đã bị xóa THÌ API trả về lỗi hoặc dữ liệu null khiến UI bị hỏng

1.6 KHI frontend cố gắng gọi API với các DTOs cũ (AttachmentDto, VerificationDto, ScopeDto) THÌ hệ thống bị lỗi vì các DTOs này tham chiếu đến cấu trúc database không tồn tại

1.7 KHI backend cố gắng truy cập dữ liệu Location từ EmissionSources THÌ hệ thống bị lỗi vì Locations giờ là bảng riêng biệt với cấu trúc riêng

1.8 KHI bất kỳ thao tác CRUD nào được thực hiện trên Activities sử dụng column mappings cũ THÌ hệ thống bị lỗi do không khớp cột giữa code và database

### Hành Vi Mong Đợi (Đúng)

2.1 KHI backend API query hoặc map dữ liệu THÌ hệ thống PHẢI sử dụng các entity models đã cập nhật khớp với cấu trúc 10 bảng mới (Activities, EmissionSources, EmissionCategories, Fuels, Locations, DataSources, Reports, AuditLogs, AspNetUsers, AspNetRoles)

2.2 KHI backend API truy cập các thuộc tính entity THÌ hệ thống PHẢI chỉ tham chiếu đến các cột tồn tại trong schema mới mà không cố gắng truy cập các cột đã bị xóa

2.3 KHI backend API làm việc với Activities THÌ hệ thống PHẢI sử dụng cấu trúc 13 cột mới bao gồm: ActivityId, SourceId, FuelId, Quantity, EquipmentName, DataSourceId, CreatedBy, Year, Month, CO2eq, CalculationMethod, AttachmentsJson, LocationId

2.4 KHI backend API làm việc với emission categories THÌ hệ thống PHẢI sử dụng entity EmissionCategories đã gộp với 5 cột: CategoryId, CategoryName, Description, Icon, ScopeName

2.5 KHI frontend sử dụng TypeScript types/interfaces THÌ hệ thống PHẢI sử dụng các types đã cập nhật khớp với schema database mới và DTOs

2.6 KHI frontend gọi API THÌ hệ thống PHẢI sử dụng các DTOs phù hợp với cấu trúc database mới, với attachments và verifications được xử lý dưới dạng JSON trong Activities

2.7 KHI backend truy cập dữ liệu Location THÌ hệ thống PHẢI query bảng Locations riêng biệt với 6 cột: LocationId, LocationCode, LocationName, Description, Address, DisplayOrder

2.8 KHI bất kỳ thao tác CRUD nào được thực hiện trên Activities THÌ hệ thống PHẢI map đúng tất cả 13 cột với các mối quan hệ foreign key đúng đến EmissionSources, Fuels, DataSources, và Locations

### Hành Vi Không Thay Đổi (Ngăn Chặn Regression)

3.1 KHI hệ thống xác thực xử lý đăng nhập/đăng ký người dùng THÌ hệ thống PHẢI TIẾP TỤC sử dụng các bảng AspNetUsers và AspNetRoles vốn không thay đổi

3.2 KHI hệ thống audit logging ghi lại các hành động THÌ hệ thống PHẢI TIẾP TỤC sử dụng bảng AuditLogs với 8 cột (LogId, UserId, Action, TableName, RecordId, Changes, IpAddress, Timestamp)

3.3 KHI hệ thống tính toán lượng phát thải CO2 THÌ hệ thống PHẢI TIẾP TỤC sử dụng bảng Fuels với các hệ số phát thải (FuelId, FuelName, Unit, EmissionFactor, SourceReference, Version, EffectiveDate)

3.4 KHI hệ thống tạo báo cáo THÌ hệ thống PHẢI TIẾP TỤC sử dụng bảng Reports với 7 cột (ReportId, Title, Period, Scope, GeneratedBy, FilePath, Format)

3.5 KHI hệ thống tham chiếu nguồn dữ liệu THÌ hệ thống PHẢI TIẾP TỤC sử dụng bảng DataSources với 4 cột (DataSourceId, SourceName, Description, ReliabilityLevel)

3.6 KHI hệ thống thực hiện tính toán phát thải và business logic THÌ hệ thống PHẢI TIẾP TỤC tạo ra kết quả tính toán giống nhau sử dụng cấu trúc schema mới

3.7 KHI người dùng tương tác với UI cho các tính năng không bị ảnh hưởng trực tiếp bởi thay đổi schema THÌ hệ thống PHẢI TIẾP TỤC cung cấp trải nghiệm người dùng và chức năng giống nhau
