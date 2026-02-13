# Dashboard SQL Views Documentation

## Overview

This directory contains SQL Server views designed to optimize dashboard aggregation queries for the GHG Emissions Tracking system. These views pre-aggregate data from the `Emissions` and `Activities` tables to improve query performance for dashboard endpoints.

## Views

### 1. vw_EmissionsSummaryByScope

**Purpose:** Provides aggregated CO2eq totals by scope with period filtering support.

**Used by:** 
- `GET /api/dashboard/summary`
- `GET /api/dashboard/by-scope`

**Columns:**
- `Scope` (string): Emission scope (1, 2, or 3)
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Period` (datetime): Original activity period
- `TotalCO2eq` (decimal): Sum of CO2eq for the scope/period
- `ActivityCount` (int): Count of distinct activities
- `SourceCount` (int): Count of distinct emission sources

**Example Query:**
```sql
-- Get summary for Scope 1 in 2024
SELECT * FROM vw_EmissionsSummaryByScope
WHERE Scope = '1' AND Year = 2024
ORDER BY Month;
```

### 2. vw_EmissionsTimeSeries

**Purpose:** Provides emissions data grouped by time periods (month/quarter/year).

**Used by:** 
- `GET /api/dashboard/by-time`

**Columns:**
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Quarter` (int): Quarter (1-4) from the activity period
- `Period` (datetime): Original activity period
- `Scope` (string): Emission scope (1, 2, or 3)
- `TotalCO2eq` (decimal): Sum of CO2eq for the scope/period
- `ActivityCount` (int): Count of distinct activities

**Example Query:**
```sql
-- Get quarterly emissions for 2024
SELECT 
    Year,
    Quarter,
    Scope,
    SUM(TotalCO2eq) AS QuarterlyCO2eq
FROM vw_EmissionsTimeSeries
WHERE Year = 2024
GROUP BY Year, Quarter, Scope
ORDER BY Quarter, Scope;
```

### 3. vw_TopEmissionSources

**Purpose:** Provides aggregated emissions by source for ranking top emitters.

**Used by:** 
- `GET /api/dashboard/top-sources`

**Columns:**
- `SourceId` (int): Emission source ID
- `SourceName` (string): Name of the emission source
- `Scope` (string): Emission scope
- `CategoryId` (int): Category ID
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Period` (datetime): Original activity period
- `TotalCO2eq` (decimal): Sum of CO2eq for the source/period
- `ActivityCount` (int): Count of distinct activities
- `AvgCO2eq` (decimal): Average CO2eq per activity

**Example Query:**
```sql
-- Get top 5 emission sources for 2024
SELECT TOP 5
    SourceName,
    SUM(TotalCO2eq) AS YearlyCO2eq
FROM vw_TopEmissionSources
WHERE Year = 2024
GROUP BY SourceId, SourceName
ORDER BY YearlyCO2eq DESC;
```

### 4. vw_DashboardSummary

**Purpose:** Provides comprehensive summary data with all scopes in a single row per period.

**Used by:** 
- `GET /api/dashboard/summary` (optimized version)

**Columns:**
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Period` (datetime): Original activity period
- `Scope1Total` (decimal): Total CO2eq for Scope 1
- `Scope2Total` (decimal): Total CO2eq for Scope 2
- `Scope3Total` (decimal): Total CO2eq for Scope 3
- `TotalCO2eq` (decimal): Total CO2eq across all scopes
- `Scope1ActivityCount` (int): Count of Scope 1 activities
- `Scope2ActivityCount` (int): Count of Scope 2 activities
- `Scope3ActivityCount` (int): Count of Scope 3 activities
- `TotalActivityCount` (int): Total activity count

**Example Query:**
```sql
-- Get monthly summary for 2024
SELECT 
    Year,
    Month,
    Scope1Total,
    Scope2Total,
    Scope3Total,
    TotalCO2eq,
    CASE 
        WHEN TotalCO2eq > 0 THEN ROUND((Scope1Total / TotalCO2eq) * 100, 2)
        ELSE 0 
    END AS Scope1Percentage
FROM vw_DashboardSummary
WHERE Year = 2024
ORDER BY Month;
```

### 5. vw_EmissionsByCategory

**Purpose:** Provides emissions aggregated by category within each scope.

**Used by:** 
- Additional dashboard analytics
- Category-level reporting

