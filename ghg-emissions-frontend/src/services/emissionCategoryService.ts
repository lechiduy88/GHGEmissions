import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type { EmissionCategory } from '../types/EmissionCategory';

export const emissionCategoryService = {
  // Get all categories
  getAll: async (): Promise<EmissionCategory[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.EMISSION_CATEGORIES);
    return response.data;
  },

  getCategories: async (): Promise<EmissionCategory[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.EMISSION_CATEGORIES);
    return response.data;
  },

  // Get category by ID
  getById: async (id: number): Promise<EmissionCategory> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.EMISSION_CATEGORIES}/${id}`);
    return response.data;
  },

  getCategoryById: async (id: number): Promise<EmissionCategory> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.EMISSION_CATEGORIES}/${id}`);
    return response.data;
  },

  // CRUD operations
  create: async (category: Partial<EmissionCategory>): Promise<EmissionCategory> => {
    const response = await axiosInstance.post(API_ENDPOINTS.EMISSION_CATEGORIES, category);
    return response.data;
  },

  update: async (id: number, category: Partial<EmissionCategory>): Promise<EmissionCategory> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.EMISSION_CATEGORIES}/${id}`, category);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.EMISSION_CATEGORIES}/${id}`);
  },

  // Get categories by scope
  getCategoriesByScope: async (scopeName: string): Promise<EmissionCategory[]> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.EMISSION_CATEGORIES}/scope/${encodeURIComponent(scopeName)}`);
    return response.data;
  },
};
