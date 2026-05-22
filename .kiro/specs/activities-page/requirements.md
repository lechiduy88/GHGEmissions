# Activities Page - Requirements

## Overview
Trang quản lý hoạt động phát thải khí nhà kính, cho phép người dùng xem, thêm, sửa, xóa các hoạt động phát thải.

## User Stories

### 1. Xem danh sách hoạt động
**As a** người dùng  
**I want to** xem danh sách tất cả các hoạt động phát thải  
**So that** tôi có thể theo dõi và quản lý các hoạt động

**Acceptance Criteria:**
- Hiển thị table với các cột: Ngày, Nguồn phát thải, Phạm vi, Danh mục, Nhiên liệu, Số lượng, CO₂eq, Khu vực, Trạng thái
- Hỗ trợ pagination (10 items/page)
- Hỗ trợ sorting theo Period và CO2eq
- Hỗ trợ filter theo Scope và Location
- Hiển thị loading state khi đang tải dữ liệu
- Hiển thị error message khi có lỗi

### 2. Xem tổng quan phát thải
**As a** người dùng  
**I want to** xem tổng quan phát thải theo phạm vi  
**So that** tôi có thể nắm được tình hình phát thải tổng thể

**Acceptance Criteria:**
- Hiển thị 4 summary cards: Tổng, Phạm vi 1, 2, 3
- Giá trị hiển thị bằng tCO₂eq (chia 1000 từ kg)
- Màu sắc phân biệt: Đỏ (Scope 1), Cam (Scope 2), Xanh (Scope 3)
- Precision: 2 decimal places
- Tự động tính toán từ dữ liệu hiện tại

### 3. Thêm hoạt động mới
**As a** nhập liệu viên hoặc admin  
**I want to** thêm hoạt động phát thải mới  
**So that** tôi có thể ghi nhận các hoạt động phát thải

**Acceptance Criteria:**
- Hiển thị modal form khi click "Thêm hoạt động"
- Form có các trường: Nguồn phát thải, Nhiên liệu, Số lượng, Thời gian, Tên thiết bị, Khu vực, Nguồn dữ liệu, Chế độ nhập, Tổng cả năm
- Validation cho tất cả required fields
- Validation số lượng > 0
- Searchable select cho Nguồn phát thải và Nhiên liệu
- DatePicker cho Thời gian
- Hiển thị success message sau khi tạo thành công
- Refresh table sau khi tạo
- CO₂eq được tính tự động bởi backend

### 4. Sửa hoạt động
**As a** nhập liệu viên hoặc admin  
**I want to** sửa thông tin hoạt động  
**So that** tôi có thể cập nhật dữ liệu khi có sai sót

**Acceptance Criteria:**
- Hiển thị modal form với dữ liệu đã điền sẵn
- Cho phép sửa tất cả các trường
- Validation giống như Create
- Không cho phép sửa nếu hoạt động đã được kiểm định (verified)
- Hiển thị success message sau khi cập nhật
- Refresh table sau khi cập nhật
- CO₂eq được tính lại tự động

### 5. Xóa hoạt động
**As a** admin  
**I want to** xóa hoạt động  
**So that** tôi có thể loại bỏ dữ liệu sai

**Acceptance Criteria:**
- Hiển thị confirmation dialog trước khi xóa
- Không cho phép xóa nếu hoạt động đã được kiểm định
- Hiển thị success message sau khi xóa
- Refresh table sau khi xóa
- Xóa cả emission records liên quan

### 6. Làm mới dữ liệu
**As a** người dùng  
**I want to** làm mới dữ liệu  
**So that** tôi có thể xem dữ liệu mới nhất

**Acceptance Criteria:**
- Button "Làm mới" ở góc trên bên phải
- Reload dữ liệu từ server
- Hiển thị loading state trong khi reload

### 7. Xuất Excel (Future)
**As a** người dùng  
**I want to** xuất dữ liệu ra Excel  
**So that** tôi có thể phân tích offline

**Acceptance Criteria:**
- Button "Xuất Excel" ở góc trên bên phải
- Xuất dữ liệu theo filter hiện tại
- File name có timestamp
- Hiển thị thông báo đang phát triển (Phase 1)

## Technical Requirements

### Frontend
- React 18 + TypeScript
- Ant Design 5 components
- Form validation với Ant Design Form
- Date handling với Day.js
- Responsive design

### Backend API
- GET /api/activities (with pagination, sorting, filtering)
- POST /api/activities
- PUT /api/activities/{id}
- DELETE /api/activities/{id}
- GET /api/emission-sources
- GET /api/fuels
- Static data sources

### Data Models
```typescript
interface Activity {
  activityId: number;
  sourceId: number;
  sourceName?: string;
  scope?: string;
  category?: string;
  fuelId: number;
  fuelName?: string;
  quantity: number;
  unit: string;
  equipmentName: string;
  location: string;
  dataSourceId: number;
  dataSourceName?: string;
  period: string;
  inputMode: 'yearly' | 'monthly';
  isYearlyTotal: boolean;
  co2eq?: number;
  verificationStatus?: string;
  createdBy: number;
  createdByName?: string;
  createdAt: string;
  updatedAt: string;
}
```

### Business Rules
1. Verified activities cannot be edited or deleted
2. Only Admin and DataEntry roles can create/edit
3. Only Admin can delete
4. CO₂eq is auto-calculated by backend
5. Unit is auto-filled from fuel type
6. Emission records are created/updated automatically

## Non-Functional Requirements

### Performance
- Table load time < 2 seconds
- Form submission < 1 second
- Smooth pagination (no lag)

### Usability
- Clear error messages in Vietnamese
- Intuitive form layout
- Responsive on mobile devices
- Accessible (keyboard navigation, screen readers)

### Security
- Role-based access control
- Input validation on both client and server
- SQL injection prevention
- XSS prevention

## Out of Scope (Phase 2)
- Bulk import from Excel
- Advanced search panel
- Activity detail view modal
- Attachment upload
- Activity history/audit trail
