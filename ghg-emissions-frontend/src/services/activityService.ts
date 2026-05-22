import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type { 
  Activity, 
  CreateActivityRequest, 
  UpdateActivityRequest, 
  AttachmentInfo,
  ActivitySummaryResponseDto,
  ImportExcelActivityDto,
  ImportExcelResponse
} from '../types/Activity';
import type { ActivityFilterDto } from '../types';

interface PagedResult {
  items: Activity[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export const activityService = {
  // Get all activities
  getActivities: async (params?: ActivityFilterDto): Promise<PagedResult> => {
    const response = await axiosInstance.get(API_ENDPOINTS.ACTIVITIES, { params });
    return response.data;
  },

  // Get activity by ID
  getActivityById: async (id: number): Promise<Activity> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/${id}`);
    return response.data;
  },

  // Create new activity
  createActivity: async (activity: CreateActivityRequest): Promise<Activity> => {
    const response = await axiosInstance.post(API_ENDPOINTS.ACTIVITIES, activity);
    return response.data;
  },

  // Update activity
  updateActivity: async (id: number, activity: UpdateActivityRequest): Promise<Activity> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.ACTIVITIES}/${id}`, activity);
    return response.data;
  },

  // Delete activity
  deleteActivity: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.ACTIVITIES}/${id}`);
  },

  // Upload attachment
  uploadAttachment: async (activityId: number, file: File): Promise<AttachmentInfo> => {
    const formData = new FormData();
    formData.append('file', file);

    const response = await axiosInstance.post(
      `${API_ENDPOINTS.ACTIVITIES}/${activityId}/attachments`,
      formData,
      {
        headers: { 'Content-Type': 'multipart/form-data' }
      }
    );
    return response.data;
  },

  // Delete attachment
  deleteAttachment: async (activityId: number, fileName: string): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.ACTIVITIES}/${activityId}/attachments/${encodeURIComponent(fileName)}`);
  },

  // Get activities by year
  getActivitiesByYear: async (year: number): Promise<Activity[]> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/year/${year}`);
    return response.data;
  },

  // Get activities by scope
  getActivitiesByScope: async (scopeName: string): Promise<Activity[]> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/scope/${encodeURIComponent(scopeName)}`);
    return response.data;
  },

  // Get activities summary
  getSummary: async (params?: { yearFrom?: number; monthFrom?: number; yearTo?: number; monthTo?: number }): Promise<ActivitySummaryResponseDto> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/summary`, { params });
    return response.data;
  },

  // Export activities
  export: async (params?: ActivityFilterDto): Promise<Blob> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.ACTIVITIES}/export`, {
      params,
      responseType: 'blob',
    });
    return response.data;
  },

  // Import activities from Excel (GHG-1-05, GHG-1-14, GHG-1-15)
  importExcelActivities: async (data: ImportExcelActivityDto): Promise<ImportExcelResponse> => {
    const response = await axiosInstance.post(`${API_ENDPOINTS.ACTIVITIES}/import-excel`, data);
    return response.data.data; // Extract data from ApiResponseDto
  },
};
