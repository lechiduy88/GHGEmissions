---
inclusion: manual
---

# ERP Sync Implementation Rules

## 🔄 ERP Integration Guidelines

### Sync System Architecture
**Pattern**: Generic sync method với specialized calculation functions
- **Core Method**: `SyncGasData()` - Generic sync logic cho tất cả gas types
- **Specialized Methods**: `SyncDieselDataSpecial()` - Cho cases có logic đặc biệt
- **Calculation Functions**: Tách riêng calculation logic (`CalculateLPGEmissions`, `CalculateC2H2Emissions`, `CalculateDieselEmissions`)
- **Shared Components**: Location definitions, helper methods, error handling

### Data Source Configuration
**ERP Database**: VPIC1_NEW.dbo (SQL Server)
- **Connection String**: `ERPConnect` trong appsettings.json
- **Base Tables**: INVTB, INVTA, INVMB, CMSMC, CMSMQ
- **Date Range**: TA014 field (YYYYMMDD format)
- **Quantity Logic**: TB007 (kg) hoặc TB022 (other units) based on TB008 unit check

### Location Logic
**2-Location Pattern**: Mọi sync type đều có 2 locations (Khai Quang + Bá Thiện)
```sql
-- Khai Quang (LocationId = 15)
TB012 NOT IN ('NL06','BTNL06','LK06','BTLK06','TP06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')

-- Bá Thiện (LocationId = 16)
TB012 IN ('NL06','BTNL06','LK06','BTLK06','TP06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')
```

### Product Code Mapping
| Gas Type | Product Code | Description |
|----------|-------------|-------------|
| **LPG** | CH03FU0001 | Khí gas LPG |
| **C2H2** | CH04GA0003 | Khí Acetylene |
| **Diesel** | CH03FU0005 | Dầu Diesel + Vehicle filter |

### Calculation Methods
**3 Calculation Standards**:
1. **IPCC Complex** (LPG, Diesel): NCV + CO2/CH4/N2O + GWP factors
2. **Direct Factor** (C2H2): Simple multiplication với emission factor
3. **Density Conversion** (Diesel): Lít → kg conversion trước khi tính IPCC

## 📊 Sync Endpoints Design

### API Patterns
**Consistent Endpoint Structure**:
```csharp
[HttpPost("{gas-type}-data")]
public async Task<IActionResult> Sync{GasType}Data([FromBody] SyncRequestDto request)

// Examples:
// POST /api/sync/erp-data      (LPG)
// POST /api/sync/c2h2-data     (C2H2)  
// POST /api/sync/diesel-data   (Diesel)
// POST /api/sync/all-data      (All types)
```

### Request/Response Structure
**Standard Request**:
```json
{
  "year": 2025,
  "month": 3
}
```

**Standard Response**:
```json
{
  "success": true,
  "message": "Đã đồng bộ dữ liệu {GasType} ERP thành công cho tháng {Month}/{Year}",
  "totalActivities": 2,
  "results": [
    {
      "locationCode": "KQ",
      "locationName": "Khai Quang", 
      "quantity": 1234.56,
      "co2e": 89.12,
      "status": "success"
    }
  ]
}
```

### Error Handling
**3-Layer Error Strategy**:
1. **Validation**: Request validation (year/month required)
2. **Connection**: ERP database connection errors
3. **Business Logic**: Calculation errors, data inconsistencies

**Error Response Format**:
```json
{
  "success": false,
  "message": "Lỗi khi đồng bộ dữ liệu {GasType} ERP: {ErrorDetail}"
}
```

### Logging Requirements
**Structured Logging Pattern**:
```csharp
_logger.LogInformation($"Khởi chạy đồng bộ dữ liệu {gasType} ERP cho tháng {Month}/{Year} - Cả 2 khu vực");
_logger.LogInformation($"{gasType} Sync [{location.Name}]: Quantity={quantity}kg, CO2e={co2e:F3}t");
_logger.LogError(ex, $"Lỗi khi đồng bộ dữ liệu {gasType} ERP.");
```

## 🏭 Emission Categories

### Category Mapping
| Gas Type | CategoryId | CategoryName | FuelId | FuelName |
|----------|------------|--------------|--------|----------|
| **LPG** | 3 | [GHG-1-03] Sấy sơn, Lò nung nhôm (LPG) | 2 | LPG |
| **C2H2** | 7 | [GHG-1-04] Hàn C2H2 (Acetylen) | 3 | Acetylen (C2H2) |
| **Diesel** | 6 | [GHG-1-06] Dùng nhiên liệu dầu diesel | 1 | Diesel |

