import React, { useState, useEffect, useMemo } from 'react';
import { Card, Row, Col, Typography, DatePicker, App, Button, Select, Skeleton, Alert, Tooltip, Segmented } from 'antd';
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
import { dashboardService } from '../services/apiService';
import TimeSeriesChart from '../components/Charts/TimeSeriesChart';
import ScopePieChart from '../components/Charts/ScopePieChart';
import TopSourcesTable from '../components/Tables/TopSourcesTable';
import type { DashboardSummary, TimeSeriesData, TopSource } from '../types';
import dayjs, { type Dayjs } from 'dayjs';
import './DashboardPage.css';

const { Title, Text } = Typography;

const DashboardPage: React.FC = () => {
  const { message } = App.useApp();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [timeSeriesData, setTimeSeriesData] = useState<TimeSeriesData[]>([]);
  const [topSources, setTopSources] = useState<TopSource[]>([]);
  
  const [selectedLocation, setSelectedLocation] = useState<string>('all');
  const [viewMode, setViewMode] = useState<'month' | 'year'>('month');
  const [fromDate, setFromDate] = useState<Dayjs>(dayjs().startOf('year'));
  const [toDate, setToDate] = useState<Dayjs>(dayjs());

  const fetchDashboardData = async (from: Dayjs, to: Dayjs, location: string) => {
    setLoading(true);
    setError(null);
    try {
      const unit = viewMode === 'month' ? 'month' : 'year';
      const params: any = {
        periodFrom: from.startOf(unit).format('YYYY-MM-DD'),
        periodTo: to.endOf(unit).format('YYYY-MM-DD'),
        groupBy: unit,
      };
      
      if (location !== 'all') {
        params.location = location;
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
      console.error('Dashboard error:', errorMessage);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchDashboardData(fromDate, toDate, selectedLocation);
  }, [viewMode]);

  const handleLocationChange = (value: string) => {
    setSelectedLocation(value);
    fetchDashboardData(fromDate, toDate, value);
  };

  const handleViewModeChange = (value: string | number) => {
    const mode = value as 'month' | 'year';
    setViewMode(mode);
    
    if (mode === 'year') {
      const newFrom = dayjs().subtract(2, 'year').startOf('year');
      const newTo = dayjs().startOf('year');
      setFromDate(newFrom);
      setToDate(newTo);
      fetchDashboardData(newFrom, newTo, selectedLocation);
    } else {
      const newFrom = dayjs().startOf('year');
      const newTo = dayjs();
      setFromDate(newFrom);
      setToDate(newTo);
      fetchDashboardData(newFrom, newTo, selectedLocation);
    }
  };

  const handleFromDateChange = (date: Dayjs | null) => {
    if (!date) return;
    
    const unit = viewMode === 'month' ? 'month' : 'year';
    
    if (date.isAfter(dayjs(), unit)) {
      message.warning(`Không thể chọn ${viewMode === 'month' ? 'tháng' : 'năm'} trong tương lai`);
      return;
    }

    if (date.isAfter(toDate, unit)) {
      message.warning(`"Từ" phải trước hoặc bằng "Đến"`);
      return;
    }

    setFromDate(date);
    fetchDashboardData(date, toDate, selectedLocation);
  };

  const handleToDateChange = (date: Dayjs | null) => {
    if (!date) return;
    
    const unit = viewMode === 'month' ? 'month' : 'year';
    
    if (date.isAfter(dayjs(), unit)) {
      message.warning(`Không thể chọn ${viewMode === 'month' ? 'tháng' : 'năm'} trong tương lai`);
      return;
    }

    if (date.isBefore(fromDate, unit)) {
      message.warning(`"Đến" phải sau hoặc bằng "Từ"`);
      return;
    }

    setToDate(date);
    fetchDashboardData(fromDate, date, selectedLocation);
  };

  const disabledFromDate = (current: Dayjs) => {
    const unit = viewMode === 'month' ? 'month' : 'year';
    return current && (current.isAfter(dayjs(), unit) || current.isAfter(toDate, unit));
  };

  const disabledToDate = (current: Dayjs) => {
    const unit = viewMode === 'month' ? 'month' : 'year';
    return current && (current.isAfter(dayjs(), unit) || current.isBefore(fromDate, unit));
  };

  const toTons = useMemo(() => (kgCO2eq: number) => kgCO2eq / 1000, []);

  // Tính màu động dựa trên % phát thải
  const getScopeColors = useMemo(() => {
    const defaultColors = {
      scope1: { gradient: 'linear-gradient(135deg, #d32f2f 0%, #b71c1c 100%)', border: '4px solid #c62828' },
      scope2: { gradient: 'linear-gradient(135deg, #f57c00 0%, #e65100 100%)', border: '4px solid #ef6c00' },
      scope3: { gradient: 'linear-gradient(135deg, #388e3c 0%, #1b5e20 100%)', border: '4px solid #2e7d32' },
    };
    
    if (!summary) return defaultColors;
    
    const scopes = [
      { name: 'scope1' as const, percent: summary.scope1Percentage || 0 },
      { name: 'scope2' as const, percent: summary.scope2Percentage || 0 },
      { name: 'scope3' as const, percent: summary.scope3Percentage || 0 },
    ].sort((a, b) => b.percent - a.percent);
    
    const colorLevels = [
      { gradient: 'linear-gradient(135deg, #d32f2f 0%, #b71c1c 100%)', border: '4px solid #c62828' }, // Đỏ - cao nhất
      { gradient: 'linear-gradient(135deg, #f57c00 0%, #e65100 100%)', border: '4px solid #ef6c00' }, // Cam - trung bình
      { gradient: 'linear-gradient(135deg, #388e3c 0%, #1b5e20 100%)', border: '4px solid #2e7d32' }, // Xanh - thấp nhất
    ];
    
    return {
      [scopes[0].name]: colorLevels[0],
      [scopes[1].name]: colorLevels[1],
      [scopes[2].name]: colorLevels[2],
    };
  }, [summary]);

  return (
    <div style={{ padding: '16px 24px 24px', background: 'linear-gradient(135deg, #2c5f2d 0%, #97cc04 100%)', minHeight: '100vh' }} role="main">
      <div style={{ marginBottom: '24px' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '12px', marginBottom: '16px' }}>
          <Title level={2} style={{ margin: 0, color: '#fff', textShadow: '2px 2px 4px rgba(0,0,0,0.3)' }}>Dashboard - Tổng quan Phát thải</Title>
          <Button 
            icon={<ReloadOutlined />} 
            onClick={() => fetchDashboardData(fromDate, toDate, selectedLocation)} 
            loading={loading}
            size="large"
            style={{ 
              background: 'rgba(255,255,255,0.25)', 
              border: '1px solid rgba(255,255,255,0.4)',
              color: '#fff',
              backdropFilter: 'blur(10px)',
              fontWeight: 600,
            }}
          >
            Làm mới
          </Button>
        </div>
        
        <Card size="small" styles={{ body: { padding: '16px' } }} style={{ 
          background: 'rgba(255,255,255,0.98)', 
          backdropFilter: 'blur(10px)',
          boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
          borderRadius: '12px',
          border: '1px solid rgba(255,255,255,0.3)',
        }}>
          <Row gutter={[16, 16]} align="middle">
            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong><EnvironmentOutlined /> Khu vực</Text>
              </div>
              <Select value={selectedLocation} onChange={handleLocationChange} style={{ width: '100%' }} size="large" options={[
                { label: 'Tất cả', value: 'all' },
                { label: 'VPIC1', value: 'VPIC1' },
                { label: 'VPIC1-X', value: 'VPIC1-X' },
              ]} />
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong><CalendarOutlined /> Hiển thị</Text>
              </div>
              <Segmented value={viewMode} onChange={handleViewModeChange} options={[
                { label: 'Tháng', value: 'month' },
                { label: 'Năm', value: 'year' },
              ]} block size="large" />
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong>Từ {viewMode === 'month' ? 'tháng' : 'năm'}</Text>
              </div>
              <DatePicker value={fromDate} onChange={handleFromDateChange} picker={viewMode} 
                format={viewMode === 'month' ? 'MM/YYYY' : 'YYYY'} disabledDate={disabledFromDate}
                style={{ width: '100%' }} size="large" placeholder={`Chọn ${viewMode === 'month' ? 'tháng' : 'năm'}`} />
            </Col>

            <Col xs={24} sm={12} md={6}>
              <div style={{ marginBottom: '4px' }}>
                <Text strong>Đến {viewMode === 'month' ? 'tháng' : 'năm'}</Text>
              </div>
              <DatePicker value={toDate} onChange={handleToDateChange} picker={viewMode}
                format={viewMode === 'month' ? 'MM/YYYY' : 'YYYY'} disabledDate={disabledToDate}
                style={{ width: '100%' }} size="large" placeholder={`Chọn ${viewMode === 'month' ? 'tháng' : 'năm'}`} />
            </Col>
          </Row>
        </Card>
      </div>

      {error && (
        <Alert message="Lỗi tải dữ liệu" description={error} type="error" showIcon closable
          style={{ marginBottom: '24px' }}
          action={<Button size="small" onClick={() => fetchDashboardData(fromDate, toDate, selectedLocation)}>Thử lại</Button>} />
      )}

      <Row gutter={[16, 16]} style={{ marginBottom: '24px' }}>
        {[
          { 
            title: 'Tổng Phát thải', 
            value: summary?.totalCO2eq, 
            icon: <RiseOutlined />, 
            gradient: 'linear-gradient(135deg, #434343 0%, #000000 100%)', 
            tooltip: 'Tổng lượng khí nhà kính phát thải',
          },
          { 
            title: 'Phạm vi 1', 
            value: summary?.scope1, 
            icon: <FireOutlined />, 
            gradient: getScopeColors.scope1.gradient, 
            percent: summary?.scope1Percentage, 
            tooltip: 'Phát thải trực tiếp', 
            border: getScopeColors.scope1.border,
          },
          { 
            title: 'Phạm vi 2', 
            value: summary?.scope2, 
            icon: <ThunderboltOutlined />, 
            gradient: getScopeColors.scope2.gradient, 
            percent: summary?.scope2Percentage, 
            tooltip: 'Năng lượng gián tiếp', 
            border: getScopeColors.scope2.border,
          },
          { 
            title: 'Phạm vi 3', 
            value: summary?.scope3, 
            icon: <GlobalOutlined />, 
            gradient: getScopeColors.scope3.gradient, 
            percent: summary?.scope3Percentage, 
            tooltip: 'Chuỗi giá trị', 
            border: getScopeColors.scope3.border,
          },
        ].map((item, idx) => (
          <Col xs={24} sm={12} lg={6} key={idx}>
            <Card 
              hoverable={!loading} 
              style={{ 
                height: '100%', 
                borderLeft: item.border,
                background: item.gradient,
                border: 'none',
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
                        fontSize: '42px', 
                        fontWeight: 'bold', 
                        textShadow: '2px 2px 4px rgba(0,0,0,0.3)',
                        lineHeight: 1.1,
                      }}>
                        {item.value ? toTons(item.value).toFixed(2) : '0.00'}
                      </div>
                      <div style={{ 
                        color: 'rgba(255,255,255,0.85)', 
                        fontSize: '13px', 
                        fontWeight: 500,
                        marginTop: '4px',
                        letterSpacing: '0.5px',
                      }}>
                        tCO₂eq
                      </div>
                    </div>
                  </div>
                  {item.percent !== undefined && (
                    <div style={{ marginTop: '16px', fontSize: '15px', color: '#fff', fontWeight: 700, background: 'rgba(0,0,0,0.2)', padding: '8px 14px', borderRadius: '8px', backdropFilter: 'blur(10px)', textAlign: 'center' }}>
                      {item.percent?.toFixed(1) || 0}% của tổng
                    </div>
                  )}
                </>
              )}
            </Card>
          </Col>
        ))}
      </Row>

      <Row gutter={[16, 16]} style={{ marginBottom: '24px' }}>
        <Col xs={24} lg={16}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#2c5f2d' }}>
              Xu hướng Phát thải theo Thời gian <Tooltip title="Biểu đồ xu hướng phát thải"><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            style={{ 
              height: '100%', 
              minHeight: '400px',
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }} 
            styles={{ body: { padding: '20px', height: 'calc(100% - 57px)' } }}
          >
            {loading ? <Skeleton active paragraph={{ rows: 8 }} /> : (
              <div style={{ height: '100%', minHeight: '320px' }}><TimeSeriesChart data={timeSeriesData} /></div>
            )}
          </Card>
        </Col>
        <Col xs={24} lg={8}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#2c5f2d' }}>
              Tỷ lệ Phát thải theo Phạm vi <Tooltip title="Biểu đồ tỷ lệ phát thải"><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            style={{ 
              height: '100%', 
              minHeight: '400px',
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }} 
            styles={{ body: { padding: '20px', height: 'calc(100% - 57px)' } }}
          >
            {loading ? <Skeleton active paragraph={{ rows: 8 }} /> : (
              <div style={{ height: '100%', minHeight: '320px' }}><ScopePieChart summary={summary} /></div>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={[16, 16]}>
        <Col xs={24}>
          <Card 
            title={<span style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '16px', fontWeight: 600, color: '#2c5f2d' }}>
              Top 5 Nguồn Phát thải Lớn nhất <Tooltip title="Top 5 nguồn phát thải"><InfoCircleOutlined style={{ fontSize: '14px', color: '#666' }} /></Tooltip>
            </span>} 
            styles={{ body: { padding: '20px' } }}
            style={{
              background: '#fff',
              boxShadow: '0 4px 20px rgba(0,0,0,0.15)',
              borderRadius: '12px',
              border: '1px solid rgba(0,0,0,0.08)',
            }}
          >
            <TopSourcesTable data={topSources} loading={loading} />
          </Card>
        </Col>
      </Row>
    </div>
  );
};

export default DashboardPage;
