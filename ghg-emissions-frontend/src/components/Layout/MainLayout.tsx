import React, { useState, useMemo } from 'react';
import { Layout, Menu, Button, Dropdown, Space } from 'antd';
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  DashboardOutlined,
  FileTextOutlined,
  BarChartOutlined,
  TeamOutlined,
  MenuFoldOutlined,
  MenuUnfoldOutlined,
  SyncOutlined,
  UserOutlined,
  LogoutOutlined,
  InfoCircleOutlined,
} from '@ant-design/icons';
import { useAuth } from '../../contexts/AuthContext';
import { useTranslation } from 'react-i18next';
import LanguageSwitcher from '../LanguageSwitcher';
import LoginModal from '../LoginModal';
import './MainLayout.css';

const { Header, Content, Sider } = Layout;

const MainLayout: React.FC = () => {
  const location = useLocation();
  const navigate = useNavigate();
  const { user, logout } = useAuth();
  const { t } = useTranslation();
  const [collapsed, setCollapsed] = useState(false);
  const [loginModalOpen, setLoginModalOpen] = useState(false);

  // Determine selected key based on pathname and search params
  const getSelectedKey = () => {
    const fullPath = location.pathname + location.search;
    
    // Check if we're on scopes-activities page with query param
    if (location.pathname === '/scopes-activities' && location.search) {
      return fullPath;
    }
    
    return location.pathname;
  };

  // Determine which submenu should be open
  const getOpenKeys = () => {
    if (location.pathname === '/scopes-activities') {
      return ['scopes'];
    }
    return [];
  };

  const menuItems = useMemo(() => [
    {
      key: '/dashboard',
      icon: <DashboardOutlined />,
      label: <Link to="/dashboard">{t('menu.dashboard')}</Link>,
    },
    // Hoạt động & Phạm vi - Hiện cho tất cả (xem công khai, nhập liệu cần đăng nhập)
    {
      key: 'scopes',
      icon: <BarChartOutlined />,
      label: t('menu.activities'),
      children: [
        {
          key: '/scopes-activities?scope=1',
          label: <Link to="/scopes-activities?scope=1">{t('dashboard.scope1')}</Link>,
        },
        {
          key: '/scopes-activities?scope=2',
          label: <Link to="/scopes-activities?scope=2">{t('dashboard.scope2')}</Link>,
        },
        {
          key: '/scopes-activities?scope=3',
          label: <Link to="/scopes-activities?scope=3">{t('dashboard.scope3')}</Link>,
        },
      ],
    },
    {
      key: '/emission-sources',
      icon: <InfoCircleOutlined />,
      label: <Link to="/emission-sources">{t('menu.emissionSources')}</Link>,
    },
    // Đồng bộ ERP - Chỉ hiện khi đã đăng nhập
    ...(user ? [{
      key: '/erp-sync',
      icon: <SyncOutlined />,
      label: <Link to="/erp-sync">{t('menu.erpSync')}</Link>,
    }] : []),
    // Báo cáo - Chỉ hiện khi đã đăng nhập
    ...(user ? [{
      key: '/reports',
      icon: <FileTextOutlined />,
      label: <Link to="/reports">{t('menu.reports')}</Link>,
    }] : []),
    // Người dùng - Chỉ hiện cho Admin
    ...(user?.role === 'Admin' ? [{
      key: '/users',
      icon: <TeamOutlined />,
      label: <Link to="/users">{t('menu.users')}</Link>,
    }] : []),
  ], [user, t]);

  const handleLogout = () => {
    logout();
    navigate('/dashboard');
  };

  const userMenuItems = [
    {
      key: 'profile',
      icon: <UserOutlined />,
      label: t('users.username'),
    },
    {
      type: 'divider' as const,
    },
    {
      key: 'logout',
      icon: <LogoutOutlined />,
      label: t('auth.logout'),
      onClick: handleLogout,
    },
  ];

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Header
        style={{
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          zIndex: 1000,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          background: '#ffffff',
          padding: '0 16px',
          height: '48px',
          lineHeight: '48px',
          boxShadow: '0 2px 8px rgba(0,0,0,0.1)',
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: '12px' }}>
          <img 
            src="/vpic1-logo.svg" 
            alt="VPIC1 Logo" 
            style={{ height: '64px', width: 'auto' }}
          />
          <div style={{ color: '#555', fontSize: '16px', fontWeight: 'bold' }}>
            {t('common.appName')}
          </div>
        </div>
        
        <div style={{ display: 'flex', alignItems: 'center', gap: '16px' }}>
          <LanguageSwitcher />
          {/* User Menu - Show when logged in */}
          {user ? (
            <Dropdown menu={{ items: userMenuItems }} placement="bottomRight">
              <Button type="text" style={{ color: '#333', height: '32px' }}>
                <Space size="small">
                  <UserOutlined />
                  {user.username}
                </Space>
              </Button>
            </Dropdown>
          ) : (
            <Button 
              type="primary" 
              icon={<UserOutlined />}
              onClick={() => setLoginModalOpen(true)}
              style={{ height: '32px' }}
            >
              {t('auth.login')}
            </Button>
          )}
        </div>
      </Header>
      <Layout style={{ marginTop: 48 }}>
        <Sider 
          width={250}
          collapsed={collapsed}
          collapsedWidth={0}
          style={{ 
            background: 'linear-gradient(180deg, #0D47A1 0%, #1976D2 100%)',
            position: 'fixed',
            left: 0,
            top: 48,
            bottom: 0,
            zIndex: 999,
            transition: 'all 0.2s',
            display: 'flex',
            flexDirection: 'column',
          }}
        >
          <div style={{ 
            padding: '8px', 
            borderBottom: '1px solid rgba(255,255,255,0.15)',
            display: 'flex',
            justifyContent: 'flex-end',
          }}>
            <Button
              type="text"
              icon={<MenuFoldOutlined />}
              onClick={() => setCollapsed(true)}
              style={{
                fontSize: '14px',
                width: 28,
                height: 28,
                color: '#fff',
              }}
              aria-label={t('dashboard.hideMenu')}
            />
          </div>
          <div style={{ flex: 1, overflowY: 'auto' }}>
            <Menu
              mode="inline"
              selectedKeys={[getSelectedKey()]}
              defaultOpenKeys={getOpenKeys()}
              className="main-layout-menu"
              style={{ borderRight: 0 }}
              items={menuItems}
            />
          </div>
        </Sider>
        {collapsed && (
          <Button
            type="primary"
            icon={<MenuUnfoldOutlined />}
            onClick={() => setCollapsed(false)}
            style={{
              position: 'fixed',
              left: 12,
              top: 60,
              zIndex: 1000,
              width: 36,
              height: 36,
              fontSize: '16px',
              boxShadow: '0 2px 8px rgba(0,0,0,0.15)',
            }}
            aria-label={t('dashboard.showMenu')}
          />
        )}
        <Layout style={{ marginLeft: collapsed ? 0 : 250, padding: 0, transition: 'margin-left 0.2s', background: '#f5f5f5' }}>
          <Content
            style={{
              padding: 0,
              margin: 0,
              minHeight: 280,
              background: '#f5f5f5',
            }}
          >
            <Outlet />
          </Content>
        </Layout>
      </Layout>
      
      {/* Login Modal */}
      <LoginModal 
        open={loginModalOpen} 
        onClose={() => setLoginModalOpen(false)} 
      />
    </Layout>
  );
};

export default MainLayout;
