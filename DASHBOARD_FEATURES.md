# Dashboard Features - Tính năng Dashboard

## Tổng quan
Dashboard hiển thị tổng quan về phát thải khí nhà kính với các tính năng lọc và trực quan hóa dữ liệu.

## Các tính năng chính

### 1. Bộ lọc dữ liệu (Filter Section)
- **Khu vực (Location)**: Lọc theo địa điểm
  - Tất cả
  - VPIC1
  - VPIC1-X

- **Hiển thị (Display Mode)**: Chế độ xem dữ liệu
  - Tháng: Xem theo từng tháng
  - Năm: Xem theo từng năm

- **Từ (From)**: Chọn thời điểm bắt đầu
  - Tháng picker khi chế độ "Tháng"
  - Năm picker khi chế độ "Năm"

- **Đến (To)**: Chọn thời điểm kết thúc
  - Tháng picker khi chế độ "Tháng"
  - Năm picker khi chế độ "Năm"

**Validation:**
- Không cho phép chọn ngày trong tương lai
- "Từ" phải nhỏ hơn hoặc bằng "Đến"
- Tự động load dữ liệu khi thay đổi bất kỳ filter nào

### 2. Thẻ thống kê (Summary Cards)
Hiển thị 4 thẻ với màu sắc động:

#### Tổng Phát thải
- Màu: Gradient đen (carbon)
- Hiển thị tổng lượng phát thải tCO₂eq

#### Phạm vi 1, 2, 3 (Scope 1, 2, 3)
- **Màu động dựa trên % phát thải:**
  - Phạm vi có % cao nhất → Đỏ (nguy hiểm)
  - Phạm vi có % trung bình → Cam (cảnh báo)
  - Phạm vi có % thấp nhất → Xanh (an toàn)

- **Thông tin hiển thị:**
  - Icon phạm vi
  - Tên phạm vi (18px, bold, uppercase)
  - Giá trị phát thải (42px, bold)
  - Đơn vị tCO₂eq (13px, nhỏ)
  - % của tổng

### 3. Biểu đồ xu hướng (Time Series Chart)
- Hiển thị xu hướng phát thải theo thời gian
- Phân tách theo 3 phạm vi
- Cập nhật theo filter (tháng/năm, từ-đến)

### 4. Biểu đồ tròn (Pie Chart)
- Hiển thị tỷ lệ % phát thải của từng phạm vi
- Màu sắc tương ứng với scope

### 5. Bảng Top 5 nguồn phát thải
- Hiển thị 5 nguồn phát thải lớn nhất
- Thông tin: Tên nguồn, Phạm vi, Lượng phát thải

## Thiết kế giao diện

### Màu sắc chủ đạo
- **Background**: Gradient xanh môi trường (#2c5f2d → #97cc04)
- **Cards**: Trắng với shadow và border radius 12px
- **Text**: Dark green (#2c5f2d) cho tiêu đề

### Hiệu ứng
- Glass morphism với backdrop-filter blur
- Hover animation: translateY(-8px) trên cards
- Smooth transitions

### Layout
- Header và sidebar cố định khi scroll
- Responsive design với Grid system
- Padding và spacing nhất quán

## API Integration

### Endpoints sử dụng
1. `GET /api/dashboard/summary` - Lấy tổng quan
2. `GET /api/dashboard/by-time` - Lấy dữ liệu theo thời gian
3. `GET /api/dashboard/top-sources` - Lấy top nguồn phát thải

### Parameters
- `periodFrom`: Ngày bắt đầu (YYYY-MM-DD)
- `periodTo`: Ngày kết thúc (YYYY-MM-DD)
- `groupBy`: month | year
- `location`: all | VPIC1 | VPIC1-X (optional)

## Authentication
- Tự động đăng xuất khi token hết hạn (401)
- Hiển thị thông báo "Phiên đăng nhập đã hết hạn"
- Chuyển về trang login

## Files liên quan
- `ghg-emissions-frontend/src/pages/DashboardPage.tsx`
- `ghg-emissions-frontend/src/pages/DashboardPage.css`
- `ghg-emissions-frontend/src/components/Charts/TimeSeriesChart.tsx`
- `ghg-emissions-frontend/src/components/Charts/ScopePieChart.tsx`
- `ghg-emissions-frontend/src/components/Tables/TopSourcesTable.tsx`
- `GHGEmissions.API/Controllers/DashboardController.cs`
