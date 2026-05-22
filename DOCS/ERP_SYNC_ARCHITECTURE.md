# KIẾN TRÚC ERP SYNC - THIẾT KẾ CÓ THỂ MỞ RỘNG

## 🎯 TRIẾT LÝ THIẾT KẾ

**Hiện tại**: Chỉ implement LPG Gas  
**Tương lai**: Kiến trúc sẵn sàng mở rộng cho các hạng mục khác  
**Nguyên tắc**: Code đơn giản, cấu trúc có thể mở rộng  

---

## 🏗️ KIẾN TRÚC HIỆN TẠI

### ✅ ĐÃ IMPLEMENT
- **LPG Gas**: Đồng bộ hoàn chỉnh cho 2 địa điểm
- **IPCC Calculation**: Tính toán phát thải chuẩn quốc tế
- **Hardcoded Logic**: Code trực tiếp cho LPG để đảm bảo ổn định

### 🔮 THIẾT KẾ CHO TƯƠNG LAI
- **Configuration Structure**: JSON template sẵn sàng cho hạng mục mới
- **Extensible Architecture**: Có thể thêm generic methods khi cần
- **Scalable Database**: Cấu trúc DB hỗ trợ nhiều loại nhiên liệu

---

## 📋 HẠNG MỤC HIỆN TẠI

| ID | Code | Tên | Status | Implementation |
|----|------|-----|--------|----------------|
| 1 | LPG | LPG Gas | ✅ Active | Hardcoded trong SyncController |

### 🔧 HẠNG MỤC TƯƠNG LAI (Ví dụ cấu trúc)
- Diesel Oil (CH03FU0002)
- Electricity (CH03EL0001)  
- Natural Gas (CH03FU0004)
- *...có thể thêm khi cần*

---

## 🚀 API ENDPOINTS

### Endpoint chính (Production)
```http
POST /api/sync/erp-data
{
  "year": 2025,
  "month": 2
}
```
**Mô tả**: Đồng bộ LPG cho 2 địa điểm (Khai Quang + Bá Thiện)

---

## 🧮 CÔNG THỨC TÍNH PHÁT THẢI (LPG)

### IPCC Formula cho LPG:
1. **Nhiệt lượng (TJ)** = `Quantity_kg × 47.3 × 10⁻⁶`
2. **CO2 (tấn)** = `TJ × 63100 / 1000`
3. **CH4 (tấn)** = `TJ × 1 / 1000`
4. **N2O (tấn)** = `TJ × 0.1 / 1000`
5. **Tổng CO2e (tấn)** = `CO2 + (CH4 × 27.9) + (N2O × 273)`

---

## 📊 RESPONSE FORMAT

### Thành công:
```json
{
  "success": true,
  "message": "Đã đồng bộ dữ liệu LPG ERP thành công cho tháng 2/2025",
  "totalActivities": 2,
  "results": [
    {
      "locationCode": "KQ",
      "locationName": "Khai Quang",
      "quantity": 800.25,
      "co2e": 2.27,
      "status": "success"
    },
    {
      "locationCode": "BT", 
      "locationName": "Bá Thiện",
      "quantity": 700.25,
      "co2e": 1.98,
      "status": "success"
    }
  ]
}
```

---

## 🔄 QUY TRÌNH ĐỒNG BỘ

1. **Input Validation**: Kiểm tra year, month
2. **ERP Connection**: Kết nối database VPIC1_NEW
3. **Query Execution**: 
   - Khai Quang: TB012 NOT IN (danh sách)
   - Bá Thiện: TB012 IN (danh sách)
4. **IPCC Calculation**: Tính CO2e theo công thức chuẩn
5. **Database Update**: Lưu/cập nhật Activities
6. **Response**: Trả về kết quả chi tiết

---

## 🛠️ HƯỚNG MỞ RỘNG TƯƠNG LAI

### Khi cần thêm hạng mục mới:

#### Option 1: Hardcode (Đơn giản)
- Thêm method riêng cho hạng mục mới
- Copy logic từ LPG, sửa parameters
- Ưu điểm: Đơn giản, ổn định
- Nhược điểm: Duplicate code

#### Option 2: Generic (Phức tạp hơn)
- Implement generic method đọc từ configuration
- Sử dụng `ERP_Sync_Configuration.json`
- Ưu điểm: Linh hoạt, ít code
- Nhược điểm: Phức tạp hơn, khó debug

### Cấu trúc Configuration sẵn sàng:
```json
{
  "erpSyncItems": [
    {
      "id": 2,
      "name": "Diesel Oil",
      "erpProductCode": "CH03FU0002",
      "emissionFactors": {
        "NCV": 43.0,
        "EF_CO2": 74100
      },
      "locations": [...],
      "isActive": true
    }
  ]
}
```

---

## 🎯 LỢI ÍCH THIẾT KẾ

✅ **Đơn giản hiện tại**: Code trực tiếp cho LPG, dễ hiểu và maintain  
✅ **Sẵn sàng mở rộng**: Cấu trúc và template đã chuẩn bị  
✅ **Linh hoạt**: Có thể chọn hardcode hoặc generic khi mở rộng  
✅ **Ổn định**: LPG hoạt động độc lập, không ảnh hưởng bởi thay đổi tương lai  
✅ **Maintainable**: Code đơn giản, dễ debug và fix lỗi  

