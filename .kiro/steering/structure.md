# Project Structure

## Root Organization
```
├── ghg-emissions-frontend/     # React TypeScript frontend
├── GHGEmissions.API/          # ASP.NET Core Web API
├── GHGEmissions.Application/  # Business logic layer
├── GHGEmissions.Infrastructure/ # Data access layer
├── DOCS/                      # Project documentation
├── .kiro/                     # Kiro configuration and specs
└── ERP_Sync_Configuration.json # ERP integration config
```

## Frontend Structure (ghg-emissions-frontend/)
```
src/
├── components/          # Reusable UI components
│   ├── Charts/         # Chart components (Recharts)
│   ├── Layout/         # Layout components
│   └── Tables/         # Table components
├── pages/              # Route-level page components
├── services/           # API service layers
├── types/              # TypeScript type definitions
├── contexts/           # React contexts (Auth, etc.)
├── constants/          # App constants and config
└── utils/              # Utility functions
```

## Backend Structure (Clean Architecture)
```
GHGEmissions.API/
├── Controllers/        # API endpoints
├── Middleware/         # Custom middleware
└── Configuration/      # Startup configuration

GHGEmissions.Application/
├── Services/           # Business logic services
├── Validators/         # FluentValidation rules
└── Mappings/           # Object mapping profiles

GHGEmissions.Infrastructure/
├── Data/               # DbContext and configurations
├── Repositories/       # Data access repositories
├── Services/           # Infrastructure services
└── Migrations/         # EF Core migrations
```

## Key Configuration Files
- `ERP_Sync_Configuration.json` - ERP integration settings
- `appsettings.json` - API configuration
- `package.json` - Frontend dependencies
- `.csproj` files - .NET project definitions

## Database Schema
- **Core Tables**: Activities (central), EmissionCategories, Fuels, Locations
- **Support Tables**: DataSources, Reports, AuditLogs
- **Identity**: AspNetUsers, AspNetRoles