# Technology Stack

## Backend (.NET)
- **Framework**: .NET 9.0 with ASP.NET Core Web API
- **Architecture**: Clean Architecture (API → Application → Infrastructure)
- **Database**: SQL Server with Entity Framework Core 9.0
- **Authentication**: ASP.NET Core Identity with JWT Bearer tokens
- **Validation**: FluentValidation
- **Logging**: Serilog with SQL Server sink
- **Documentation**: Swagger/OpenAPI

## Frontend (React)
- **Framework**: React 19.2 with TypeScript
- **Build Tool**: Vite 8.0
- **UI Library**: Ant Design 6.3
- **State Management**: TanStack React Query 5.90
- **Routing**: React Router DOM 7.13
- **Charts**: Recharts 3.7
- **HTTP Client**: Axios 1.13


## Key Libraries
- **Excel Processing**: EPPlus, ClosedXML, XLSX
- **PDF Generation**: QuestPDF
- **Charts**: ScottPlot (backend), Recharts (frontend)
- **Date Handling**: Day.js

## Common Commands

### Frontend Development
```bash
cd ghg-emissions-frontend
npm run dev          # Start development server
npm run build        # Production build
npm run lint         # ESLint check
```

### Backend Development
```bash
cd GHGEmissions.API
dotnet run           # Start API server
dotnet build         # Build solution
```

## Database
- **Server**: 192.168.20.7
- **Database**: GHGEmissions2
- **Migration Commands**: Use Entity Framework Core migrations