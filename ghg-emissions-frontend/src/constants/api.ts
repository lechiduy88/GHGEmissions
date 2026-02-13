// API configuration constants

export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api';

export const API_ENDPOINTS = {
  // Authentication
  AUTH: {
    LOGIN: '/auth/login',
    REGISTER: '/auth/register',
    REFRESH: '/auth/refresh',
  },
  
  // Scopes and Categories
  SCOPES: '/scopes',
  CATEGORIES: '/categories',
  
  // Emission Sources and Fuels
  EMISSION_SOURCES: '/emission-sources',
  FUELS: '/fuels',
  
  // Activities
  ACTIVITIES: '/activities',
  ACTIVITIES_SUMMARY: '/activities/summary',
  ACTIVITIES_EXPORT: '/activities/export',
  
  // Attachments
  ATTACHMENTS: '/attachments',
  
  // Verifications
  VERIFICATIONS: '/verifications',
  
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
