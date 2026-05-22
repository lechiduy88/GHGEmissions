import React, { useState, useEffect } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { ConfigProvider, App as AntApp } from 'antd';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './contexts/AuthContext';
import { LanguageProvider } from './contexts/LanguageContext';
import MainLayout from './components/Layout/MainLayout';
import LoginModal from './components/LoginModal';
import DashboardPage from './pages/DashboardPage';
import ScopesActivitiesPage from './pages/ScopesActivitiesPage';
import ERPSyncPage from './pages/ERPSyncPage';
import VerificationPage from './pages/VerificationPage';
import ReportsPage from './pages/ReportsPage';
import UsersPage from './pages/UsersPage';
import EmissionSourcesPage from './pages/EmissionSourcesPage';
import './App.css';

// Configure React Query client with default options
const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 5 * 60 * 1000, // 5 minutes - data is fresh for 5 minutes
      gcTime: 10 * 60 * 1000, // 10 minutes - cache time (formerly cacheTime)
      retry: 1, // Retry failed requests once
      refetchOnWindowFocus: false, // Don't refetch on window focus
      refetchOnReconnect: true, // Refetch on reconnect
    },
    mutations: {
      retry: 0, // Don't retry mutations
    },
  },
});

const App: React.FC = () => {
  const [showLoginModal, setShowLoginModal] = useState(false);

  useEffect(() => {
    // Listen for 401 unauthorized events
    const handleUnauthorized = () => {
      setShowLoginModal(true);
    };

    // Listen for logout events
    const handleLogout = () => {
      setShowLoginModal(false);
    };

    window.addEventListener('auth:unauthorized', handleUnauthorized);
    window.addEventListener('auth:logout', handleLogout);

    return () => {
      window.removeEventListener('auth:unauthorized', handleUnauthorized);
      window.removeEventListener('auth:logout', handleLogout);
    };
  }, []);

  const handleLoginSuccess = () => {
    setShowLoginModal(false);
    // Reload the page to refresh all data with new token
    window.location.reload();
  };

  return (
    <QueryClientProvider client={queryClient}>
      <LanguageProvider>
        <ConfigProvider
          theme={{
            token: {
              colorPrimary: '#1976D2',
              borderRadius: 6,
            },
          }}
        >
          <AntApp>
            <AuthProvider>
              <BrowserRouter>
                <Routes>
                  <Route path="/" element={<MainLayout />}>
                    <Route index element={<Navigate to="/dashboard" replace />} />
                    <Route path="dashboard" element={<DashboardPage />} />
                    <Route path="scopes-activities" element={<ScopesActivitiesPage />} />
                    <Route path="emission-sources" element={<EmissionSourcesPage />} />
                    <Route path="erp-sync" element={<ERPSyncPage />} />
                    <Route path="verification" element={<VerificationPage />} />
                    <Route path="reports" element={<ReportsPage />} />
                    <Route path="users" element={<UsersPage />} />
                  </Route>
                </Routes>
              </BrowserRouter>
              
              {/* Global login modal for expired sessions */}
              <LoginModal
                open={showLoginModal}
                onSuccess={handleLoginSuccess}
                onCancel={() => setShowLoginModal(false)}
              />
            </AuthProvider>
          </AntApp>
        </ConfigProvider>
      </LanguageProvider>
    </QueryClientProvider>
  );
};

export default App;
