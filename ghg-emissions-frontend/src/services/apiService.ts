import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type {
  Fuel,
  DataSource,
  DashboardSummary,
  TimeSeriesData,
  TopSource,
  Report,
  ScopeEmission,
  DashboardFilterDto,
} from '../types';
import { activityService } from './activityService';
import { emissionCategoryService } from './emissionCategoryService';
import { locationService } from './locationService';
import { userService } from './userService';
import i18n from '../i18n/config';

// Helper function to translate data source names
const translateDataSourceName = (sourceId: number): string => {
  const t = i18n.t.bind(i18n);
  const mapping: Record<number, string> = {
    2: t('dataSources.invoice'),
    3: t('dataSources.warehouseReport'),
    6: t('dataSources.hrStatistics'),
    7: t('dataSources.safetyDept'),
    8: t('dataSources.meter'),
  };
  return mapping[sourceId] || '';
};

// Helper function to translate data source descriptions
const translateDataSourceDesc = (sourceId: number): string => {
  const t = i18n.t.bind(i18n);
  const mapping: Record<number, string> = {
    2: t('dataSources.invoiceDesc'),
    3: t('dataSources.warehouseReportDesc'),
    6: t('dataSources.hrStatisticsDesc'),
    7: t('dataSources.safetyDeptDesc'),
    8: t('dataSources.meterDesc'),
  };
  return mapping[sourceId] || '';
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

// Data Sources
export const dataSourcesService = {
  getAll: async (): Promise<DataSource[]> => {
    const sources = [
      {
        dataSourceId: 2,
        sourceName: 'Hóa đơn mua hàng',
        description: 'Hóa đơn mua điện, nhiên liệu, xăng từ nhà cung cấp',
        reliabilityLevel: 'high',
      },
      {
        dataSourceId: 3,
        sourceName: 'Báo cáo xuất kho / Thống kê',
        description: 'Dữ liệu từ báo cáo xuất kho QLK, thống kê phòng ban',
        reliabilityLevel: 'medium',
      },
      {
        dataSourceId: 6,
        sourceName: 'Thống kê nhân sự',
        description: 'Số người hàng tháng từ phòng Nhân sự',
        reliabilityLevel: 'medium',
      },
      {
        dataSourceId: 7,
        sourceName: 'Thống kê phòng ATMT',
        description: 'Dữ liệu từ phòng An toàn Môi trường',
        reliabilityLevel: 'medium',
      },
      {
        dataSourceId: 8,
        sourceName: 'Đồng hồ đo',
        description: 'Dữ liệu theo dõi đồng hồ tại lò',
        reliabilityLevel: 'high',
      },
    ];
    
    // Translate names and descriptions based on current language
    return sources.map(source => ({
      ...source,
      sourceName: translateDataSourceName(source.dataSourceId),
      description: translateDataSourceDesc(source.dataSourceId),
    }));
  },
};

// Dashboard
export const dashboardService = {
  getSummary: async (params?: DashboardFilterDto): Promise<DashboardSummary> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.SUMMARY, { params });
    return response.data;
  },

  getByScope: async (params?: DashboardFilterDto): Promise<ScopeEmission[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.BY_SCOPE, { params });
    return response.data;
  },

  getByTime: async (params?: DashboardFilterDto): Promise<TimeSeriesData[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.DASHBOARD.BY_TIME, { params });
    return response.data;
  },

  getTopSources: async (params?: DashboardFilterDto): Promise<TopSource[]> => {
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


// Users - Use imported service
export const usersService = userService;

// Unified API Service
export const apiService = {
  // Emission Categories (replaces Scopes and Categories)
  getEmissionCategories: emissionCategoryService.getAll,
  getEmissionCategory: emissionCategoryService.getById,
  createEmissionCategory: emissionCategoryService.create,
  updateEmissionCategory: emissionCategoryService.update,
  deleteEmissionCategory: emissionCategoryService.delete,
  getEmissionCategoriesByScope: emissionCategoryService.getCategoriesByScope,

  // Locations
  getLocations: locationService.getLocations,
  getLocation: locationService.getLocationById,

  // Fuels
  getFuels: fuelsService.getAll,
  getFuel: fuelsService.getById,
  createFuel: fuelsService.create,
  updateFuel: fuelsService.update,
  deleteFuel: fuelsService.delete,

  // Activities (includes attachments as JSON)
  getActivities: activityService.getActivities,
  getActivity: activityService.getActivityById,
  createActivity: activityService.createActivity,
  updateActivity: activityService.updateActivity,
  deleteActivity: activityService.deleteActivity,
  getActivitiesByYear: activityService.getActivitiesByYear,
  getActivitiesByScope: activityService.getActivitiesByScope,
  getActivitiesSummary: activityService.getSummary,
  exportActivities: activityService.export,
  uploadAttachment: activityService.uploadAttachment,
  deleteAttachment: activityService.deleteAttachment,
  importExcelActivities: activityService.importExcelActivities,

  // Data Sources (preserved - no changes)
  getDataSources: dataSourcesService.getAll,

  // Dashboard (preserved - no changes)
  getDashboardSummary: dashboardService.getSummary,
  getDashboardByScope: dashboardService.getByScope,
  getDashboardByTime: dashboardService.getByTime,
  getDashboardTopSources: dashboardService.getTopSources,

  // Reports (preserved - no changes)
  getReports: reportsService.getAll,
  createReport: reportsService.create,
  downloadReport: reportsService.download,

  // Users (preserved - no changes)
  getUsers: usersService.getAll,
  getUser: usersService.getById,
  createUser: usersService.create,
  updateUser: usersService.update,
  deleteUser: usersService.delete,
  changeUserPassword: usersService.changePassword,
  toggleUserStatus: usersService.toggleStatus,
};

export default apiService;
