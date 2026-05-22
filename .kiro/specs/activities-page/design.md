# Activities Page - Design Document

## Architecture

### Component Structure
```
ActivitiesPage (Main Container)
├── Summary Cards Row
│   ├── Total Emissions Card
│   ├── Scope 1 Card
│   ├── Scope 2 Card
│   └── Scope 3 Card
├── Main Table Card
│   ├── Header (Title + Action Buttons)
│   ├── Table Component
│   │   ├── Columns Configuration
│   │   ├── Pagination
│   │   ├── Sorting
│   │   └── Filtering
│   └── Loading/Error States
└── Create/Edit Modal
    └── Form Component
```

### State Management
```typescript
// Data states
const [activities, setActivities] = useState<ActivityWithDetails[]>([]);
const [emissionSources, setEmissionSources] = useState<EmissionSource[]>([]);
const [fuels, setFuels] = useState<Fuel[]>([]);
const [dataSources, setDataSources] = useState<DataSource[]>([]);

// UI states
const [loading, setLoading] = useState(false);
const [isModalVisible, setIsModalVisible] = useState(false);
const [editingActivity, setEditingActivity] = useState<Activity | null>(null);

// Pagination state
const [pagination, setPagination] = useState({
  current: 1,
  pageSize: 10,
  total: 0,
});

// Filter state
const [filters, setFilters] = useState({
  scope: undefined,
  sourceId: undefined,
  location: undefined,
});

// Summary state
const [summary, setSummary] = useState({
  total: 0,
  scope1: 0,
  scope2: 0,
  scope3: 0,
});
```

## API Integration

### Endpoints

#### 1. Get Activities (Paginated)
```
GET /api/activities
Query Params:
  - pageNumber: number (default: 1)
  - pageSize: number (default: 10)
  - scope: string (optional)
  - location: string (optional)
  - sortBy: string (optional)
  - sortOrder: 'asc' | 'desc' (optional)

Response:
{
  success: true,
  data: {
    items: Activity[],
    totalCount: number,
    pageNumber: number,
    pageSize: number
  }
}
```

#### 2. Create Activity
```
POST /api/activities
Body: CreateActivityDto
{
  sourceId: number,
  fuelId: number,
  quantity: number,
  equipmentName: string,
  location: string,
  dataSourceId: number,
  period: string, // YYYY-MM-DD
  inputMode: 'yearly' | 'monthly',
  isYearlyTotal: boolean
}

Response:
{
  success: true,
  data: ActivityDto,
  message: "Tạo hoạt động thành công"
}
```

#### 3. Update Activity
```
PUT /api/activities/{id}
Body: UpdateActivityDto (same as Create)

Response:
{
  success: true,
  data: ActivityDto,
  message: "Cập nhật hoạt động thành công"
}
```

#### 4. Delete Activity
```
DELETE /api/activities/{id}

Response:
{
  success: true,
  message: "Xóa hoạt động thành công"
}
```

#### 5. Get Reference Data
```
GET /api/emission-sources
Response: EmissionSource[]

GET /api/fuels
Response: Fuel[]

Data Sources: Static array in frontend
```

## UI Design

### Layout
```
┌─────────────────────────────────────────────────────────────┐
│  Summary Cards (4 columns)                                   │
│  ┌──────┐  ┌──────┐  ┌──────┐  ┌──────┐                    │
│  │Total │  │Scope1│  │Scope2│  │Scope3│                    │
│  └──────┘  └──────┘  └──────┘  └──────┘                    │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  Quản lý Hoạt động Phát thải    [Làm mới] [Xuất] [+ Thêm]  │
├─────────────────────────────────────────────────────────────┤
│  Table with columns:                                         │
│  │ Ngày │ Nguồn │ Phạm vi │ ... │ Trạng thái │ Thao tác │  │
│  ├──────┼───────┼─────────┼─────┼────────────┼──────────┤  │
│  │ ...  │  ...  │   ...   │ ... │    ...     │ [✏️][🗑️] │  │
│  └──────┴───────┴─────────┴─────┴────────────┴──────────┘  │
│                                                               │
│  Pagination: [< 1 2 3 4 5 >]                                │
└─────────────────────────────────────────────────────────────┘
```

