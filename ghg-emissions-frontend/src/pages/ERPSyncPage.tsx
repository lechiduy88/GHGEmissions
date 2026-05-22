import React, { useState, useEffect } from 'react';
import { Typography, Button, DatePicker, Alert, Spin, Timeline, Tag, Space, message, Empty } from 'antd';
import { 
  SyncOutlined, 
  RocketOutlined,
  CheckCircleOutlined,
  InfoCircleOutlined,
  ClockCircleOutlined,
  ExclamationCircleOutlined,
  DownOutlined,
  UpOutlined,
  LockOutlined
} from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import axiosInstance from '../utils/axios';
import dayjs, { type Dayjs } from 'dayjs';
import { getFuelColor } from '../constants/colors';
import { useAuth } from '../contexts/AuthContext';
import LoginModal from '../components/LoginModal';

const { Title, Text } = Typography;

interface SyncResult {
  success: boolean;
  message: string;
  totalActivities: number;
  results: Array<{
    locationCode: string;
    locationName: string;
    quantity: number;
    co2e: number;
    status: string;
  }>;
}

interface SyncRequest {
  year: number;
  month: number;
}

interface SyncHistoryItem {
  id: string;
  type: string;
  timestamp: string;
  status: 'success' | 'error' | 'running';
  result?: SyncResult;
}

