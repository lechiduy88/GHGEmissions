import React, { useMemo } from 'react';
import { Tag, Tooltip, Empty, Spin } from 'antd';
import { TrophyOutlined, FireOutlined, ThunderboltOutlined, GlobalOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import type { TopSource, DashboardSummary } from '../../types';

interface TopSourcesTableProps {
  data: TopSource[];
  loading?: boolean;
  summary?: DashboardSummary | null;
}

interface TopSourceWithRank extends TopSource {
  rank: number;
  scope: string;
  category: string;
}

const TopSourcesTable: React.FC<TopSourcesTableProps> = ({ data, loading = false, summary }) => {
  const { t } = useTranslation();
  
  // Dynamic colors based on emission percentage - matching Dashboard cards
  const getDynamicScopeColors = useMemo(() => {
    if (!summary) {
      return {
        scope1: { color: '#FF6B35', antdColor: 'orange' },
        scope2: { color: '#1976D2', antdColor: 'blue' },
        scope3: { color: '#26A69A', antdColor: 'cyan' },
      };
    }
    
    const scopes = [
      { name: 'scope1' as const, percent: summary.scope1Percentage || 0 },
      { name: 'scope2' as const, percent: summary.scope2Percentage || 0 },
      { name: 'scope3' as const, percent: summary.scope3Percentage || 0 },
    ].sort((a, b) => b.percent - a.percent);
    
    const colorLevels = [
      { color: '#FF6B35', antdColor: 'orange' },
      { color: '#1976D2', antdColor: 'blue' },
      { color: '#26A69A', antdColor: 'cyan' },
    ];
    
    return {
      [scopes[0].name]: colorLevels[0],
      [scopes[1].name]: colorLevels[1], 
      [scopes[2].name]: colorLevels[2],
    };
  }, [summary]);

  // Memoize data transformation
  const dataWithRank: TopSourceWithRank[] = useMemo(() => {
    if (!data || !Array.isArray(data)) return [];
    
    return data.map((item, index) => ({
      ...item,
      rank: index + 1,
      scope: item.scope || '-',
      category: item.category || '-',
    }));
  }, [data]);

  // Dữ liệu CO2e đã là Tấn, chỉ format hiển thị
  const toTons = (CO2e: number) => CO2e.toLocaleString('vi-VN', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  // Get scope icon
  const getScopeIcon = (scope: string) => {
    switch (scope) {
      case '1': return <FireOutlined aria-hidden="true" />;
      case '2': return <ThunderboltOutlined aria-hidden="true" />;
      case '3': return <GlobalOutlined aria-hidden="true" />;
      default: return null;
    }
  };

  // Render rank badge
  const renderRank = (rank: number) => {
    const colors = {
      1: { bg: '#fff1f0', border: '#ffa39e', text: '#cf1322' },
      2: { bg: '#fff7e6', border: '#ffd591', text: '#d46b08' },
      3: { bg: '#fffbe6', border: '#ffe58f', text: '#d48806' },
    };
    const color = colors[rank as keyof typeof colors];
    
    return (
      <Tooltip title={rank === 1 ? t('dashboard.topSource') : `${t('dashboard.rank')} ${rank}`}>
        <Tag 
          icon={rank <= 3 ? <TrophyOutlined /> : null}
          color={rank === 1 ? 'red' : rank === 2 ? 'orange' : rank === 3 ? 'gold' : 'default'}
          style={color ? {
            backgroundColor: color.bg,
            borderColor: color.border,
            color: color.text,
            fontWeight: 600,
          } : {}}
        >
          #{rank}
        </Tag>
      </Tooltip>
    );
  };

  // Render scope tag
  const renderScope = (scope: string) => {
    const scopeColorMap = {
      '1': getDynamicScopeColors.scope1,
      '2': getDynamicScopeColors.scope2,
      '3': getDynamicScopeColors.scope3,
    };
    const scopeConfig = scopeColorMap[scope as keyof typeof scopeColorMap];
    const { antdColor, color } = scopeConfig || { antdColor: 'default', color: '#666' };
    const label = scope === '1' ? t('dashboard.scope1') : scope === '2' ? t('dashboard.scope2') : scope === '3' ? t('dashboard.scope3') : `${t('dashboard.scope')} ${scope}`;
    
    return (
      <Tag 
        color={antdColor} 
        icon={getScopeIcon(scope)} 
        style={{ 
          margin: 0,
          backgroundColor: scope === '1' || scope === '2' || scope === '3' ? `${color}15` : undefined,
          borderColor: color,
          color: color,
        }}
      >
        {label}
      </Tag>
    );
  };

  if (loading) {
    return (
      <div style={{ textAlign: 'center', padding: '40px' }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!dataWithRank || dataWithRank.length === 0) {
    return (
      <Empty 
        description={t('activities.noData')}
        image={Empty.PRESENTED_IMAGE_SIMPLE}
      />
    );
  }

  return (
    <div style={{ width: '100%', overflowX: 'auto' }}>
      <table style={{
        width: '100%',
        borderCollapse: 'collapse',
        fontSize: '14px',
      }}>
        <thead>
          <tr style={{ 
            backgroundColor: '#fafafa',
            borderBottom: '1px solid #f0f0f0',
          }}>
            <th style={{
              padding: '12px 16px',
              textAlign: 'center',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
              width: '90px',
            }}>
              {t('dashboard.rank')}
            </th>
            <th style={{
              padding: '12px 16px',
              textAlign: 'left',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
            }}>
              {t('dashboard.sourceName')}
            </th>
            <th style={{
              padding: '12px 16px',
              textAlign: 'center',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
              width: '110px',
            }}>
              {t('dashboard.scope')}
            </th>
            <th style={{
              padding: '12px 16px',
              textAlign: 'left',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
              width: '140px',
            }}>
              {t('dashboard.category')}
            </th>
            <th style={{
              padding: '12px 16px',
              textAlign: 'right',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
              width: '160px',
            }}>
              {t('dashboard.emissionsAmount')}
            </th>
            <th style={{
              padding: '12px 16px',
              textAlign: 'right',
              fontWeight: 600,
              color: 'rgba(0, 0, 0, 0.85)',
              width: '90px',
            }}>
              {t('dashboard.percentage')}
            </th>
          </tr>
        </thead>
        <tbody>
          {dataWithRank.map((record) => (
            <tr 
              key={record.rank}
              style={{
                backgroundColor: record.rank === 1 ? '#fff1f0' : '#fff',
                borderBottom: '1px solid #f0f0f0',
                transition: 'background-color 0.3s',
              }}
              onMouseEnter={(e) => {
                if (record.rank !== 1) {
                  e.currentTarget.style.backgroundColor = '#fafafa';
                }
              }}
              onMouseLeave={(e) => {
                if (record.rank !== 1) {
                  e.currentTarget.style.backgroundColor = '#fff';
                }
              }}
            >
              <td style={{ padding: '12px 16px', textAlign: 'center' }}>
                {renderRank(record.rank)}
              </td>
              <td style={{ padding: '12px 16px' }}>
                <Tooltip title={record.sourceName} placement="topLeft">
                  <span style={{ 
                    fontWeight: 500, 
                    color: '#262626',
                    display: 'block',
                    overflow: 'hidden',
                    textOverflow: 'ellipsis',
                    whiteSpace: 'nowrap',
                  }}>
                    {record.sourceName}
                  </span>
                </Tooltip>
              </td>
              <td style={{ padding: '12px 16px', textAlign: 'center' }}>
                {renderScope(record.scope)}
              </td>
              <td style={{ padding: '12px 16px' }}>
                <Tooltip title={record.category} placement="topLeft">
                  <span style={{ 
                    color: '#595959',
                    display: 'block',
                    overflow: 'hidden',
                    textOverflow: 'ellipsis',
                    whiteSpace: 'nowrap',
                  }}>
                    {record.category}
                  </span>
                </Tooltip>
              </td>
              <td style={{ padding: '12px 16px', textAlign: 'right' }}>
                <span style={{ fontWeight: 600, color: '#1976D2', fontSize: '14px' }}>
                  {record.CO2e ? toTons(record.CO2e) : '0.00'}
                </span>
              </td>
              <td style={{ padding: '12px 16px', textAlign: 'right' }}>
                <span style={{ fontWeight: 500, color: '#595959' }}>
                  {record.percentage.toFixed(1)}%
                </span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};

export default TopSourcesTable;
