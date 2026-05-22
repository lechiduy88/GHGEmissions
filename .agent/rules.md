# Project Rules - GHG Emissions Tracking System

## Configuration Management
- **ALWAYS** use `appsettings.json` and `appsettings.Development.json` for all configurations (Database Connection Strings, JWT Keys, API Ports).
- **NEVER** use `.env` files or the `DotNetEnv` library. This project has been migrated away from environment-variable-based file loading to prevent parsing errors and "Named Pipes" connection failures.
- Connection strings must be hardcoded in the appropriate `appsettings` file for the environment or managed via standard ASP.NET Core configuration providers.

## Database Connectivity
- Primary Database (GHGEmissions2): `Server=tcp:192.168.20.7,1433;Database=GHGEmissions2;...`
- ERP Database (TEST2024): `Server=192.168.20.201;Database=TEST2024;...`
- Ensure `TrustServerCertificate=true` is included in connection strings to avoid SSL handshake issues in local/internal networks.
