import React, { useState, useEffect, useMemo, useCallback } from 'react';
import { Card, Row, Col, Typography, DatePicker, Button, Select, Skeleton, Alert, Tooltip, Segmented, message } from 'antd';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import {
  FireOutlined,
  ThunderboltOutlined,
  GlobalOutlined,
  RiseOutlined,
  EnvironmentOutlined,
  InfoCircleOutlined,
  ReloadOutlined,
  CalendarOutlined,
} from '@ant-design/icons';
import { dashboardService, apiService } from '../services/apiService';
import TimeSeriesChart from '../components/Charts/TimeSeriesChart';
import ScopePieChart from '../components/Charts/ScopePieChart';
import TopSourcesTable from '../components/Tables/TopSourcesTable';
import type { DashboardSummary, TimeSeriesData, TopSource } from '../types';
import type { Location } from '../types/Location';
import dayjs, { type Dayjs } from 'dayjs';
import './DashboardPage.css';

const { Title, Text } = Typography;

const DashboardPage: React.FC = () => {
  const { t, i18n } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [timeSeriesData, setTimeSeriesData] = useState<TimeSeriesData[]>([]);
  const [topSources, setTopSources] = useState<TopSource[]>([]);
  
  const [selectedLocation, setSelectedLocation] = useState<number | 'all'>('all');
  const [viewMode, setViewMode] = useState<'month' | 'year'>('month');
  const [fromDate, setFromDate] = useState<Dayjs>(dayjs().subtract(11, 'month').startOf('month'));
  const [toDate, setToDate] = useState<Dayjs>(dayjs().endOf('month'));

  // Fetch locations without authentication check
  const { data: locations = [], isLoading: locationsLoading } = useQuery<Location[]>({
    queryKey: ['locations'],
    queryFn: () => apiService.getLocations(),
  });

  // Translate location name based on current language
  const translateLocationName = (locationName: string) => {
    if (i18n.language === 'zh') {
      if (locationName.includes('Khai Quang')) return '開光廠區';
      if (locationName.includes('Bá Thiện')) return '百善廠區';
    }
    return locationName;
  };

  const fetchDashboardData = useCallback(async (from: Dayjs, to: Dayjs, locationId: number | 'all') => {
    setLoading(true);
    setError(null);
    try {
      const unit = viewMode === 'month' ? 'month' : 'year';
      const params: any = {
        yearFrom: from.year(),
        monthFrom: viewMode === 'month' ? from.month() + 1 : 1,
        yearTo: to.year(),
        monthTo: viewMode === 'month' ? to.month() + 1 : 12,
        groupBy: unit,
        _t: Date.now(), // Add timestamp to prevent caching
      };
      
      if (locationId !== 'all') {
        params.locationId = locationId;
      }
      
      const [summaryData, timeData, topSourcesData] = await Promise.all([
        dashboardService.getSummary(params),
        dashboardService.getByTime(params),
        dashboardService.getTopSources(params),
      ]);

      setSummary(summaryData);
      setTimeSeriesData(timeData);
      setTopSources(topSourcesData);
    } catch (error: any) {
      const errorMessage = error.response?.data?.message || 'Không thể tải dữ liệu dashboard';
      setError(errorMessage);
    } finally {
      setLoading(false);
    }
  }, [viewMode]);

  useEffect(() => {
    // Debounce the API call to avoid multiple rapid requests
    const timeoutId = setTimeout(() => {
      fetchDashboardData(fromDate, toDate, selectedLocation);
    }, 300); // Wait 300ms after last change before fetching

    return () => clearTimeout(timeoutId);
  }, [viewMode, fromDate, toDate, selectedLocation, fetchDashboardData]);

  // Listen for ERP sync success events to auto-refresh dashboard
  useEffect(() => {
    const handleSyncSuccess = () => {
      fetchDashboardData(fromDate, toDate, selectedLocation);
    };

    window.addEventListener('erp-sync-success', handleSyncSuccess);
    
    return () => {
      window.removeEventListener('erp-sync-success', handleSyncSuccess);
    };
  }, [fromDate, toDate, selectedLocation, fetchDashboardData]);

  const handleLocationChange = (value: number | 'all') => {
    setSelectedLocation(value);
    // Remove duplicate fetch - useEffect will handle it
  };

  const handleViewModeChange = (value: string | number) => {
    const mode = value as 'month' | 'year';
    setViewMode(mode);
    
    if (mode === 'year') {
      const newFrom = dayjs().subtract(2, 'year').startOf('year');
      const newTo = dayjs().startOf('year');
      setFromDate(newFrom);
      setToDate(newTo);
      // Remove duplicate fetch - useEffect will handle it
    } else {
      const newFrom = dayjs().startOf('year');
      const newTo = dayjs().endOf('month');
      setFromDate(newFrom);
      setToDate(newTo);
      // Remove duplicate fetch - useEffect will handle it
    }
  };

  const handleFromDateChange = (date: Dayjs | null) => {
    if (!date) return;
    
    const unit = viewMode === 'month' ? 'month' : 'year';
    const period = viewMode === 'month' ? t('dashboard.month').toLowerCase() : t('dashboard.year').toLowerCase();
    
    if (date.isAfter(dayjs(), unit)) {
      message.warning(t('dashboard.cannotSelectFuture', { period }));
      return;
    }

    if (date.isAfter(toDate, unit)) {
      message.warning(t('dashboard.fromMustBeBeforeTo'));
      return;
    }

    setFromDate(date);
    // Remove duplicate fetch - useEffect will handle it
  };

  const handleToDateChange = (date: Dayjs | null) => {
    if (!date) return;
    
    const unit = viewMode === 'month' ? 'month' : 'year';
    const period = viewMode === 'month' ? t('dashboard.month').toLowerCase() : t('dashboard.year').toLowerCase();
    
    if (date.isAfter(dayjs(), unit)) {
      message.warning(t('dashboard.cannotSelectFuture', { period }));
      return;
    }

    if (date.isBefore(fromDate, unit)) {
      message.warning(t('dashboard.toMustBeAfterFrom'));
      return;
    }

    setToDate(date);
    // Remove duplicate fetch - useEffect will handle it
  };

  const disabledFromDate = (current: Dayjs) => {
    const unit = viewMode === 'month' ? 'month' : 'year';
    return current && (current.isAfter(dayjs(), unit) || current.isAfter(toDate, unit));
  };

  const disabledToDate = (current: Dayjs) => {
    const unit = viewMode === 'month' ? 'month' : 'year';
    return current && (current.isAfter(dayjs(), unit) || current.isBefore(fromDate, unit));
  };

  // Dữ liệu CO2e đã là Tấn, không cần quy đổi
  const toTons = useMemo(() => (CO2e: number) => CO2e, []);

  // Màu sắc cố định cho các Scope - Đồng nhất với biểu đồ
  const getScopeColors = useMemo(() => {
    return {
      scope1: { 
        gradient: 'linear-gradient(135deg, #FF6B35 0%, #FF8C42 100%)', 
        border: '4px solid #FF6B35',
        solid: '#FF6B35'
      },
      scope2: { 
        gradient: 'linear-gradient(135deg, #1976D2 0%, #42A5F5 100%)', 
        border: '4px solid #1976D2',
        solid: '#1976D2'
      },
      scope3: { 
        gradient: 'linear-gradient(135deg, #26A69A 0%, #4DB6AC 100%)', 
        border: '4px solid #26A69A',
        solid: '#26A69A'
      },
    };
  }, []);

  return (
    <div style={{ padding: '24px', background: '#fff', minHeight: 'calc(100vh - 48px)' }} role="main">
      <div style={{ marginBottom: '24px' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '12px', marginBottom: '16px' }}>
          <Title level={2} style={{ margin: 0, color: '#1565C0' }}>{t('dashboard.title')}</Title>
          <Button 
            icon={<ReloadOutlined />} 
            onClick={() => fetchDashboardData(fromDate, toDate, selectedLocation)} 
            loading={loading}
            size="large"
            type="primary"
          >
            {t('common.refresh')}
          </Button>
        </div>
        
        <Card size="small" styles={{ body: { padding: '16px' } }} style={{ 
          background: '#fff', 
          boxShadow: '0 2px 8px rgba(0,0,0,0.1)',
          borderRadius: '8px',
          border: '1px solid #e8e8e8',
        }}>
          <Row gutter={[16, 16]} align="middle">
            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong><EnvironmentOutlined /> {t('dashboard.location')}</Text>
              </div>
              <Select 
                id="dashboard-location-filter"
                value={selectedLocation} 
                onChange={handleLocationChange} 
                style={{ width: '100%' }} 
                size="large"
                placeholder={t('dashboard.selectLocation')}
                loading={locationsLoading}
                showSearch
                optionFilterProp="children"
              >
                <Select.Option value="all">{t('dashboard.allLocations')}</Select.Option>
                {locations.map((location) => (
                  <Select.Option key={location.locationId} value={location.locationId}>
                    {translateLocationName(location.locationName)}
                  </Select.Option>
                ))}
              </Select>
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong><CalendarOutlined /> {t('dashboard.displayMode')}</Text>
              </div>
              <Segmented value={viewMode} onChange={handleViewModeChange} options={[
                { label: t('dashboard.month'), value: 'month' },
                { label: t('dashboard.year'), value: 'year' },
              ]} block size="large" />
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong>{viewMode === 'month' ? t('dashboard.fromMonth') : t('dashboard.fromYear')}</Text>
              </div>
              <DatePicker 
                id="dashboard-from-date"
                value={fromDate} 
                onChange={handleFromDateChange} 
                picker={viewMode} 
                format={viewMode === 'month' ? 'MM/YYYY' : 'YYYY'} 
                disabledDate={disabledFromDate}
                style={{ width: '100%' }} 
                size="large" 
                placeholder={viewMode === 'month' ? t('dashboard.selectMonth') : t('dashboard.selectYear')} 
              />
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong>{viewMode === 'month' ? t('dashboard.toMonth') : t('dashboard.toYear')}</Text>
              </div>
              <DatePicker 
                id="dashboard-to-date"
                value={toDate} 
                onChange={handleToDateChange} 
                picker={viewMode}
                format={viewMode === 'month' ? 'MM/YYYY' : 'YYYY'} 
                disabledDate={disabledToDate}
                style={{ width: '100%' }} 
                size="large" 
                placeholder={viewMode === 'month' ? t('dashboard.selectMonth') : t('dashboard.selectYear')} 
              />
            </Col>
          </Row>
        </Card>
      </div>

      {error && (
        <Alert message={t('dashboard.loadError')} description={error} type="error" showIcon closable
          style={{ marginBottom: '24px' }}
          action={<Button size="small" onClick={() => fetchDashboardData(fromDate, toDate, selectedLocation)}>{t('dashboard.tryAgain')}</Button>} />
      )}

      <Row gutter={[16, 16]} style={{ marginBottom: '24px' }}>
        {/* Tổng phát thải - Full width row */}
        <Col xs={24}>
          <Card 
            hoverable={!loading} 
            style={{ 
              height: '100%', 
              borderLeft: '4px solid #434343',
              background: 'linear-gradient(135deg, #434343 0%, #000000 100%)',
              borderRadius: '12px',
              boxShadow: '0 8px 24px rgba(0,0,0,0.2)',
              transition: 'all 0.3s ease',
            }}
            styles={{ body: { padding: '24px' } }}
            onMouseEnter={(e) => {
              if (!loading) e.currentTarget.style.transform = 'translateY(-4px)';
            }}
            onMouseLeave={(e) => {
              if (!loading) e.currentTarget.style.transform = 'translateY(0)';
            }}
          >
            {loading ? <Skeleton active paragraph={{ rows: 1 }} /> : (
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: '16px' }}>
                  <div style={{ 
                    color: '#fff', 
                    fontSize: '20px', 
                    fontWeight: 'bold', 
                    textTransform: 'uppercase', 
                    letterSpacing: '1px',
                    display: 'flex',
                    alignItems: 'center',
                    gap: '8px'
                  }}>
                    <RiseOutlined /> {t('dashboard.totalEmissions')}
                    <Tooltip title={t('dashboard.totalEmissionsTooltip')}>
                      <InfoCircleOutlined style={{ fontSize: '16px', opacity: 0.8 }} />
                    </Tooltip>
                  </div>
                </div>
                <div style={{ textAlign: 'right' }}>
                  <div style={{ 
                    color: '#fff', 
                    fontSize: summary?.totalCO2e && toTons(summary.totalCO2e) > 999999 ? '32px' : 
                              summary?.totalCO2e && toTons(summary.totalCO2e) > 99999 ? '36px' : '48px',
                    fontWeight: 'bold', 
                    textShadow: '2px 2px 4px rgba(0,0,0,0.3)',
                    lineHeight: 1.1,
                    whiteSpace: 'nowrap',
                  }}>
                    {summary?.totalCO2e ? toTons(summary.totalCO2e).toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) : '0,00'}{' '}
                    <span style={{ fontSize: '0.5em', fontWeight: 500, opacity: 0.85 }}>tCO₂e</span>
                  </div>
                </div>
              </div>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]} style={{ marginBottom: '24px' }}>
        {/* Phạm vi 1, 2, 3 - Three columns */}
        {[
          { 
            title: t('dashboard.scope1'), 
            value: summary?.scope1, 
            icon: <FireOutlined />, 
            gradient: getScopeColors.scope1.gradient, 
            percent: summary?.scope1Percentage, 
            tooltip: t('dashboard.scope1Tooltip'), 
            border: getScopeColors.scope1.border,
          },
          { 
            title: t('dashboard.scope2'), 
            value: summary?.scope2, 
            icon: <ThunderboltOutlined />, 
            gradient: getScopeColors.scope2.gradient, 
            percent: summary?.scope2Percentage, 
            tooltip: t('dashboard.scope2Tooltip'), 
            border: getScopeColors.scope2.border,
          },
          { 
            title: t('dashboard.scope3'), 
            value: summary?.scope3, 
            icon: <GlobalOutlined />, 
            gradient: getScopeColors.scope3.gradient, 
            percent: summary?.scope3Percentage, 
            tooltip: t('dashboard.scope3Tooltip'), 
            border: getScopeColors.scope3.border,
          },
        ].map((item, idx) => (
          <Col xs={24} sm={8} key={idx}>
            <Card 
              hoverable={!loading} 
              style={{ 
                height: '100%', 
                borderLeft: item.border ? `4px solid ${item.border.split(' ')[2]}` : '4px solid transparent',
                background: item.gradient,
                borderRadius: '12px',
                boxShadow: '0 8px 24px rgba(0,0,0,0.2)',
                transition: 'all 0.3s ease',
                transform: loading ? 'scale(1)' : 'scale(1)',
              }}
              styles={{ body: { padding: '24px' } }}
              onMouseEnter={(e) => {
                if (!loading) e.currentTarget.style.transform = 'translateY(-8px)';
              }}
              onMouseLeave={(e) => {
                if (!loading) e.currentTarget.style.transform = 'translateY(0)';
              }}
            >
              {loading ? <Skeleton active paragraph={{ rows: 2 }} /> : (
                <>
                  <div style={{ marginBottom: '8px' }}>
                    <div style={{ 
                      color: '#fff', 
                      fontSize: '18px', 
                      fontWeight: 'bold', 
                      textTransform: 'uppercase', 
                      letterSpacing: '1px',
                      marginBottom: '12px',
                      display: 'flex',
                      alignItems: 'center',
                      gap: '8px'
                    }}>
                      {item.icon} {item.title}
                      <Tooltip title={item.tooltip}>
                        <InfoCircleOutlined style={{ fontSize: '16px', opacity: 0.8 }} />
                      </Tooltip>
                    </div>
                    <div style={{ textAlign: 'center' }}>
                      <div style={{ 
                        color: '#fff', 
                        fontSize: item.value && toTons(item.value) > 99999 ? '28px' : 
                                  item.value && toTons(item.value) > 9999 ? '32px' : '42px',
                        fontWeight: 'bold', 
                        textShadow: '2px 2px 4px rgba(0,0,0,0.3)',
                        lineHeight: 1.1,
                        wordBreak: 'break-word',
                        overflow: 'hidden',
                      }}>
                        {item.value ? toTons(item.value).toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) : '0,00'}{' '}
                        <span style={{ fontSize: '0.5em', fontWeight: 500, opacity: 0.85 }}>tCO₂e</span>
                      </div>
                    </div>
                  </div>
                </>
              )}
            </Card>
          </Col>
        ))}
      </Row>

      <Row gutter={[16, 16]} style={{ marginBottom: '24px' }}>
        <Col xs={24} lg={16}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#1565C0' }}>
              {t('dashboard.timeSeriesChart')} <Tooltip title={t('dashboard.timeSeriesChartTooltip')}><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            style={{ 
              height: '100%', 
              minHeight: '400px',
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }} 
            styles={{ body: { padding: '20px' } }}
          >
            {loading ? <Skeleton active paragraph={{ rows: 8 }} /> : (
              <div style={{ width: '100%', height: '350px' }}><TimeSeriesChart data={timeSeriesData} summary={summary} /></div>
            )}
          </Card>
        </Col>
        <Col xs={24} lg={8}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#1565C0' }}>
              {t('dashboard.scopePieChart')} <Tooltip title={t('dashboard.scopePieChartTooltip')}><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            style={{ 
              height: '100%', 
              minHeight: '400px',
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }} 
            styles={{ body: { padding: '20px' } }}
          >
            {loading ? <Skeleton active paragraph={{ rows: 8 }} /> : (
              <div style={{ width: '100%', height: '350px' }}><ScopePieChart summary={summary} /></div>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]}>
        <Col xs={24}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#1565C0' }}>
              {t('dashboard.topSources')} <Tooltip title={t('dashboard.topSourcesTooltip')}><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            styles={{ body: { padding: '20px' } }}
            style={{
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }}
          >
            <TopSourcesTable data={topSources} loading={loading} summary={summary} />
          </Card>
        </Col>
      </Row>
    </div>
  );
};

export default DashboardPage;
