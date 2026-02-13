# Recharts Integration

This project uses **Recharts** for data visualization. Recharts is a composable charting library built on React components.

## Installation

Recharts and its TypeScript types are already installed:
- `recharts`: ^3.7.0
- `@types/recharts`: ^1.8.29

## Implemented Components

### TimeSeriesChart

A reusable line chart component that displays emissions data over time for all three scopes.

**Location:** `src/components/Charts/TimeSeriesChart.tsx`

**Features:**
- Displays separate lines for Scope 1, 2, and 3 emissions
- Responsive design using ResponsiveContainer
- Automatic conversion from kgCO2eq to tCO2eq for better readability
- Loading and empty state handling
- Customizable colors matching the scope theme (Scope 1: red, Scope 2: orange, Scope 3: green)

**Props:**
```typescript
interface TimeSeriesChartProps {
  data: TimeSeriesData[];
  loading?: boolean;
}
```

**Usage:**
```tsx
import TimeSeriesChart from '../components/Charts/TimeSeriesChart';

<TimeSeriesChart 
  data={timeSeriesData} 
  loading={loading} 
/>
```

### ScopePieChart

A reusable pie chart component that displays the percentage distribution of emissions across Scope 1, 2, and 3.

**Location:** `src/components/Charts/ScopePieChart.tsx`

**Features:**
- Displays percentage distribution for Scope 1, 2, and 3
- Color-coded slices matching scope theme (Scope 1: red, Scope 2: orange, Scope 3: green)
- Shows percentages directly on pie slices
- Interactive tooltips with formatted values in tCO2eq
- Responsive design using ResponsiveContainer
- Automatically filters out scopes with zero emissions
- Loading and empty state handling

**Props:**
```typescript
interface ScopePieChartProps {
  summary: DashboardSummary | null;
  loading?: boolean;
}
```

**Usage:**
```tsx
import ScopePieChart from '../components/Charts/ScopePieChart';

<ScopePieChart 
  summary={summary} 
  loading={loading} 
/>
```

## Usage Examples

### Time Series Chart (Line Chart)

```tsx
import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';

const data = [
  { month: '2024-01', scope1: 400, scope2: 240, scope3: 240 },
  { month: '2024-02', scope1: 300, scope2: 139, scope3: 221 },
  // ...
];

<ResponsiveContainer width="100%" height={300}>
  <LineChart data={data}>
    <CartesianGrid strokeDasharray="3 3" />
    <XAxis dataKey="month" />
    <YAxis />
    <Tooltip />
    <Legend />
    <Line type="monotone" dataKey="scope1" stroke="#8884d8" name="Phạm vi 1" />
    <Line type="monotone" dataKey="scope2" stroke="#82ca9d" name="Phạm vi 2" />
    <Line type="monotone" dataKey="scope3" stroke="#ffc658" name="Phạm vi 3" />
  </LineChart>
</ResponsiveContainer>
```

### Pie Chart (Scope Percentages)

```tsx
import { PieChart, Pie, Cell, Tooltip, Legend, ResponsiveContainer } from 'recharts';

const data = [
  { name: 'Phạm vi 1', value: 400 },
  { name: 'Phạm vi 2', value: 300 },
  { name: 'Phạm vi 3', value: 300 },
];

const COLORS = ['#0088FE', '#00C49F', '#FFBB28'];

<ResponsiveContainer width="100%" height={300}>
  <PieChart>
    <Pie
      data={data}
      cx="50%"
      cy="50%"
      labelLine={false}
      label={({ name, percent }) => `${name}: ${(percent * 100).toFixed(0)}%`}
      outerRadius={80}
      fill="#8884d8"
      dataKey="value"
    >
      {data.map((entry, index) => (
        <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
      ))}
    </Pie>
    <Tooltip />
    <Legend />
  </PieChart>
</ResponsiveContainer>
```

### Bar Chart (Top Sources)

```tsx
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';

const data = [
  { source: 'Lò hơi', co2eq: 4000 },
  { source: 'Điện', co2eq: 3000 },
  { source: 'Xe vận chuyển', co2eq: 2000 },
  // ...
];

<ResponsiveContainer width="100%" height={300}>
  <BarChart data={data}>
    <CartesianGrid strokeDasharray="3 3" />
    <XAxis dataKey="source" />
    <YAxis />
    <Tooltip />
    <Legend />
    <Bar dataKey="co2eq" fill="#8884d8" name="CO2eq (kg)" />
  </BarChart>
</ResponsiveContainer>
```

## Chart Types Needed for Dashboard

Based on the requirements (Yêu cầu 8), the dashboard needs:

1. **Time Series Chart**: Emissions over time (monthly/quarterly/yearly)
   - Use: `LineChart` or `AreaChart`
   
2. **Pie Chart**: Scope percentages (Scope 1, 2, 3)
   - Use: `PieChart`
   
3. **Bar Chart**: Top 5 emission sources
   - Use: `BarChart`

## Resources

- [Recharts Documentation](https://recharts.org/)
- [Recharts Examples](https://recharts.org/en-US/examples)
- [Recharts API Reference](https://recharts.org/en-US/api)