### Modal Form Layout
```
┌─────────────────────────────────────────────────────────────┐
│  Thêm Hoạt động Mới                              [X]         │
├─────────────────────────────────────────────────────────────┤
│  ┌──────────────────────┐  ┌──────────────────────┐        │
│  │ Nguồn phát thải *    │  │ Nhiên liệu *         │        │
│  │ [Select with search] │  │ [Select with search] │        │
│  └──────────────────────┘  └──────────────────────┘        │
│                                                               │
│  ┌──────────────────────┐  ┌──────────────────────┐        │
│  │ Số lượng *           │  │ Thời gian *          │        │
│  │ [Number input]       │  │ [Date picker]        │        │
│  └──────────────────────┘  └──────────────────────┘        │
│                                                               │
│  ┌──────────────────────┐  ┌──────────────────────┐        │
│  │ Tên thiết bị *       │  │ Khu vực *            │        │
│  │ [Text input]         │  │ [Select]             │        │
│  └──────────────────────┘  └──────────────────────┘        │
│                                                               │
│  ┌──────────────────────┐  ┌──────────────────────┐        │
│  │ Nguồn dữ liệu *      │  │ Chế độ nhập *        │        │
│  │ [Select]             │  │ [Select]             │        │
│  └──────────────────────┘  └──────────────────────┘        │
│                                                               │
│  ☐ Tổng cả năm                                              │
│                                                               │
│                                    [Hủy]  [Tạo mới]         │
└─────────────────────────────────────────────────────────────┘
```

### Color Scheme
```css
/* Summary Cards */
--total-color: #000000;
--scope1-color: #cf1322; /* Red */
--scope2-color: #fa8c16; /* Orange */
--scope3-color: #52c41a; /* Green */

/* Table Tags */
--scope1-tag: red;
--scope2-tag: orange;
--scope3-tag: green;

/* Verification Status */
--verified: success (green);
--rejected: error (red);
--pending: warning (yellow);
```

## Data Flow

### Load Activities Flow
```
1. Component Mount
   ↓
2. useEffect triggers
   ↓
3. fetchActivities()
   ↓
4. setLoading(true)
   ↓
5. API Call: GET /api/activities
   ↓
6. Response received
   ↓
7. setActivities(data.items)
   ↓
8. setPagination({ total: data.totalCount })
   ↓
9. Calculate summary (scope1, scope2, scope3)
   ↓
10. setSummary(calculated)
    ↓
11. setLoading(false)
```

### Create Activity Flow
```
1. User clicks "Thêm hoạt động"
   ↓
2. setIsModalVisible(true)
   ↓
3. User fills form
   ↓
4. User clicks "Tạo mới"
   ↓
5. form.validateFields()
   ↓
6. Transform data (date format)
   ↓
7. API Call: POST /api/activities
   ↓
8. Success response
   ↓
9. message.success()
   ↓
10. setIsModalVisible(false)
    ↓
11. form.resetFields()
    ↓
12. fetchActivities() (refresh)
```

### Edit Activity Flow
```
1. User clicks Edit button
   ↓
2. setEditingActivity(record)
   ↓
3. form.setFieldsValue(record)
   ↓
4. setIsModalVisible(true)
   ↓
5. User modifies form
   ↓
6. User clicks "Cập nhật"
   ↓
7. form.validateFields()
   ↓
8. API Call: PUT /api/activities/{id}
   ↓
9. Success response
   ↓
10. message.success()
    ↓
11. Close modal & refresh
```

