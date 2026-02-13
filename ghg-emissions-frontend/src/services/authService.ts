import axiosInstance from '../utils/axios';
import { API_ENDPOINTS } from '../constants';
import type { AuthResponse } from '../types';

export const authService = {
  login: async (username: string, password: string): Promise<AuthResponse> => {
    const response = await axiosInstance.post(API_ENDPOINTS.AUTH.LOGIN, {
      userNameOrEmail: username,
      password,
    });
    return response.data;
  },

  register: async (username: string, email: string, password: string, role: string): Promise<AuthResponse> => {
    const response = await axiosInstance.post(API_ENDPOINTS.AUTH.REGISTER, {
      username,
      email,
      password,
      role,
    });
    return response.data;
  },

  refreshToken: async (refreshToken: string): Promise<{ token: string }> => {
    const response = await axiosInstance.post(API_ENDPOINTS.AUTH.REFRESH, {
      refreshToken,
    });
    return response.data;
  },
};
