# Implementation Notes - Ghi chú Triển khai

## Lịch sử thay đổi Dashboard

### Phase 1: Filter Design Simplification
**Mục tiêu**: Đơn giản hóa bộ lọc dashboard

**Thay đổi:**
- Loại bỏ quick filters phức tạp
- Chỉ giữ lại 4 cột: Khu vực, Hiển thị, Từ, Đến
- Sử dụng Segmented control cho chế độ hiển thị (Tháng/Năm)
- DatePicker tự động chuyển đổi giữa month/year picker
- Validation: không cho phép chọn tương lai, From ≤ To

### Phase 2: API Integration Fix
**Vấn đề**: Dashboard không cập nhật khi thay đổi filter

**Giải pháp:**
- Đổi params từ `from/to` → `periodFrom/periodTo`
- Thêm `groupBy` parameter (month/year)
- Thêm `viewMode` vào useEffect dependencies
- Đảm bảo API calls sử dụng đúng format

### Phase 3: Sample Data Generation
**Mục tiêu**: Tạo dữ liệu test cho 2024-2026

**Triển khai:**
- PowerShell script: `generate-data-2024-2026.ps1`
- 36 tháng dữ liệu (2024-2026)
- 6 activities/tháng (3 VPIC1, 3 VPIC1-X)
- Bao gồm Scope 1, 2, 3
- Tăng trưởng +10%/năm với biến động theo mùa

### Phase 4: Fixed Header & Sidebar
**Mục tiêu**: Giữ header và menu cố định khi scroll

**Triển khai:**
- Header: `position: fixed`, `zIndex: 1000`
- Sidebar: `position: fixed`, `top: 64px`
- Content: `marginTop: 64px`, `marginLeft: 250px`

### Phase 5: Visual Enhancement
**Mục tiêu**: Cải thiện giao diện với theme môi trường

**Thiết kế:**
- Background: Green gradient (môi trường)
- Total Emissions: Black gradient (carbon)
- Scope cards: Gradient với màu phù hợp
- Glass morphism effects
- Hover animations
- Border radius: 12px

### Phase 6: Typography Improvement
**Mục tiêu**: Cải thiện hierarchy văn bản

**Thay đổi:**
- Scope titles: 18px, bold, uppercase, letter-spacing 1px
- Value numbers: 42px, bold
- Unit (tCO₂eq): 13px, nhỏ, đặt bên dưới số

### Phase 7: Dynamic Color Assignment
**Mục tiêu**: Màu sắc động dựa trên % phát thải

**Logic:**
- Tính toán scope nào có % cao/trung/thấp
- Gán màu:
  - Cao nhất → Đỏ
  - Trung bình → Cam
  - Thấp nhất → Xanh
- Sử dụng `useMemo` để tối ưu performance

### Phase 8: Authentication Enhancement
**Mục tiêu**: Xử lý token hết hạn

**Triển khai:**
- Axios interceptor bắt 401 error
- Tự động xóa token và user data
- Lưu flag `sessionExpired` vào sessionStorage
- Redirect về login với thông báo

## Technical Decisions

### State Management
- Sử dụng React hooks (useState, useEffect, useMemo)
- Không dùng Redux (không cần thiết cho app này)

### API Calls
- Promise.all() để gọi 3 endpoints song song
- Error handling với try-catch
- Loading states cho UX tốt hơn

### Performance Optimization
- useMemo cho calculations nặng (color assignment)
- Debounce không cần thiết (user action triggers load)
- Lazy loading không cần (app nhỏ)

### Styling Approach
- Inline styles với theme variables
- Antd components với custom styles
- CSS file riêng cho DashboardPage (nếu cần)

## Known Issues & Solutions

### Issue 1: Antd Deprecation Warnings
**Problem**: `message`, `Option`, `onClose` deprecated

**Solution:**
- Dùng `App.useApp()` thay cho static `message`
- Dùng `options` prop thay cho `Select.Option`
- Xóa `onClose` prop khỏi Alert

### Issue 2: 401 Unauthorized
**Problem**: Token hết hạn gây lỗi API

**Solution:**
- Axios interceptor tự động logout
- Hiển thị thông báo session expired
- User đăng nhập lại

## Best Practices Applied

1. **Component Structure**: Single responsibility principle
2. **Error Handling**: Graceful degradation với error messages
3. **Loading States**: Skeleton screens cho UX tốt
4. **Validation**: Client-side validation trước khi gọi API
5. **Accessibility**: ARIA labels, semantic HTML
6. **Responsive**: Mobile-first approach với Antd Grid
7. **Code Quality**: TypeScript strict mode, ESLint rules

## Future Improvements

1. **Caching**: Implement React Query cho API caching
2. **Real-time**: WebSocket cho live updates
3. **Export**: Thêm export PDF/Excel cho dashboard
4. **Comparison**: So sánh nhiều khoảng thời gian
5. **Drill-down**: Click vào chart để xem chi tiết
6. **Customization**: User có thể tùy chỉnh dashboard layout
7. **Notifications**: Alert khi phát thải vượt ngưỡng

## Dependencies

### Frontend
- React 18
- TypeScript
- Ant Design 5
- Recharts (cho charts)
- Day.js (date handling)
- Axios (HTTP client)

### Backend
- .NET 9
- Entity Framework Core
- SQL Server
- JWT Authentication

## Environment Setup

### Development
```bash
# Frontend
cd ghg-emissions-frontend
npm install
npm run dev

# Backend
cd GHGEmissions.API
dotnet restore
dotnet run
```

### Production
- Frontend: Build với Vite → Deploy to static hosting
- Backend: Publish to IIS/Azure/Docker
- Database: SQL Server production instance

## Testing Strategy

1. **Unit Tests**: Components, services, utilities
2. **Integration Tests**: API endpoints, database
3. **E2E Tests**: Critical user flows (login, view dashboard)
4. **Manual Testing**: UI/UX, cross-browser, responsive

## Deployment Checklist

- [ ] Update environment variables
- [ ] Run database migrations
- [ ] Build frontend production bundle
- [ ] Test API endpoints
- [ ] Check CORS settings
- [ ] Verify authentication flow
- [ ] Test on different browsers
- [ ] Mobile responsive check
- [ ] Performance audit
- [ ] Security scan
