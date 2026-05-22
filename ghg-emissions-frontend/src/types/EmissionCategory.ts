// EmissionCategory types matching the new database schema

export interface EmissionCategory {
  categoryId: number;
  categoryName: string;
  description?: string;
  icon?: string;
  scopeName: string;
}