const ERPSyncPage: React.FC = () => {
  const { t } = useTranslation();
  const { user, isLoading } = useAuth();
  const queryClient = useQueryClient();
  const [showLoginModal, setShowLoginModal] = useState(false);
  const [selectedDate, setSelectedDate] = useState<Dayjs>(dayjs().subtract(1, 'month'));
  const [syncHistory, setSyncHistory] = useState<SyncHistoryItem[]>([]);
  const [expandedResults, setExpandedResults] = useState<Set<string>>(new Set());

  useEffect(() => {
    // Only show login modal if not loading and user is not authenticated
    if (!isLoading && !user) {
      setShowLoginModal(true);
    }
  }, [user, isLoading]);

  const handleLoginSuccess = () => {
    setShowLoginModal(false);
  };

  // Add custom scrollbar styles
  React.useEffect(() => {
    const style = document.createElement('style');
    style.textContent = `
      .custom-scrollbar::-webkit-scrollbar {
        width: 8px;
      }
      .custom-scrollbar::-webkit-scrollbar-track {
        background: #f1f1f1;
        border-radius: 4px;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb {
        background: #d9d9d9;
        border-radius: 4px;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb:hover {
        background: #bfbfbf;
      }
      @media (max-width: 991px) {
        .erp-sync-content {
          flex-direction: column !important;
        }
        .erp-sync-content > div:first-child {
          width: 100% !important;
        }
        .buttons-container {
          height: 400px !important;
        }
        .history-panel {
          height: 400px !important;
        }
      }
      @media (max-width: 767px) {
        .buttons-container {
          height: 350px !important;
        }
        .history-panel {
          height: 350px !important;
        }
      }
    `;
    document.head.appendChild(style);
    return () => {
      document.head.removeChild(style);
    };
  }, []);
  // Sync mutations
  const syncLPG = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/erp-data', request);
      return response.data;
    },
  });

  const syncC2H2 = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/c2h2-data', request);
      return response.data;
    },
  });

  const syncCO2 = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/co2-data', request);
      return response.data;
    },
  });

  const syncDieselNang = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/diesel-nang-data', request);
      return response.data;
    },
  });

  const syncDieselTai = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/diesel-tai-data', request);
      return response.data;
    },
  });

  const syncThepKhac = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/thepkhac-data', request);
      return response.data;
    },
  });

  const syncThepNVL = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/thepnvl-data', request);
      return response.data;
    },
  });

  const syncNhom = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/nhom-data', request);
      return response.data;
    },
  });

  const syncNhuaPE = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/nhuape-data', request);
      return response.data;
    },
  });
  const syncNhuaPVC = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/nhuapvc-data', request);
      return response.data;
    },
  });

  const syncAxitH2SO4 = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/axith2so4-data', request);
      return response.data;
    },
  });

  const syncPhanBon = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/phanbon-data', request);
      return response.data;
    },
  });

  const syncSonNuoc = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/sonnuoc-data', request);
      return response.data;
    },
  });

  const syncSonBot = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/sonbot-data', request);
      return response.data;
    },
  });

  const syncAll = useMutation({
    mutationFn: async (request: SyncRequest) => {
      const response = await axiosInstance.post('/sync/all-data', request);
      return response.data;
    },
  });
  const handleSync = async (type: 'lpg' | 'c2h2' | 'co2' | 'dieselnang' | 'dieseltai' | 'thepkhac' | 'thepnvl' | 'nhom' | 'nhuape' | 'nhuapvc' | 'axith2so4' | 'phanbon' | 'sonnuoc' | 'sonbot' | 'all') => {
    const request = {
      year: selectedDate.year(),
      month: selectedDate.month() + 1,
    };

    const syncId = `${type}-${Date.now()}`;
    
    // Add to history as running
    setSyncHistory(prev => [{
      id: syncId,
      type: type.toUpperCase(),
      timestamp: dayjs().format('HH:mm:ss DD/MM/YYYY'),
      status: 'running'
    }, ...prev]);

    try {
      let result: SyncResult;
      switch (type) {
        case 'lpg':
          result = await syncLPG.mutateAsync(request);
          break;
        case 'c2h2':
          result = await syncC2H2.mutateAsync(request);
          break;
        case 'co2':
          result = await syncCO2.mutateAsync(request);
          break;
        case 'dieselnang':
          result = await syncDieselNang.mutateAsync(request);
          break;
        case 'dieseltai':
          result = await syncDieselTai.mutateAsync(request);
          break;
        case 'thepkhac':
          result = await syncThepKhac.mutateAsync(request);
          break;
        case 'thepnvl':
          result = await syncThepNVL.mutateAsync(request);
          break;
        case 'nhom':
          result = await syncNhom.mutateAsync(request);
          break;
        case 'nhuape':
          result = await syncNhuaPE.mutateAsync(request);
          break;
        case 'nhuapvc':
          result = await syncNhuaPVC.mutateAsync(request);
          break;
        case 'axith2so4':
          result = await syncAxitH2SO4.mutateAsync(request);
          break;
        case 'phanbon':
          result = await syncPhanBon.mutateAsync(request);
          break;
        case 'sonnuoc':
          result = await syncSonNuoc.mutateAsync(request);
          break;
        case 'sonbot':
          result = await syncSonBot.mutateAsync(request);
          break;
        case 'all':
          result = await syncAll.mutateAsync(request);
          break;
        default:
          throw new Error('Invalid sync type');
      }
      // Update history with success
      setSyncHistory(prev => prev.map(item => 
        item.id === syncId 
          ? { ...item, status: 'success' as const, result }
          : item
      ));

      // Invalidate all related queries to refresh data
      await queryClient.invalidateQueries({ queryKey: ['activities'] });
      await queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      await queryClient.invalidateQueries({ queryKey: ['emission-categories'] });
      
      // Dispatch custom event to notify Dashboard to refresh
      window.dispatchEvent(new CustomEvent('erp-sync-success', { 
        detail: { year: request.year, month: request.month } 
      }));
      
      message.success(result.message);
    } catch (error: any) {
      // Update history with error
      const errorResult: SyncResult = { 
        success: false, 
        message: error.response?.data?.message || t('common.error'),
        totalActivities: 0,
        results: []
      };

      setSyncHistory(prev => prev.map(item => 
        item.id === syncId 
          ? { ...item, status: 'error' as const, result: errorResult }
          : item
      ));

      message.error(errorResult.message);
    }
  };

  const toggleResultExpansion = (itemId: string) => {
    setExpandedResults(prev => {
      const newSet = new Set(prev);
      if (newSet.has(itemId)) {
        newSet.delete(itemId);
      } else {
        newSet.add(itemId);
      }
      return newSet;
    });
  };

  const isAnyLoading = syncLPG.isPending || syncC2H2.isPending || syncCO2.isPending || syncDieselNang.isPending || syncDieselTai.isPending || syncThepKhac.isPending || syncThepNVL.isPending || syncNhom.isPending || syncNhuaPE.isPending || syncNhuaPVC.isPending || syncAxitH2SO4.isPending || syncPhanBon.isPending || syncSonNuoc.isPending || syncSonBot.isPending || syncAll.isPending;
  
  if (!user) {
    return (
      <>
        <div style={{ height: 'calc(100vh - 120px)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <Empty
            image={<LockOutlined style={{ fontSize: 64, color: '#bfbfbf' }} />}
            description={t('erpSync.loginRequired')}
          >
            <Button type="primary" onClick={() => setShowLoginModal(true)}>
              {t('auth.login')}
            </Button>
          </Empty>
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
    <div style={{ height: 'calc(100vh - 120px)', display: 'flex', flexDirection: 'column' }}>
      {/* Header */}
      <div style={{ 
        display: 'flex', 
        justifyContent: 'space-between', 
        alignItems: 'center', 
        marginBottom: '20px',
        padding: '0 16px',
        paddingTop: '16px',
        flexShrink: 0
      }}>
        <Title level={4} style={{ margin: 0, color: '#1976D2' }}>
          <SyncOutlined /> {t('erpSync.pageTitle')}
        </Title>
        <DatePicker
          value={selectedDate}
          onChange={(date) => date && setSelectedDate(date)}
          picker="month"
          format="MM/YYYY"
          size="large"
          disabled={isAnyLoading}
          placeholder={t('erpSync.selectMonth')}
        />
      </div>

      <div style={{ 
        padding: '0 16px',
        paddingBottom: '16px',
        flex: 1,
        minHeight: 0,
        display: 'flex',
        gap: '24px',
        flexDirection: 'row'
      }} className="erp-sync-content">
        {/* Cột trái - Grid các nút */}
        <div style={{ 
          width: '35%',
          minWidth: '300px',
          display: 'flex',
          flexDirection: 'column'
        }}>
          <div style={{ 
            height: '100%', 
            overflowY: 'auto', 
            overflowX: 'hidden',
            padding: '16px',
            border: '1px solid #f0f0f0',
            borderRadius: '8px',
            background: '#fff'
          }} className="custom-scrollbar buttons-container">
            {/* Các nút sắp xếp theo cột dọc */}
            <div style={{ 
              display: 'flex', 
              flexDirection: 'column', 
              gap: '12px'
            }}>
              {/* Nút TẤT CẢ DỮ LIỆU */}
              <Button
                type="primary"
                icon={<RocketOutlined />}
                onClick={() => handleSync('all')}
                loading={syncAll.isPending}
                disabled={isAnyLoading && !syncAll.isPending}
                size="large"
                style={{ 
                  height: '60px', 
                  width: '100%',
                  background: getFuelColor('all'), 
                  borderColor: getFuelColor('all'),
                  fontSize: '16px',
                  fontWeight: 'bold'
                }}
              >
                {t('erpSync.allData')}
              </Button>
            </div>
          </div>
        </div>

        {/* Cột phải - Lịch sử */}
        <div style={{ 
          flex: 1,
          minWidth: 0,
          display: 'flex',
          flexDirection: 'column'
        }}>
          <div style={{ 
            height: '100%', 
            background: '#fff', 
            borderRadius: '8px', 
            border: '1px solid #f0f0f0',
            display: 'flex',
            flexDirection: 'column'
          }} className="history-panel">
            <div style={{ 
              padding: '16px', 
              borderBottom: '1px solid #f0f0f0',
              display: 'flex',
              alignItems: 'center',
              gap: '8px'
            }}>
              <ClockCircleOutlined />
              <span style={{ fontWeight: 'bold' }}>{t('erpSync.syncHistory')}</span>
            </div>
            <div style={{ 
              flex: 1, 
              overflow: 'auto', 
              padding: '16px',
              overflowY: 'scroll'
            }} className="custom-scrollbar">
              {syncHistory.length === 0 ? (
                <div style={{ textAlign: 'center', padding: '40px', color: '#999' }}>
                  <InfoCircleOutlined style={{ fontSize: '48px', marginBottom: '16px' }} />
                  <div>{t('erpSync.noHistory')}</div>
                  <div>{t('erpSync.noHistoryDesc')}</div>
                </div>
              ) : (
                <Timeline
                  items={syncHistory.map((item) => ({
                    dot: item.status === 'running' ? (
                      <Spin size="small" />
                    ) : item.status === 'success' ? (
                      <CheckCircleOutlined style={{ color: '#0097A7' }} />
                    ) : (
                      <ExclamationCircleOutlined style={{ color: '#ff4d4f' }} />
                    ),
                    children: (
                      <div>
                        <Space>
                          <Tag color={
                            item.status === 'running' ? 'processing' :
                            item.status === 'success' ? 'success' : 'error'
                          }>
                            {item.type === 'LPG' ? '[GHG-1-03] LPG' :
                             item.type === 'C2H2' ? '[GHG-1-04] C2H2' :
                             item.type === 'CO2' ? '[GHG-1-08A] KHÍ CO2' :
                             item.type === 'DIESELNANG' ? '[GHG-1-07] XE NÂNG' :
                             item.type === 'DIESELTAI' ? '[GHG-1-06] XE TẢI' :
                             item.type === 'THEPKHAC' ? '[GHG-1-16B] THÉP KHÁC' :
                             item.type === 'THEPNVL' ? '[GHG-1-16A] THÉP NVL' :
                             item.type === 'NHOM' ? '[GHG-1-17] NHÔM' :
                             item.type === 'NHUAPE' ? '[GHG-1-18A3] NHỰA PE' :
                             item.type === 'NHUAPVC' ? '[GHG-1-18] NHỰA PVC' :
                             item.type === 'AXITH2SO4' ? '[GHG-1-21] AXIT H2SO4' :
                             item.type === 'PHANBON' ? '[GHG-1-19] PHÂN BÓN' :
                             item.type === 'SONNUOC' ? '[GHG-1-20A] SƠN NƯỚC' :
                             item.type === 'SONBOT' ? '[GHG-1-20B] SƠN BỘT' :
                             item.type === 'ALL' ? 'TẤT CẢ DỮ LIỆU' : item.type}
                          </Tag>
                          <Text type="secondary">{item.timestamp}</Text>
                        </Space>
                        {item.result && (
                          <div style={{ marginTop: '8px' }}>
                            <Alert
                              message={item.result.message}
                              type={item.result.success ? 'success' : 'error'}
                              showIcon
                            />
                            
                            {item.result.success && item.result.results && (
                              <div style={{ marginTop: '8px' }}>
                                <Text strong>{t('erpSync.viewDetails')}:</Text>
                                {item.type === 'ALL' && (
                                  <div style={{ marginTop: '4px', marginBottom: '8px' }}>
                                    <Tag color="green">
                                      {t('erpSync.syncSuccess')} {(item.result.results as any[]).length} {t('erpSync.fuelTypes')}
                                    </Tag>
                                    <Tag color="blue">
                                      {t('erpSync.totalCount', { count: item.result.totalActivities })}
                                    </Tag>
                                    <Button 
                                      type="link" 
                                      size="small"
                                      icon={expandedResults.has(item.id) ? <UpOutlined /> : <DownOutlined />}
                                      onClick={() => toggleResultExpansion(item.id)}
                                      style={{ padding: '0 4px' }}
                                    >
                                      {expandedResults.has(item.id) ? t('erpSync.hideDetails') : t('erpSync.viewDetails')}
                                    </Button>
                                  </div>
                                )}
                                {item.type === 'ALL' && expandedResults.has(item.id) ? (
                                  // Render nested results for "All Data" sync
                                  (item.result.results as any[]).map((subResult, subIdx) => (
                                    <div key={subIdx} style={{ marginTop: '12px', paddingLeft: '8px', borderLeft: '2px solid #f0f0f0' }}>
                                      <Tag color="cyan" style={{ marginBottom: '4px' }}>{subResult.type}</Tag>
                                      {subResult.result?.results && subResult.result.results.length > 0 ? (
                                        subResult.result.results.map((res: any, rIdx: number) => (
                                          <div key={rIdx} style={{ marginLeft: '16px', marginTop: '4px' }}>
                                            <Text>
                                              <Tag color="blue">{res.locationCode}</Tag>
                                              {res.locationName}: {res.quantity?.toLocaleString('vi-VN') ?? 0} 
                                              {subResult.type.includes('Diesel') || subResult.type.includes('DIESEL') ? ' lít' : ' kg'} → {res.co2e?.toFixed(3) ?? '0.000'} tCO₂e
                                            </Text>
                                          </div>
                                        ))
                                      ) : (
                                        <div style={{ marginLeft: '16px', marginTop: '4px', color: '#999' }}>
                                          <Text type="secondary">{t('erpSync.noData')}</Text>
                                        </div>
                                      )}
                                    </div>
                                  ))
                                ) : item.type !== 'ALL' ? (
                                  // Render flat results for single fuel sync
                                  item.result.results.map((result, idx) => (
                                    <div key={idx} style={{ marginLeft: '16px', marginTop: '4px' }}>
                                      <Text>
                                        <Tag color="blue">{result.locationCode}</Tag>
                                        {result.locationName}: {result.quantity?.toLocaleString('vi-VN') ?? 0} 
                                        {item.type.toUpperCase().includes('DIESEL') ? ' lít' : ' kg'} → {result.co2e?.toFixed(3) ?? '0.000'} tCO₂e
                                      </Text>
                                    </div>
                                  ))
                                ) : null}
                              </div>
                            )}
                          </div>
                        )}
                      </div>
                    )
                  }))}
                />
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ERPSyncPage;