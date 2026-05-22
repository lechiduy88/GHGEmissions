import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';

export interface User {
  userId: number;
  userName: string;
  email?: string;
  fullName?: string;
  isActive: boolean;
  role: 'Admin' | 'Người nhập liệu';
  createdAt: string;
  lastLoginAt?: string;
}

export interface CreateUserRequest {
  userName: string;
  password: string;
  email?: string;
  fullName?: string;
  role: string;
}

export interface UpdateUserRequest {
  email?: string;
  fullName?: string;
  role?: string;
}

export interface ChangePasswordRequest {
  newPassword: string;
}

export const userService = {
  getAll: async (): Promise<User[]> => {
    const response = await axiosInstance.get(API_ENDPOINTS.USERS);
    return response.data;
  },

  getById: async (id: number): Promise<User> => {
    const response = await axiosInstance.get(`${API_ENDPOINTS.USERS}/${id}`);
    return response.data;
  },

  create: async (user: CreateUserRequest): Promise<User> => {
    const response = await axiosInstance.post(API_ENDPOINTS.USERS, user);
    return response.data;
  },

  update: async (id: number, user: UpdateUserRequest): Promise<User> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.USERS}/${id}`, user);
    return response.data;
  },

  changePassword: async (id: number, request: ChangePasswordRequest): Promise<void> => {
    await axiosInstance.put(`${API_ENDPOINTS.USERS}/${id}/change-password`, request);
  },

  toggleStatus: async (id: number): Promise<{ message: string; isActive: boolean }> => {
    const response = await axiosInstance.put(`${API_ENDPOINTS.USERS}/${id}/toggle-status`);
    return response.data;
  },

  delete: async (id: number): Promise<void> => {
    await axiosInstance.delete(`${API_ENDPOINTS.USERS}/${id}`);
  },
};
