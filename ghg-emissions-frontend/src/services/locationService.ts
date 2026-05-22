import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type { Location } from '../types/Location';

export const locationService = {
  // Get all locations
  getLocations: async (): Promise<Location[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.LOCATIONS);
    return response.data;
  },

  // Get location by ID
  getLocationById: async (id: number): Promise<Location> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.LOCATIONS}/${id}`);
    return response.data;
  },
};