### Fuel Type Configuration
**Database Requirements**:
- **EmissionCategories**: CategoryId, CategoryName, ScopeName
- **Fuels**: FuelId, FuelName, Unit, EmissionFactor
- **Locations**: LocationId, LocationCode, LocationName

### Calculation Standards
**IPCC 2006 Guidelines** (LPG, Diesel):
```
CO2e = (Quantity × NCV × EF_CO2 / 1000) + 
       (Quantity × NCV × EF_CH4 × GWP_CH4 / 1000) + 
       (Quantity × NCV × EF_N2O × GWP_N2O / 1000)
```

**Direct Emission Factor** (C2H2):
```
CO2e = Quantity × EmissionFactor / 1000
```

## 🌍 Location Management

### Location Definitions
**2-Location Standard**:
- **Khai Quang** (KQ): LocationId = 15, Primary location
- **Bá Thiện** (BT): LocationId = 16, Secondary location

### TB012 Filter Logic
**Inclusion/Exclusion Pattern**:
- **Khai Quang**: TB012 NOT IN (exclusion list) - Default location
- **Bá Thiện**: TB012 IN (inclusion list) - Specific departments

**TB012 List**: 'NL06','BTNL06','LK06','BTLK06','TP06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06'

### Multi-Location Sync
**Foreach Pattern**:
```csharp
foreach (var location in Locations)
{
    // 1. Query ERP với location.TB012Condition
    // 2. Calculate emissions
    // 3. UpsertActivity với location.LocationId
    // 4. Add result to results array
}
```

## 🔧 Implementation Checklist

### Backend Requirements
- [ ] **SyncController Method**: Add new endpoint following naming pattern
- [ ] **Calculation Function**: Implement emission calculation logic
- [ ] **Database IDs**: Verify CategoryId, FuelId, LocationId exist
- [ ] **ERP Query**: Check SQL query với TB012 conditions
- [ ] **Error Handling**: Implement try-catch với proper logging
- [ ] **Response Format**: Follow standard response structure

### Frontend Integration
- [ ] **Sidebar Button**: Add button in MainLayout.tsx
- [ ] **Handler Function**: Implement sync handler với Modal.confirm
- [ ] **API Call**: Use axiosInstance.post với proper endpoint
- [ ] **Success Message**: Show totalActivities in success message
- [ ] **Error Handling**: Display error.response?.data?.message
- [ ] **All-Data Update**: Add to SyncAllData endpoint

### Database Schema
- [ ] **EmissionCategories**: Ensure CategoryId exists với correct CategoryName
- [ ] **Fuels**: Ensure FuelId exists với correct FuelName và Unit
- [ ] **Locations**: Ensure both LocationId 15 và 16 exist
- [ ] **Activities Table**: Verify all foreign key constraints

### Validation Strategy
- [ ] **ERP Connection**: Check SQL query directly in SSMS
- [ ] **Calculation Logic**: Verify calculation functions
- [ ] **API Endpoint**: Validate với Postman/curl
- [ ] **Frontend Integration**: Check button functionality
- [ ] **2-Location Logic**: Verify both locations create activities
- [ ] **Sync All**: Check combined sync functionality

## 📝 Documentation Standards

### Code Documentation
**XML Documentation Pattern**:
```csharp
/// <summary>
/// Đồng bộ dữ liệu {GasType} từ ERP cho 2 khu vực
/// </summary>
/// <param name="request">Sync request với year và month</param>
/// <returns>Sync result với totalActivities và results array</returns>
```

**Calculation Comments**:
```csharp
// ===== CÔNG THỨC TÍNH PHÁT THẢI KNK THEO IPCC CHO {GasType} =====
// Bước 1: Conversion logic
// Bước 2: Emission calculation  
// Bước 3: GWP application
```

### API Documentation
**Swagger Integration**:
- **Summary**: Clear endpoint description
- **Parameters**: Document SyncRequestDto properties
- **Responses**: Document success và error responses
- **Examples**: Include sample request/response

### User Documentation
**Update Requirements**:
- **ERP_Sync_Configuration.json**: Add new gas type configuration
- **DOCS/ERP_SYNC_USAGE_EXAMPLES.md**: Add usage examples
- **README**: Update sync capabilities list

---

**Implementation Version**: 2.0  
**Based on**: LPG, C2H2, Diesel sync patterns  
**Last Updated**: March 2026  
**Covers**: 3 implemented gas types với 2-location pattern