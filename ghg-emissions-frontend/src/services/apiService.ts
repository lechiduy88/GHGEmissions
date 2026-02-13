import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type {
  Scope,
  Category,
  EmissionSource,
  Fuel,
  Activity,
  DataSource,
  Verification,
  DashboardSummary,
  TimeSeriesData,
  TopSource,
  Report,
} from '../types';

// Scopes and Categories
export const scopesService = {
  getAll: async (): Promise<Scope[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.SCOPES);
    return response.data;
  },

  getCategories: async (scopeId: number): Promise<Category[]> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.SCOPES}/${scopeId}/categories`);
    return response.data;
  },
};

export const categoriesService = {
  getAll: async (): Promise<Category[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.CATEGORIES);
    return response.data;
  },

  create: async (category: Partial<Category>): Promise<Category> => {
    const response = await axiosInstance.post(API_ENDPOINTS.CATEGORIES, category);
    return response.data;
  },

  update: async (id: number, category: Partial<Category>): Promise<Category> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.CATEGORIES}/${id}`, category);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.CATEGORIES}/${id}`);
  },
};

// Emission Sources
export const emissionSourcesService = {
  getAll: async (): Promise<EmissionSource[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.EMISSION_SOURCES);
    return response.data;
  },

  getById: async (id: number): Promise<EmissionSource> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.EMISSION_SOURCES}/${id}`);
    return response.data;
  },

  create: async (source: Partial<EmissionSource>): Promise<EmissionSource> => {
    const response = await axiosInstance.post(API_ENDPOINTS.EMISSION_SOURCES, source);
    return response.data;
  },

  update: async (id: number, source: Partial<EmissionSource>): Promise<EmissionSource> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.EMISSION_SOURCES}/${id}`, source);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.EMISSION_SOURCES}/${id}`);
  },
};

// Fuels
export const fuelsService = {
  getAll: async (): Promise<Fuel[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.FUELS);
    return response.data;
  },

  getById: async (id: number): Promise<Fuel> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.FUELS}/${id}`);
    return response.data;
  },

  create: async (fuel: Partial<Fuel>): Promise<Fuel> => {
    const response = await axiosInstance.post(API_ENDPOINTS.FUELS, fuel);
    return response.data;
  },

  update: async (id: number, fuel: Partial<Fuel>): Promise<Fuel> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.FUELS}/${id}`, fuel);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.FUELS}/${id}`);
  },
};

// Activities
export const activitiesService = {
  getAll: async (params?: any): Promise<Activity[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.ACTIVITIES, { params });
    return response.data;
  },

  getById: async (id: number): Promise<Activity> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/${id}`);
    return response.data;
  },

  create: async (activity: Partial<Activity>): Promise<Activity> => {
    const response = await axiosInstance.post(API_ENDPOINTS.ACTIVITIES, activity);
    return response.data;
  },

  update: async (id: number, activity: Partial<Activity>): Promise<Activity> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.ACTIVITIES}/${id}`, activity);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.ACTIVITIES}/${id}`);
  },

  getSummary: async (params?: any): Promise<any> => {
    const response = await axiosInstance.get(API_ENDPOINTS.ACTIVITIES_SUMMARY, { params });
    return response.data;
  },

  export: async (params?: any): Promise<Blob> => {
    const response = await axiosInstance.get(API_ENDPOINTS.ACTIVITIES_EXPORT, {
      params,
      responseType: 'blob',
    });
    return response.data;
  },
};

// Data Sources
export const dataSourcesService = {
  getAll: async (): Promise<DataSource[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DATA_SOURCES);
    return response.data;
  },
};

// Verifications
export const verificationsService = {
  verify: async (activityId: number, notes: string): Promise<Verification> => {
    const response = await axiosInstance.post(`${API_ENDPOINTS.ACTIVITIES}/${activityId}/verify`, { notes });
    return response.data;
  },

  reject: async (activityId: number, reason: string): Promise<Verification> => {
    const response = await axiosInstance.post(`${API_ENDPOINTS.ACTIVITIES}/${activityId}/reject`, { reason });
    return response.data;
  },

  getAll: async (): Promise<Verification[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.VERIFICATIONS);
    return response.data;
  },
};

// Dashboard
export const dashboardService = {
  getSummary: async (params?: any): Promise<DashboardSummary> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.SUMMARY, { params });
    return response.data;
  },

  getByScope: async (params?: any): Promise<any> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.BY_SCOPE, { params });
    return response.data;
  },

  getByTime: async (params?: any): Promise<TimeSeriesData[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.BY_TIME, { params });
    return response.data;
  },

  getTopSources: async (params?: any): Promise<TopSource[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.TOP_SOURCES, { params });
    return response.data;
  },
};

// Reports
export const reportsService = {
  getAll: async (): Promise<Report[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.REPORTS);
    return response.data;
  },

  create: async (report: Partial<Report>): Promise<Report> => {
    const response = await axiosInstance.post(API_ENDPOINTS.REPORTS, report);
    return response.data;
  },

  download: async (id: number): Promise<Blob> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.REPORTS}/${id}/download`, {
      responseType: 'blob',
    });
    return response.data;
  },
};
