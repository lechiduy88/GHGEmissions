import React, { useState, useEffect } from 'react';
import { Card, Empty, Button, Form, Select, Row, Col, message, Space } from 'antd';
import { LockOutlined, DownloadOutlined, FileExcelOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useQuery } from '@tanstack/react-query';
import { useAuth } from '../contexts/AuthContext';
import { apiService } from '../services/apiService';
import LoginModal from '../components/LoginModal';
import { API_BASE_URL } from '../constants/api';

const ReportsPage: React.FC = () => {
  const { t, i18n } = useTranslation();
  const { user, isLoading } = useAuth();
  const [showLoginModal, setShowLoginModal] = useState(false);
  const [form] = Form.useForm();
  const [exporting, setExporting] = useState(false);

  // Fetch locations
  const { data: locations = [] } = useQuery({
    queryKey: ['locations'],
    queryFn: () => apiService.getLocations(),
    enabled: !!user,
  });

  useEffect(() => {
    // Only show login modal if not loading and user is not authenticated
    if (!isLoading && !user) {
      setShowLoginModal(true);
    }
  }, [user, isLoading]);

  const handleLoginSuccess = () => {
    setShowLoginModal(false);
  };

  // Translate location name
  const translateLocationName = (locationName: string) => {
    if (i18n.language === 'zh') {
      if (locationName.includes('Khai Quang')) return '開光廠區';
      if (locationName.includes('Bá Thiện')) return '百善廠區';
    }
    return locationName;
  };

  const handleExportReport = async () => {
    try {
      const values = await form.validateFields();
      const { year, locationId, reportType } = values;

      setExporting(true);
      message.loading({ content: t('reports.exporting'), key: 'export' });

      const token = localStorage.getItem('token');
      if (!token) {
        message.error({ content: t('auth.sessionExpired'), key: 'export' });
        setShowLoginModal(true);
        return;
      }

      // Build query params
      const params = new URLSearchParams();
      params.append('year', year.toString());
      params.append('reportType', reportType);
      if (locationId !== 'all') {
        params.append('locationId', locationId.toString());
      }

      // Call API to download Excel
      const response = await fetch(
        `${API_BASE_URL}/reports/export-summary?${params.toString()}`,
        {
          method: 'GET',
          headers: {
            'Authorization': `Bearer ${token}`,
          },
        }
      );

      if (!response.ok) {
        if (response.status === 401) {
          message.error({ content: t('auth.sessionExpired'), key: 'export' });
          setShowLoginModal(true);
          return;
        }
        
        const errorData = await response.json().catch(() => ({ message: t('reports.exportError') }));
        throw new Error(errorData.message || t('reports.exportError'));
      }

      // Download file
      const blob = await response.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      
      // Get location name for filename
      let locationName = 'VPIC1';
      if (locationId !== 'all') {
        const location = locations.find(l => l.locationId === locationId);
        if (location) {
          locationName = location.locationName.replace(/\s+/g, '_');
        }
      }
      
      a.download = `Bao_cao_phat_thai_${year}_${locationName}.xlsx`;
      
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);

      message.success({ content: t('reports.exportSuccess'), key: 'export' });
    } catch (error: any) {
      console.error('Export error:', error);
      message.error({ content: error.message || t('reports.exportError'), key: 'export' });
    } finally {
      setExporting(false);
    }
  };

  if (!user) {
    return (
      <>
        <div style={{ padding: '24px' }}>
          <Card title={t('reports.title')}>
            <Empty
              image={<LockOutlined style={{ fontSize: 64, color: '#bfbfbf' }} />}
              description={t('reports.loginRequired')}
            >
              <Button type="primary" onClick={() => setShowLoginModal(true)}>
                {t('auth.login')}
              </Button>
            </Empty>
          </Card>
        </div>
        <LoginModal
          open={showLoginModal}
          onCancel={() => setShowLoginModal(false)}
          onSuccess={handleLoginSuccess}
        />
      </>
    );
  }

  return (
    <div style={{ padding: '24px' }}>
      <Card 
        title={
          <Space>
            <FileExcelOutlined />
            {t('reports.title')}
          </Space>
        }
      >
        <div style={{ marginBottom: 24 }}>
          <p style={{ fontSize: 14, color: '#666' }}>
            {t('reports.description')}
          </p>
        </div>

        <Form
          form={form}
          layout="vertical"
          initialValues={{
            year: new Date().getFullYear(),
            locationId: 'all',
            reportType: 'co2',
          }}
        >
          <Row gutter={16}>
            <Col xs={24} md={6}>
              <Form.Item
                label={t('reports.selectYear')}
                name="year"
                rules={[{ required: true, message: t('validation.required') }]}
              >
                <Select size="large">
                  {Array.from({ length: 10 }, (_, i) => new Date().getFullYear() - i).map(year => (
                    <Select.Option key={year} value={year}>{year}</Select.Option>
                  ))}
                </Select>
              </Form.Item>
            </Col>

            <Col xs={24} md={6}>
              <Form.Item
                label={t('reports.selectLocation')}
                name="locationId"
                rules={[{ required: true, message: t('validation.required') }]}
              >
                <Select size="large">
                  <Select.Option value="all">VPIC1 ({t('reports.allLocations')})</Select.Option>
                  {locations.map((location) => (
                    <Select.Option key={location.locationId} value={location.locationId}>
                      {translateLocationName(location.locationName)}
                    </Select.Option>
                  ))}
                </Select>
              </Form.Item>
            </Col>

            <Col xs={24} md={6}>
              <Form.Item
                label={t('reports.selectReportType')}
                name="reportType"
                rules={[{ required: true, message: t('validation.required') }]}
              >
                <Select size="large">
                  <Select.Option value="quantity">{t('reports.quantityReport')}</Select.Option>
                  <Select.Option value="co2">{t('reports.co2Report')}</Select.Option>
                </Select>
              </Form.Item>
            </Col>

            <Col xs={24} md={6}>
              <Form.Item label=" ">
                <Button
                  type="primary"
                  size="large"
                  icon={<DownloadOutlined />}
                  onClick={handleExportReport}
                  loading={exporting}
                  block
                >
                  {t('reports.exportReport')}
                </Button>
              </Form.Item>
            </Col>
          </Row>
        </Form>

        <div style={{ 
          marginTop: 32, 
          padding: 16, 
          background: '#f5f5f5', 
          borderRadius: 8 
        }}>
          <h4 style={{ marginBottom: 12 }}>{t('reports.reportFormat')}</h4>
          <ul style={{ marginBottom: 0, paddingLeft: 20 }}>
            <li>{t('reports.formatItem1')}</li>
            <li>{t('reports.formatItem2')}</li>
            <li>{t('reports.formatItem3')}</li>
            <li>{t('reports.formatItem4')}</li>
          </ul>
        </div>
      </Card>

      <LoginModal
        open={showLoginModal}
        onCancel={() => setShowLoginModal(false)}
        onSuccess={handleLoginSuccess}
      />
    </div>
  );
};

export default ReportsPage;
