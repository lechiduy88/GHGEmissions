// Core entity types based on the backend API

export interface Scope {
  id: number;
  name: string;
  description: string;
  icon?: string;
}

export interface Category {
  id: number;
  scopeId: number;
  name: string;
  description: string;
  icon?: string;
  order: number;
}

export interface EmissionSource {
  sourceId: number;
  sourceName: string;
  scope: '1' | '2' | '3';
  location: string; // VPIC1 or VPIC1-X
  category: string;
  description: string;
}

export interface Fuel {
  fuelId: number;
  fuelName: string;
  unit: string;
  emissionFactor: number;
  sourceReference: string;
  version: number;
  effectiveDate: string;
}

export interface Activity {
  activityId: number;
  sourceId: number;
  fuelId: number;
  quantity: number;
  unit: string;
  equipmentName: string;
  location: string; // VPIC1 or VPIC1-X
  dataSource: string;
  period: string;
  inputMode: 'yearly' | 'monthly';
  isYearlyTotal: boolean;
  createdBy: number;
  createdAt: string;
  updatedAt: string;
}

export interface Emission {
  emissionId: number;
  activityId: number;
  co2eq: number;
  scope: '1' | '2' | '3';
  calculationMethod: string;
  verifiedBy?: number;
  createdAt: string;
}

export interface DataSource {
  dataSourceId: number;
  sourceName: string;
  description: string;
  reliabilityLevel: 'high' | 'medium' | 'low';
}

export interface Verification {
  verificationId: number;
  activityId: number;
  verifiedBy: number;
  verificationDate: string;
  status: 'verified' | 'rejected';
  notes: string;
}

export interface Attachment {
  attachmentId: number;
  activityId: number;
  filePath: string;
  fileName: string;
  fileSize: number;
  fileType: string;
  uploadedBy: number;
  uploadedAt: string;
}

export interface Report {
  reportId: number;
  title: string;
  period: string;
  scope?: '1' | '2' | '3' | 'all';
  generatedBy: number;
  createdAt: string;
  filePath: string;
  format: 'pdf' | 'excel';
}

export interface DashboardSummary {
  totalCO2eq: number;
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
  co2eq: number;
  percentage: number;
}

export interface User {
  userId: number;
  username: string;
  email: string;
  role: 'Nhập liệu viên' | 'Kiểm định viên' | 'Quản trị viên';
}

export interface AuthResponse {
  token: string;
  refreshToken: string;
  user: User;
}

export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
}
