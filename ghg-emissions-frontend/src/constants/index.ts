// Application constants

export const APP_NAME = 'Hệ thống Quản lý Phát thải Khí nhà kính';

export const SCOPES = {
  SCOPE_1: { id: 1, name: 'Phạm vi 1', description: 'Phát thải trực tiếp' },
  SCOPE_2: { id: 2, name: 'Phạm vi 2', description: 'Phát thải gián tiếp từ năng lượng' },
  SCOPE_3: { id: 3, name: 'Phạm vi 3', description: 'Phát thải gián tiếp khác' },
} as const;

export const INPUT_MODES = {
  YEARLY: 'yearly',
  MONTHLY: 'monthly',
} as const;

export const VERIFICATION_STATUS = {
  PENDING: 'pending',
  VERIFIED: 'verified',
  REJECTED: 'rejected',
} as const;

export const ROLES = {
  DATA_ENTRY: 'Nhập liệu viên',
  VERIFIER: 'Kiểm định viên',
  ADMIN: 'Quản trị viên',
} as const;

export const FILE_UPLOAD = {
  MAX_SIZE: 10 * 1024 * 1024, // 10MB
  ALLOWED_TYPES: ['application/pdf', 'image/jpeg', 'image/png', 'application/vnd.ms-excel', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'],
  ALLOWED_EXTENSIONS: ['.pdf', '.jpg', '.jpeg', '.png', '.xls', '.xlsx'],
} as const;

export const PAGINATION = {
  DEFAULT_PAGE_SIZE: 20,
  PAGE_SIZE_OPTIONS: [10, 20, 50, 100],
} as const;

export * from './api';
export * from './colors';
