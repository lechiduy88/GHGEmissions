# Activities Page - Developer Guide

## Quick Start

### Running the Application

```bash
# Frontend
cd ghg-emissions-frontend
npm install
npm run dev

# Backend (separate terminal)
cd GHGEmissions.API
dotnet run
```

### Accessing the Page

1. Navigate to `http://localhost:5173`
2. Login with credentials
3. Click "Hoạt động" in the sidebar

## Component Structure

```
ActivitiesPage.tsx (Main Component)
├── Summary Cards Section
│   ├── Total Emissions Card
│   ├── Scope 1 Card
│   ├── Scope 2 Card
│   └── Scope 3 Card
│
├── Advanced Search Panel (Collapsible)
│   ├── Equipment Name Input
│   ├── Date Range Picker
│   ├── Scope Select
│   ├── Source Select
│   ├── Fuel Select
│   ├── Category Select
│   ├── Location Select
│   ├── Verification Status Select
│   └── Action Buttons (Search, Reset)
│
├── Main Table Card
│   ├── Header with Action Buttons
│   │   ├── Refresh Button
│   │   ├── Download Template Button
│   │   ├── Import Button
│   │   ├── Export Button
│   │   └── Add Activity Button
│   │
│   └── Activities Table
│       ├── Columns (Date, Source, Scope, Category, Fuel, Quantity, CO2eq, Location, Status, Actions)
│       ├── Pagination
│       ├── Sorting
│       └── Row Actions (View, Edit, Delete)
│
├── Create/Edit Modal
│   └── Form with Fields
│       ├── Emission Source (Select)
│       ├── Fuel (Select)
│       ├── Quantity (Number)
│       ├── Period (Date)
│       ├── Equipment Name (Text)
│       ├── Location (Select)
│       ├── Data Source (Select)
│       ├── Input Mode (Select)
│       └── Is Yearly Total (Checkbox)
│
├── Detail View Modal
│   └── Tabs
│       ├── Info Tab (Descriptions)
│       ├── Emission Tab (Calculations)
│       ├── Verification Tab (Timeline)
│       └── Attachments Tab (Placeholder)
│
└── Import Modal
    ├── File Upload (Dragger)
    ├── Preview Table
    └── Results Display
```

## State Management

### Main States

```typescript
// Data
const [activities, setActivities] = useState<ActivityWithDetails[]>([]);
const [emissionSources, setEmissionSources] = useState<EmissionSource[]>([]);
const [fuels, setFuels] = useState<Fuel[]>([]);
const [dataSources, setDataSources] = useState<DataSource[]>([]);
const [categories, setCategories] = useState<Category[]>([]);

// UI States
const [loading, setLoading] = useState(false);
const [isModalVisible, setIsModalVisible] = useState(false);
const [editingActivity, setEditingActivity] = useState<ActivityWithDetails | null>(null);
const [searchPanelOpen, setSearchPanelOpen] = useState(false);
const [detailModalVisible, setDetailModalVisible] = useState(false);
const [viewingActivity, setViewingActivity] = useState<ActivityWithDetails | null>(null);
const [importModalVisible, setImportModalVisible] = useState(false);

// Pagination & Filters
const [pagination, setPagination] = useState({ current: 1, pageSize: 10, total: 0 });
const [filters, setFilters] = useState({ /* filter object */ });
const [sortBy, setSortBy] = useState<string | undefined>(undefined);
const [sortOrder, setSortOrder] = useState<string | undefined>(undefined);

// Summary
const [summary, setSummary] = useState({ total: 0, scope1: 0, scope2: 0, scope3: 0 });

// Import
const [importFile, setImportFile] = useState<File | null>(null);
const [importPreviewData, setImportPreviewData] = useState<any[]>([]);
const [importLoading, setImportLoading] = useState(false);
const [importResults, setImportResults] = useState<any>(null);
```

## Key Functions

### Data Fetching

```typescript
// Fetch activities with pagination and filters
const fetchActivities = async () => {
  setLoading(true);
  try {
    const params = {
      pageNumber: pagination.current,
      pageSize: pagination.pageSize,
      ...filters,
      sortBy,
      sortOrder,
    };
    const response = await activitiesService.getAll(params);
    setActivities(response.items);
    setPagination({ ...pagination, total: response.totalCount });
    calculateSummary(response.items);
  } catch (error) {
    message.error('Error loading activities');
  } finally {
    setLoading(false);
  }
};

// Fetch reference data
const fetchEmissionSources = async () => { /* ... */ };
const fetchFuels = async () => { /* ... */ };
const fetchDataSources = async () => { /* ... */ };
const fetchCategories = async () => { /* ... */ };
```

