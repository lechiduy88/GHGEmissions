// Activity types matching the new database schema

export interface Activity {
  activityId: number;
  sourceName: string;
  categoryId: number;
  scopeName: string;
  categoryName: string;
  fuelId: number;
  fuelName: string;
  quantity: number;
  unit?: string;
  equipmentName: string;
  dataSourceId: number;
  dataSourceName: string;
  createdBy: number;
  createdByName: string;
  year: number;
  month: number;
  CO2e?: number;
  calculationMethod?: string;
  locationId?: number;
  locationName?: string;
  createdAt: string;
  updatedAt?: string;
  updatedBy?: number;
  updatedByName?: string;
  attachments?: AttachmentInfo[];
}

export interface AttachmentInfo {
  fileName: string;
  filePath: string;
  fileType: string;
  fileSize: number;
  uploadedAt: string;
}

export interface CreateActivityRequest {
  sourceName: string;
  categoryId: number;
  fuelId: number;
  quantity: number;
  equipmentName: string;
  dataSourceId: number;
  createdBy?: number;
  year: number;
  month: number;
  locationId?: number;
  CO2eq?: number; // Optional: Pre-calculated CO2e for special cases (e.g., GHG-1-05)
  attachments?: AttachmentInfo[];
  totalBottles?: number;
  usedBottles?: number;
  NvKhongKTX?: number;
  NvOKTX?: number;
  NgayLamViec?: number;
  NgayOKTX?: number;
}

export interface UpdateActivityRequest {
  sourceName?: string;
  categoryId?: number;
  fuelId?: number;
  quantity?: number;
  equipmentName?: string;
  dataSourceId?: number;
  year?: number;
  month?: number;
  locationId?: number;
  attachments?: AttachmentInfo[];
  totalBottles?: number;
  usedBottles?: number;
  NvKhongKTX?: number;
  NvOKTX?: number;
  NgayLamViec?: number;
  NgayOKTX?: number;
}

export interface ActivitySummaryDto {
  scope: string;
  category: string;
  totalCO2eq: number;
  activityCount: number;
}

export interface ActivitySummaryResponseDto {
  totalCO2eq: number;
  byScope: ActivitySummaryDto[];
  byCategory: ActivitySummaryDto[];
}

export interface ExcelRowData {
  Date?: string;
  Vehicle?: string;
  FuelType?: string;
  Quantity: number;
  InvoiceNumber?: string;
}

export interface ExcelSheetData {
  SheetName: string;
  Rows: ExcelRowData[];
}

export interface ImportExcelActivityDto {
  CategoryId: number;
  Year: number;
  Month: number;
  LocationId?: number;
  DataSourceId: number;
  Sheets: ExcelSheetData[];
  ExcelFileBase64?: string;
  ExcelFileName?: string;
}

export interface ImportExcelResponse {
  success: boolean;
  totalSheets: number;
  totalRows: number;
  totalQuantity: number;
  CO2eq: number;
  message: string;
  errors: string[];
  createdActivity?: Activity;
}

