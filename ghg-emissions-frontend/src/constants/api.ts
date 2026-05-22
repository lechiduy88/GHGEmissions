// API configuration constants

export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export const API_ENDPOINTS = {
  // Authentication
  AUTH: {
    LOGIN: '/auth/login', // Using proper authentication
    REGISTER: '/auth/register',
    REFRESH: '/auth/refresh',
  },
  
  // Emission Categories (replaces EmissionSources)
  EMISSION_CATEGORIES: '/emissioncategories',
  
  // Fuels
  FUELS: '/fuels',
  
  // Locations
  LOCATIONS: '/locations',
  
  // Activities
  ACTIVITIES: '/activities',
  ACTIVITIES_SUMMARY: '/activities/summary',
  ACTIVITIES_EXPORT: '/activities/export',
  
  // Dashboard
  DASHBOARD: {
    SUMMARY: '/dashboard/summary',
    BY_SCOPE: '/dashboard/by-scope',
    BY_TIME: '/dashboard/by-time',
    TOP_SOURCES: '/dashboard/top-sources',
  },
  
  // Reports
  REPORTS: '/reports',
  
  // Audit Logs
  AUDIT_LOGS: '/audit-logs',
  
  // Data Sources
  DATA_SOURCES: '/data-sources',
  
  // Units
  UNITS: '/units',
  
  // Users
  USERS: '/users',
} as const;

export const HTTP_STATUS = {
  OK: 200,
  CREATED: 201,
  BAD_REQUEST: 400,
  UNAUTHORIZED: 401,
  FORBIDDEN: 403,
  NOT_FOUND: 404,
  INTERNAL_SERVER_ERROR: 500,
} as const;