### Delete Activity Flow
```
1. User clicks Delete button
   ↓
2. Popconfirm shows
   ↓
3. User confirms
   ↓
4. API Call: DELETE /api/activities/{id}
   ↓
5. Success response
   ↓
6. message.success()
   ↓
7. fetchActivities() (refresh)
```

## Validation Rules

### Form Validation
```typescript
{
  sourceId: [
    { required: true, message: 'Vui lòng chọn nguồn phát thải' }
  ],
  fuelId: [
    { required: true, message: 'Vui lòng chọn nhiên liệu' }
  ],
  quantity: [
    { required: true, message: 'Vui lòng nhập số lượng' },
    { type: 'number', min: 0, message: 'Số lượng phải lớn hơn 0' }
  ],
  period: [
    { required: true, message: 'Vui lòng chọn thời gian' }
  ],
  equipmentName: [
    { required: true, message: 'Vui lòng nhập tên thiết bị' }
  ],
  location: [
    { required: true, message: 'Vui lòng chọn khu vực' }
  ],
  dataSourceId: [
    { required: true, message: 'Vui lòng chọn nguồn dữ liệu' }
  ],
  inputMode: [
    { required: true, message: 'Vui lòng chọn chế độ nhập' }
  ]
}
```

### Business Validation
```typescript
// Cannot edit verified activities
if (activity.verificationStatus === 'verified') {
  button.disabled = true;
}

// Cannot delete verified activities
if (activity.verificationStatus === 'verified') {
  button.disabled = true;
}

// Role-based access
// Create/Edit: Admin, DataEntry
// Delete: Admin only
```

## Error Handling

### API Errors
```typescript
try {
  await activitiesService.create(data);
  message.success('Tạo hoạt động thành công');
} catch (error: any) {
  if (error.errorFields) {
    // Form validation errors
    message.error('Vui lòng kiểm tra lại thông tin');
  } else {
    // API errors
    const errorMessage = error.response?.data?.message || 'Có lỗi xảy ra';
    message.error(errorMessage);
  }
}
```

### Network Errors
- 401: Auto logout (handled by axios interceptor)
- 403: Permission denied message
- 404: Not found message
- 500: Generic error message

## Performance Considerations

### Optimization Strategies
1. **Server-side pagination**: Only load 10 items at a time
2. **Lazy loading**: Load reference data once on mount
3. **Memoization**: Use useMemo for expensive calculations
4. **Debouncing**: Debounce search input (future)
5. **Caching**: Consider React Query for API caching (future)

### Loading States
- Table: Skeleton component
- Modal: Button loading state
- Summary cards: Skeleton component

## Accessibility

### ARIA Labels
```tsx
<Button aria-label="Thêm hoạt động mới">
<Button aria-label="Sửa hoạt động">
<Button aria-label="Xóa hoạt động">
<Table role="table" aria-label="Danh sách hoạt động phát thải">
```

### Keyboard Navigation
- Tab through form fields
- Enter to submit form
- Escape to close modal
- Arrow keys for table navigation

### Screen Reader Support
- Descriptive labels for all inputs
- Error messages announced
- Success messages announced
- Loading states announced

## Testing Strategy

### Unit Tests
- Form validation logic
- Data transformation functions
- Summary calculation
- Filter logic

### Integration Tests
- CRUD operations with mock API
- Pagination behavior
- Sorting behavior
- Filtering behavior

### E2E Tests
- Complete create flow
- Complete edit flow
- Complete delete flow
- Filter and pagination flow

## Future Enhancements (Phase 2)

1. **Advanced Search Panel**
   - Search by equipment name
   - Date range filter
   - Multiple filters

2. **Activity Detail View**
   - View-only modal
   - Verification history
   - Attachments list

3. **Bulk Import**
   - Excel upload
   - Data validation
   - Preview before import

4. **Export to Excel**
   - Export filtered data
   - Custom columns
   - Download with timestamp

5. **Attachments**
   - Upload files
   - Preview files
   - Download files