**Columns:**
- `CategoryId` (int): Category ID
- `CategoryName` (string): Name of the category
- `Scope` (string): Emission scope
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Period` (datetime): Original activity period
- `TotalCO2eq` (decimal): Sum of CO2eq for the category/period
- `ActivityCount` (int): Count of distinct activities
- `SourceCount` (int): Count of distinct sources in the category

**Example Query:**
```sql
-- Get emissions by category for Scope 1 in 2024
SELECT 
    CategoryName,
    SUM(TotalCO2eq) AS YearlyCO2eq,
    SUM(ActivityCount) AS TotalActivities
FROM vw_EmissionsByCategory
WHERE Scope = '1' AND Year = 2024
GROUP BY CategoryId, CategoryName
ORDER BY YearlyCO2eq DESC;
```

### 6. vw_EmissionsVerificationStatus

**Purpose:** Provides breakdown of verified and unverified emissions for quality metrics.

**Used by:** 
- Dashboard quality indicators
- Verification progress tracking

**Columns:**
- `Scope` (string): Emission scope
- `Year` (int): Year from the activity period
- `Month` (int): Month from the activity period
- `Period` (datetime): Original activity period
- `VerifiedCO2eq` (decimal): Sum of verified CO2eq
- `UnverifiedCO2eq` (decimal): Sum of unverified CO2eq
- `TotalCO2eq` (decimal): Total CO2eq
- `VerifiedActivityCount` (int): Count of verified activities
- `UnverifiedActivityCount` (int): Count of unverified activities

**Example Query:**
```sql
-- Get verification status for 2024
SELECT 
    Scope,
    SUM(VerifiedCO2eq) AS TotalVerified,
    SUM(UnverifiedCO2eq) AS TotalUnverified,
    CASE 
        WHEN SUM(TotalCO2eq) > 0 
        THEN ROUND((SUM(VerifiedCO2eq) / SUM(TotalCO2eq)) * 100, 2)
        ELSE 0 
    END AS VerificationPercentage
FROM vw_EmissionsVerificationStatus
WHERE Year = 2024
GROUP BY Scope
ORDER BY Scope;
```

## Performance Benefits

1. **Pre-aggregation**: Views pre-calculate sums, counts, and groupings, reducing computation at query time.

2. **Reduced Joins**: Complex joins between Emissions, Activities, and EmissionSources are performed once in the view definition.

3. **Indexed Access**: Views can leverage existing indexes on base tables (Period, Scope, SourceId).

4. **Caching**: View results can be cached more effectively than dynamic query results.

## Usage in Controllers

### Before (Direct Query):
```csharp
var emissions = await _emissionRepository.GetQueryable()
    .Include(e => e.Activity)
    .Where(e => e.Activity.Period >= periodFrom && e.Activity.Period <= periodTo)
    .ToListAsync();

var scope1Total = emissions.Where(e => e.Scope == "1").Sum(e => e.CO2eq);
```

### After (Using View):
```csharp
var summary = await _context.Database
    .SqlQuery<DashboardSummaryView>($@"
        SELECT * FROM vw_DashboardSummary
        WHERE Period >= {periodFrom} AND Period <= {periodTo}")
    .ToListAsync();

var scope1Total = summary.Sum(s => s.Scope1Total);
```

## Maintenance

### Updating Views

If the underlying table structure changes, update the view definitions in:
1. `DashboardViews.sql` (this directory)
2. Migration file: `20260212042821_AddDashboardViews.cs`

Then run:
```bash
dotnet ef database update --project GHGEmissions.Infrastructure --startup-project GHGEmissions.API --context ApplicationDbContext
```

### Monitoring Performance

Use SQL Server Management Studio or Azure Data Studio to:
1. Check view execution plans
2. Monitor view query performance
3. Identify missing indexes on base tables

### Refreshing Statistics

Views automatically use the latest data, but you may want to update statistics on base tables:
```sql
UPDATE STATISTICS Emissions;
UPDATE STATISTICS Activities;
UPDATE STATISTICS EmissionSources;
```

## Future Enhancements

1. **Indexed Views**: Consider creating indexed (materialized) views for very large datasets
2. **Partitioning**: Partition base tables by year for better performance
3. **Computed Columns**: Add persisted computed columns for frequently calculated values
4. **Additional Views**: Create views for fuel-level and equipment-level aggregations

## Related Files

- Migration: `GHGEmissions.Infrastructure/Migrations/20260212042821_AddDashboardViews.cs`
- Controller: `GHGEmissions.API/Controllers/DashboardController.cs`
- DTOs: `GHGEmissions.Core/DTOs/Dashboard*.cs`
