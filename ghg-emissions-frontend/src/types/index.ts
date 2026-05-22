// Core entity types based on the new database schema

// Import and re-export new schema types
export * from './Activity';
export * from './EmissionCategory';
export * from './Location';

// Fuel types (preserved - no schema changes)
export interface Fuel {
  fuelId: number;
  fuelName: string;
  unit: string;
  emissionFactor: number;
  sourceReference?: string;
  version?: string;
  effectiveDate?: string;
}

// DataSource types (preserved - no schema changes)
export interface DataSource {
  dataSourceId: number;
  sourceName: string;
  description?: string;
  reliabilityLevel: string;
}

// Activity filter and pagination types
export interface ActivityFilterDto {
  scope?: string;
  categoryId?: number;
  sourceName?: string;
  fuelId?: number;
  yearFrom?: number;
  monthFrom?: number;
  yearTo?: number;
  monthTo?: number;
  locationId?: number;
  createdBy?: number;
  dataSourceId?: number;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortOrder?: string;
}

export interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

// Report types (preserved - no schema changes)
export interface Report {
  reportId: number;
  title: string;
  period: string;
  scope?: string;
  generatedBy: number;
  filePath: string;
  format: string;
}

// Dashboard and analytics types
export interface DashboardSummary {
  totalCO2e: number;
  scope1: number;
  scope2: number;
  scope3: number;
  scope1Percentage: number;
  scope2Percentage: number;
  scope3Percentage: number;
  period: {
    from: string;
    to: string;
  };
}

export interface TimeSeriesData {
  period: string;
  scope1: number;
  scope2: number;
  scope3: number;
  total: number;
}

export interface TopSource {
  sourceName: string;
  scope?: string;
  category?: string;
  CO2e: number;
  percentage: number;
}

// User and authentication types (preserved - no schema changes)
export interface User {
  userId: number;
  username: string;
  email: string;
  role: 'Admin' | 'Người nhập liệu';
}

export interface AuthResponse {
  token: string;
  refreshToken: string;
  user: User;
}

// API response wrapper
export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
}

export interface ScopeEmission {
  scopeId: number;
  scopeName: string;
  description?: string;
  totalCO2eq: number;
  percentage: number;
  activityCount: number;
}

export interface DashboardFilterDto {
  yearFrom?: number;
  monthFrom?: number;
  yearTo?: number;
  monthTo?: number;
  locationId?: number;
  groupBy?: string;
  top?: number;
  _t?: number;
}


