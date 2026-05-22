---
inclusion: auto
---

# GHG Emissions Management System - Project Rules

## 🎯 Project Overview
**Hệ thống Quản lý Phát thải Khí nhà kính** - Enterprise-level system for greenhouse gas emissions tracking and reporting with ERP integration.

## 🏗️ Architecture Principles

### Clean Architecture Pattern
- **API Layer**: Controllers, Middleware, Configuration
- **Application Layer**: Business logic, Services, Validators
- **Infrastructure Layer**: Data access, External services
- **Core Layer**: Entities, Interfaces, DTOs

### Database Design
- **Server**: 192.168.20.7
- **Database**: GHGEmissions2
- **Core Tables**: Activities (central), EmissionCategories, Fuels, Locations
- **Support**: DataSources, Reports, AuditLogs, Identity tables

## 🔧 Technology Stack

### Backend (.NET 9.0)
```bash
# Development commands
cd GHGEmissions.API
dotnet run --urls http://0.0.0.0:5000  # Network accessible
dotnet build                           # Build solution
dotnet ef migrations add <name>        # Add migration
dotnet ef database update             # Update database
```

### Frontend (React 19.2 + TypeScript)
```bash
# Development commands
cd ghg-emissions-frontend
npm run dev                           # Development server
npm run build                         # Production build
```

## 📊 ERP Integration Rules

### Sync System Architecture
- **LPG**: Product code `CH03FU0001`, IPCC calculation, 2 locations
- **C2H2**: Product code `CH04GA0003`, Direct factor 3.3846, 2 locations  
- **Diesel**: Product code `CH03FU0005`, IPCC + vehicle filter, 2 locations

### Location Logic (TB012 Conditions)
```sql
-- Khai Quang (LocationId = 15)
TB012 NOT IN ('NL06','BTNL06','LK06','BTLK06','TP06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')

-- Bá Thiện (LocationId = 16)  
TB012 IN ('NL06','BTNL06','LK06','BTLK06','TP06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')
```

### Sync Endpoints
- `POST /api/sync/erp-data` - LPG sync (2 activities)
- `POST /api/sync/c2h2-data` - C2H2 sync (2 activities)
- `POST /api/sync/diesel-data` - Diesel sync (2 activities)
- `POST /api/sync/all-data` - All types (6 activities total)

## 🎨 UI/UX Guidelines

### Ant Design Standards
- **Primary Color**: #52c41a (Green theme)
- **Layout**: Fixed header + collapsible sidebar
- **Forms**: Consistent validation with clear error messages
- **Tables**: Pagination, sorting, filtering capabilities
- **Charts**: Recharts for data visualization

### Responsive Design
- **Desktop First**: Optimized for 1920x1080
- **Mobile Support**: Responsive breakpoints
- **Network Access**: Frontend calls 192.168.40.34:5000

## 🔐 Security & Authentication

### JWT Implementation
- **Login**: username/password → JWT token
- **Storage**: localStorage for token persistence
- **Headers**: `Authorization: Bearer <token>`


### API Security
- **CORS**: Configured for network access
- **Validation**: FluentValidation on all inputs
- **Logging**: Comprehensive audit trail

## 📝 Code Standards

### Backend (.NET)
```csharp
// Controller pattern
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ExampleController : ControllerBase

// Service injection
private readonly ILogger<Controller> _logger;
private readonly ApplicationDbContext _context;

// Error handling
try { /* logic */ }
catch (Exception ex) {
    _logger.LogError(ex, "Error message");
    return StatusCode(500, new { message = ex.Message });
}
```

### Frontend (React + TypeScript)
```typescript
// Component structure
const ComponentName: React.FC<Props> = ({ prop1, prop2 }) => {
  // Hooks first
  const [state, setState] = useState<Type>();
  const { data, isLoading } = useQuery();
  
  // Event handlers
  const handleAction = () => { /* logic */ };
  
  // Render
  return <div>Content</div>;
};

// API calls with React Query
const { data, isLoading, error } = useQuery<Type[]>({
  queryKey: ['key'],
  queryFn: () => apiService.getData(),
});
```



## 🚀 Deployment Guidelines

### Development Environment
- **Backend**: http://0.0.0.0:5000 (network accessible)
- **Frontend**: http://localhost:5173 (Vite dev server)
- **Database**: Direct connection to 192.168.20.7

### Production Considerations
- **Build Optimization**: npm run build for frontend
- **Environment Variables**: Separate configs for dev/prod
- **Logging**: Structured logging with Serilog
- **Monitoring**: Health checks and performance metrics

## 📋 Common Tasks

### Adding New Sync Type
1. **Backend**: Add endpoint in SyncController
2. **Calculation**: Implement emission formula
3. **Database**: Ensure CategoryId/FuelId exist
4. **Frontend**: Add button in MainLayout sidebar

### Database Changes
1. **Migration**: `dotnet ef migrations add <name>`
2. **Update**: `dotnet ef database update`
3. **Entities**: Update Core/Entities if needed
4. **Context**: Update ApplicationDbContext

### UI Component Updates
1. **Ant Design**: Follow design system
2. **TypeScript**: Strict typing required
3. **Responsive**: Check mobile breakpoints
4. **Accessibility**: ARIA labels and keyboard navigation

## 🔍 Debugging Tips

### Backend Issues
- **Logs**: Check console output for detailed errors
- **Database**: Verify connection strings and permissions
- **ERP**: Check SQL queries directly in SSMS

### Frontend Issues
- **Network**: Check browser DevTools Network tab
- **State**: Use React DevTools for component state
- **API**: Verify token in localStorage

### Common Fixes
- **CORS**: Ensure backend allows frontend origin
- **Auth**: Check token expiration and refresh
- **Build**: Clear node_modules and rebuild if needed

## 📚 Documentation Standards

### Code Comments
- **Controllers**: XML documentation for API endpoints
- **Services**: Business logic explanation
- **Complex Logic**: Step-by-step calculation comments

### API Documentation
- **Swagger**: Auto-generated from XML comments
- **Examples**: Include request/response samples
- **Error Codes**: Document all possible error responses

---

**Last Updated**: March 2026  
**Version**: 2.0  
**Maintainer**: Development Team