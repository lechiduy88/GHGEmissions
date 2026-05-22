// Location types matching the new database schema

export interface Location {
  locationId: number;
  locationCode: string;
  locationName: string;
  description?: string;
  address?: string;
  displayOrder: number;
}
