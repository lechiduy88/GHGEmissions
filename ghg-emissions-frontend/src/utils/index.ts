// Utility functions

/**
 * Format number with thousand separators
 */
export const formatNumber = (value: number, decimals: number = 2): string => {
  return value.toLocaleString('vi-VN', {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  });
};

/**
 * Format date to Vietnamese format
 */
export const formatDate = (date: string | Date): string => {
  const d = typeof date === 'string' ? new Date(date) : date;
  return d.toLocaleDateString('vi-VN');
};

/**
 * Format datetime to Vietnamese format
 */
export const formatDateTime = (date: string | Date): string => {
  const d = typeof date === 'string' ? new Date(date) : date;
  return d.toLocaleString('vi-VN');
};

/**
 * Calculate CO2e
 */
export const calculateCO2e = (quantity: number, emissionFactor: number): number => {
  const CO2e = quantity * emissionFactor;
  return Math.round(CO2e * 100) / 100;
};

/**
 * Format file size
 */
export const formatFileSize = (bytes: number): string => {
  if (bytes === 0) return '0 Bytes';
  const k = 1024;
  const sizes = ['Bytes', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return Math.round(bytes / Math.pow(k, i) * 100) / 100 + ' ' + sizes[i];
};

/**
 * Validate file type
 */
export const isValidFileType = (file: File, allowedTypes: string[]): boolean => {
  return allowedTypes.includes(file.type);
};

/**
 * Validate file size
 */
export const isValidFileSize = (file: File, maxSize: number): boolean => {
  return file.size <= maxSize;
};

/**
 * Get scope color
 */
export const getScopeColor = (scope: '1' | '2' | '3'): string => {
  const colors = {
    '1': '#0D47A1', // dark blue
    '2': '#00838F', // cyan
    '3': '#1976D2', // medium blue
  };
  return colors[scope];
};

/**
 * Get verification status color
 */
export const getVerificationStatusColor = (status: string): string => {
  const colors: Record<string, string> = {
    pending: '#1976D2',
    verified: '#0097A7',
    rejected: '#ff4d4f',
  };
  return colors[status] || '#d9d9d9';
};