### CRUD Operations

```typescript
// Create
const handleCreate = () => {
  setEditingActivity(null);
  form.resetFields();
  setIsModalVisible(true);
};

const handleModalOk = async () => {
  const values = await form.validateFields();
  const activityData = {
    ...values,
    period: values.period.format('YYYY-MM-DD'),
  };
  
  if (editingActivity) {
    await activitiesService.update(editingActivity.activityId, activityData);
  } else {
    await activitiesService.create(activityData);
  }
  
  setIsModalVisible(false);
  fetchActivities();
};

// Edit
const handleEdit = (record: ActivityWithDetails) => {
  setEditingActivity(record);
  form.setFieldsValue({
    ...record,
    period: dayjs(record.period),
  });
  setIsModalVisible(true);
};

// Delete
const handleDelete = async (id: number) => {
  await activitiesService.delete(id);
  message.success('Deleted successfully');
  fetchActivities();
};

// View
const handleViewDetail = (record: ActivityWithDetails) => {
  setViewingActivity(record);
  setDetailModalVisible(true);
};
```

### Search & Filter

```typescript
const handleSearch = () => {
  const values = searchForm.getFieldsValue();
  const newFilters = {
    equipmentName: values.equipmentName,
    scope: values.scope,
    sourceId: values.sourceId,
    fuelId: values.fuelId,
    categoryId: values.categoryId,
    location: values.location,
    verificationStatus: values.verificationStatus,
    startDate: values.dateRange?.[0]?.format('YYYY-MM-DD'),
    endDate: values.dateRange?.[1]?.format('YYYY-MM-DD'),
  };
  
  setFilters(newFilters);
  setPagination({ ...pagination, current: 1 });
};

const handleResetFilters = () => {
  searchForm.resetFields();
  setFilters({});
  setPagination({ ...pagination, current: 1 });
};
```

### Import/Export

```typescript
// Download template
const handleDownloadTemplate = () => {
  const csvContent = /* CSV template */;
  const blob = new Blob([csvContent], { type: 'text/csv' });
  // Download logic
};

// Handle file upload
const handleFileUpload = (file: File) => {
  const reader = new FileReader();
  reader.onload = (e) => {
    // Parse CSV and set preview data
  };
  reader.readAsText(file);
  return false; // Prevent auto upload
};

// Submit import
const handleImportSubmit = async () => {
  // Call bulk import API
  // Show results
};

// Export
const handleExport = async () => {
  const blob = await activitiesService.export(filters);
  // Download blob
};
```

### Print

```typescript
const handlePrintDetail = () => {
  const printWindow = window.open('', '_blank');
  const printContent = /* HTML template */;
  printWindow.document.write(printContent);
  printWindow.document.close();
};
```

## API Integration

### Endpoints Used

```typescript
// Activities
GET    /api/activities              // List with pagination
GET    /api/activities/{id}         // Get by ID
POST   /api/activities              // Create
PUT    /api/activities/{id}         // Update
DELETE /api/activities/{id}         // Delete
GET    /api/activities/export       // Export

// Reference Data
GET    /api/emission-sources        // List sources
GET    /api/fuels                   // List fuels
GET    /api/categories              // List categories
// Data sources are static in frontend
```

### Request/Response Examples

#### Create Activity
```typescript
// Request
POST /api/activities
{
  "sourceId": 1,
  "fuelId": 1,
  "quantity": 100,
  "equipmentName": "Generator 1",
  "location": "VPIC1",
  "dataSourceId": 2,
  "period": "2024-01-01",
  "inputMode": "monthly",
  "isYearlyTotal": false
}

// Response
{
  "success": true,
  "data": {
    "activityId": 123,
    "sourceName": "Diesel Generator",
    "scope": "1",
    "co2eq": 26500,
    // ... other fields
  },
  "message": "Tạo hoạt động thành công"
}
```

#### List Activities
```typescript
// Request
GET /api/activities?pageNumber=1&pageSize=10&scope=1&location=VPIC1

// Response
{
  "success": true,
  "data": {
    "items": [ /* activities */ ],
    "totalCount": 150,
    "pageNumber": 1,
    "pageSize": 10
  }
}
```

