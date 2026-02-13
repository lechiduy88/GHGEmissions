# GHG Emissions Management System - Frontend

Hệ thống quản lý phát thải khí nhà kính (GHG Emissions Management System) - Ứng dụng React với TypeScript.

## Công nghệ

- **React 19** với TypeScript
- **Vite 8** - Build tool nhanh và hiện đại
- **Axios** - HTTP client
- **React Router** - Routing (sẽ cài đặt ở task 15.2)
- **Ant Design** - UI Component library (sẽ cài đặt ở task 15.2)

## Cấu trúc Thư mục

```
src/
├── assets/          # Static assets (images, fonts, etc.)
│   └── images/
├── components/      # Reusable React components
├── contexts/        # React Context providers
│   └── AuthContext.tsx
├── constants/       # Application constants
│   ├── api.ts      # API endpoints
│   └── index.ts    # General constants
├── hooks/          # Custom React hooks
├── pages/          # Page components
├── services/       # API service layer
│   ├── apiService.ts
│   ├── authService.ts
│   └── index.ts
├── types/          # TypeScript type definitions
│   └── index.ts
├── utils/          # Utility functions
│   ├── axios.ts    # Axios instance configuration
│   └── index.ts    # Helper functions
├── App.tsx         # Main App component
├── App.css         # App styles
├── main.tsx        # Entry point
└── index.css       # Global styles
```

## Cài đặt

```bash
npm install
```

## Chạy Development Server

```bash
npm run dev
```

Ứng dụng sẽ chạy tại: http://localhost:5173/

## Build cho Production

```bash
npm run build
```

## Biến môi trường

Tạo file `.env.local` để override các biến môi trường:

```
VITE_API_BASE_URL=http://localhost:5000/api
```

## Các tính năng đã triển khai (Task 15.1)

### ✅ Cấu trúc dự án
- Tạo React app với TypeScript và Vite
- Thiết lập cấu trúc thư mục theo Clean Architecture
- Cấu hình TypeScript

### ✅ Type Definitions
- Định nghĩa tất cả các entity types (Scope, Category, Activity, Fuel, etc.)
- Định nghĩa API response types
- Định nghĩa Dashboard types

### ✅ Constants
- API endpoints
- Application constants (Scopes, Roles, File upload limits)
- HTTP status codes

### ✅ Services Layer
- Axios instance với interceptors
- Authentication service
- API services cho tất cả các modules:
  - Scopes & Categories
  - Emission Sources & Fuels
  - Activities
  - Verifications
  - Dashboard
  - Reports

### ✅ Authentication Context
- AuthProvider với React Context
- Login/Logout functionality
- Token management
- Role-based access control helpers

### ✅ Utility Functions
- Number formatting (Vietnamese locale)
- Date formatting
- CO2eq calculation
- File validation
- Color helpers for scopes and statuses

### ✅ Basic UI
- Welcome page với 3 scope cards
- Responsive design
- Gradient styling theo từng phạm vi

## Các task tiếp theo

### Task 15.2 - Install Dependencies
- Ant Design
- React Router
- React Query
- Chart.js hoặc Recharts

### Task 15.3 - Configure API Base URL
- Đã hoàn thành trong task 15.1

### Task 15.4 - Setup Authentication Context
- Đã hoàn thành trong task 15.1

## Kết nối với Backend

Backend API đang chạy tại: `http://localhost:5000/api`

Đảm bảo backend đã được khởi động trước khi chạy frontend.

## Lưu ý

- Sử dụng `npm run dev` để chạy development server
- Axios interceptor tự động thêm JWT token vào mọi request
- Tự động refresh token khi hết hạn
- Redirect về login page khi unauthorized

## License

Private - GHG Emissions Management System