---

**Ngày thiết kế**: 2026-03-12  
**Phiên bản**: 1.0 - LPG Only  
**Kiến trúc**: Extensible but Simple

---

## 🔧 CẤU HÌNH SYSTEM

### File Configuration: `ERP_Sync_Configuration.json`

```json
{
  "erpSyncItems": [
    {
      "id": 1,
      "name": "LPG Gas",
      "code": "LPG",
      "description": "Khí gas LPG cho sấy sơn và lò nung",
      "erpProductCode": "CH03FU0001",
      "categoryId": 3,
      "fuelId": 2,
      "dataSourceId": 3,
      "emissionFactors": {
        "NCV": 47.3,
        "EF_CO2": 63100,
        "EF_CH4": 1,
        "EF_N2O": 0.1,
        "GWP_CH4": 27.9,
        "GWP_N2O": 273
      },
      "locations": [
        {
          "locationId": 1,
          "locationName": "Khai Quang",
          "tb012Condition": "NOT IN",
          "tb012Values": ["NL06","BTNL06","LK06","BTLK06","TP06","BTTP06"]
        },
        {
          "locationId": 2,
          "locationName": "Bá Thiện",
          "tb012Condition": "IN",
          "tb012Values": ["NL06","BTNL06","LK06","BTLK06","TP06","BTTP06"]
        }
      ],
      "isActive": true
    }
  ]
}
```

---

## 🚀 API ENDPOINTS

### Endpoint chính (Production)
```http
POST /api/sync/erp-data
Content-Type: application/json

{
  "year": 2025,
  "month": 2
}
```
**Mô tả**: Đồng bộ LPG cho 2 địa điểm (Khai Quang + Bá Thiện)

---

## 🧮 CÔNG THỨC TÍNH PHÁT THẢI IPCC

### Cho nhiên liệu (LPG, Diesel, Gasoline, Natural Gas, Coal):

1. **Nhiệt lượng (TJ)** = `Quantity_kg × NCV × 10⁻⁶`
2. **CO2 (tấn)** = `TJ × EF_CO2 / 1000`
3. **CH4 (tấn)** = `TJ × EF_CH4 / 1000`
4. **N2O (tấn)** = `TJ × EF_N2O / 1000`
5. **Tổng CO2e (tấn)** = `CO2 + (CH4 × GWP_CH4) + (N2O × GWP_N2O)`

### Cho điện và nguyên vật liệu:

- **CO2e (tấn)** = `Quantity × EF_CO2`

---

## 📊 RESPONSE FORMAT

### Thành công:
```json
{
  "success": true,
  "message": "Đã đồng bộ 13 hạng mục ERP cho tháng 2/2025",
  "totalItems": 13,
  "totalActivities": 26,
  "results": [
    {
      "itemId": 1,
      "itemCode": "LPG",
      "itemName": "LPG Gas",
      "totalQuantity": 1500.50,
      "totalCO2e": 4.25,
      "locations": [
        {
          "locationId": 1,
          "locationName": "Khai Quang",
          "quantity": 800.25,
          "co2e": 2.27,
          "status": "success"
        },
        {
          "locationId": 2,
          "locationName": "Bá Thiện",
          "quantity": 700.25,
          "co2e": 1.98,
          "status": "success"
        }
      ]
    }
  ]
}
```

---

## 🔄 QUY TRÌNH ĐỒNG BỘ

1. **Load Configuration** từ `ERP_Sync_Configuration.json`
2. **Filter Active Items** (chỉ xử lý items có `isActive: true`)
3. **Foreach Item**:
   - Foreach Location của item đó
   - Build SQL query với TB012 condition riêng
   - Execute query lấy quantity từ ERP
   - Calculate CO2e theo IPCC
   - Save/Update Activity trong database
4. **Return Results** với thông tin chi tiết

---

## 🛠️ QUẢN LÝ VÀ BẢO TRÌ

### Thêm hạng mục mới:
1. Thêm vào `ERP_Sync_Configuration.json`
2. Đảm bảo có CategoryId và FuelId tương ứng trong database
3. Set `isActive: true`

### Tạm dừng hạng mục:
- Set `isActive: false` trong configuration

### Cập nhật hệ số phát thải:
- Sửa `emissionFactors` trong configuration

### Thêm/sửa địa điểm:
- Cập nhật mảng `locations` và `tb012Values`

---

## 🎯 LỢI ÍCH KIẾN TRÚC MỚI

✅ **Scalable**: Dễ dàng thêm hạng mục mới  
✅ **Maintainable**: Tất cả logic tập trung  
✅ **Configurable**: Không cần sửa code khi thay đổi  
✅ **Reliable**: Xử lý lỗi từng item riêng biệt  
✅ **Flexible**: Đồng bộ theo nhu cầu  
✅ **Consistent**: Áp dụng cùng 1 chuẩn IPCC  

---

**Ngày tạo**: 2026-03-12  
**Version**: 1.0  
**Tác giả**: Kiro AI Assistant