## Styling

### Color Scheme

```typescript
// Scope colors
const getScopeColor = (scope: string) => {
  switch (scope) {
    case '1': return 'red';      // #cf1322
    case '2': return 'orange';   // #fa8c16
    case '3': return 'green';    // #52c41a
    default: return 'default';
  }
};

// Verification status colors
const getVerificationColor = (status: string) => {
  switch (status) {
    case 'verified': return 'success';  // green
    case 'rejected': return 'error';    // red
    case 'pending': return 'warning';   // yellow
    default: return 'default';
  }
};
```

### Responsive Breakpoints

```typescript
// Ant Design Grid
<Row gutter={16}>
  <Col span={6}>  // 4 columns on desktop
  <Col span={12}> // 2 columns on tablet
  <Col span={24}> // 1 column on mobile
</Row>
```

## Common Tasks

### Adding a New Filter

1. Add state to filters object
2. Add Form.Item to search panel
3. Update handleSearch to include new filter
4. Update handleResetFilters
5. Backend should handle the new filter parameter

### Adding a New Column

1. Add to columns array in table
2. Update ActivityWithDetails interface if needed
3. Ensure backend returns the data
4. Add to detail view modal if relevant

### Modifying Form Fields

1. Update Form.Item in modal
2. Update validation rules
3. Update CreateActivityDto/UpdateActivityDto types
4. Update backend DTO if needed

## Debugging Tips

### Common Issues

1. **Activities not loading**
   - Check API endpoint is running
   - Check authentication token
   - Check browser console for errors
   - Verify pagination parameters

2. **Form validation failing**
   - Check validation rules
   - Verify field names match
   - Check required fields

3. **Import not working**
   - Verify CSV format matches template
   - Check file encoding (UTF-8)
   - Verify data types

4. **Export not downloading**
   - Check backend endpoint
   - Verify blob handling
   - Check browser download settings

### Debug Mode

```typescript
// Add console logs
console.log('Activities:', activities);
console.log('Filters:', filters);
console.log('Pagination:', pagination);

// Check API responses
const response = await activitiesService.getAll(params);
console.log('API Response:', response);
```

## Performance Optimization

### Current Optimizations

1. Server-side pagination (10 items per page)
2. Lazy loading of reference data
3. Efficient state updates
4. Minimal re-renders

### Future Optimizations

1. Debounce search input
2. Memoize expensive calculations
3. Virtual scrolling for large lists
4. React Query for caching

## Testing

### Manual Testing Checklist

```bash
# CRUD Operations
[ ] Create new activity
[ ] Edit existing activity
[ ] Delete activity
[ ] View activity details

# Search & Filter
[ ] Search by equipment name
[ ] Filter by date range
[ ] Filter by scope
[ ] Filter by multiple criteria
[ ] Reset filters

# Import/Export
[ ] Download template
[ ] Upload CSV file
[ ] Preview import data
[ ] View import results
[ ] Export activities

# UI/UX
[ ] Pagination works
[ ] Sorting works
[ ] Loading states show
[ ] Error messages display
[ ] Success messages display
[ ] Modals open/close
[ ] Print functionality works
```

### Unit Test Examples

```typescript
// Test summary calculation
test('calculates summary correctly', () => {
  const activities = [
    { scope: '1', co2eq: 1000 },
    { scope: '2', co2eq: 2000 },
    { scope: '3', co2eq: 3000 },
  ];
  
  const summary = calculateSummary(activities);
  
  expect(summary.scope1).toBe(1000);
  expect(summary.scope2).toBe(2000);
  expect(summary.scope3).toBe(3000);
  expect(summary.total).toBe(6000);
});
```

## Troubleshooting

### Issue: "Cannot read property of undefined"
**Solution:** Check if data is loaded before accessing properties. Use optional chaining `?.`

### Issue: "Network Error"
**Solution:** Verify backend is running and CORS is configured

### Issue: "Validation failed"
**Solution:** Check form field names match validation rules

### Issue: "Import preview not showing"
**Solution:** Verify CSV format and file encoding

## Resources

- [Ant Design Documentation](https://ant.design/)
- [React Documentation](https://react.dev/)
- [TypeScript Documentation](https://www.typescriptlang.org/)
- [Day.js Documentation](https://day.js.org/)

---

**For Questions:** Contact the development team
**Last Updated:** 2026-02-24
