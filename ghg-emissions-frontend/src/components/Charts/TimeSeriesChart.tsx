import React, { useMemo } from 'react';
import {
  LineChart,
  Line,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
} from 'recharts';
import { Empty } from 'antd';
import { useTranslation } from 'react-i18next';
import type { TimeSeriesData, DashboardSummary } from '../../types';

interface TimeSeriesChartProps {
  data: TimeSeriesData[];
  summary?: DashboardSummary | null;
}

const TimeSeriesChart: React.FC<TimeSeriesChartProps> = ({ data }) => {
  const { t } = useTranslation();
  
  // Dynamic colors for scopes - Vibrant distinct colors
  const getDynamicScopeColors = useMemo(() => {
    return {
      scope1: '#FF6B35', // Orange-red for combustion (Scope 1)
      scope2: '#1976D2', // Blue for electricity (Scope 2)
      scope3: '#26A69A', // Teal for indirect (Scope 3)
    };
  }, []);
  // Memoize chart data transformation for performance
  const chartData = useMemo(() => {
    if (!data || !Array.isArray(data) || data.length === 0) return [];
    
    return data.map(item => ({
      period: item.period,
      [t('dashboard.scope1')]: item.scope1,
      [t('dashboard.scope2')]: item.scope2,
      [t('dashboard.scope3')]: item.scope3,
    }));
  }, [data, t]);

  // Handle empty or invalid data
  if (!data || !Array.isArray(data) || data.length === 0) {
    return (
      <div 
        style={{ 
          display: 'flex', 
          alignItems: 'center', 
          justifyContent: 'center', 
          height: '100%',
          flexDirection: 'column'
        }}
        role="img"
        aria-label={t('dashboard.timeSeriesChart')}
      >
        <Empty 
          description={t('activities.noData')}
          image={Empty.PRESENTED_IMAGE_SIMPLE}
        />
      </div>
    );
  }

  // Custom tooltip with better formatting and accessibility
  const CustomTooltip = ({ active, payload, label }: any) => {
    if (active && payload && payload.length) {
      return (
        <div 
          style={{ 
            backgroundColor: 'rgba(255, 255, 255, 0.96)', 
            padding: '12px 16px', 
            border: '1px solid #d9d9d9',
            borderRadius: '6px',
            boxShadow: '0 2px 8px rgba(0,0,0,0.15)'
          }}
          role="tooltip"
        >
          <p style={{ margin: '0 0 8px', fontWeight: 600, fontSize: '13px', color: '#262626' }}>
            {label}
          </p>
          {payload.map((entry: any, index: number) => (
            <p 
              key={index} 
              style={{ 
                margin: '4px 0', 
                color: entry.color,
                fontSize: '12px',
                display: 'flex',
                justifyContent: 'space-between',
                gap: '16px'
              }}
            >
              <span>{entry.name}:</span>
              <span style={{ fontWeight: 600 }}>
                {entry.value.toFixed(2)} tCO₂e
              </span>
            </p>
          ))}
        </div>
      );
    }
    return null;
  };

  return (
    <div style={{ width: '100%', height: '100%', minHeight: '300px' }} role="img" aria-label={t('dashboard.timeSeriesChart')}>
      <ResponsiveContainer width="100%" height="100%">
        <LineChart
          data={chartData}
          margin={{ top: 10, right: 30, left: 10, bottom: 10 }}
        >
          <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
          <XAxis 
            dataKey="period" 
            style={{ fontSize: '12px' }}
            tick={{ fill: '#595959' }}
            tickLine={{ stroke: '#d9d9d9' }}
            axisLine={{ stroke: '#d9d9d9' }}
          />
          <YAxis 
            label={{ 
              value: 'tCO₂e', 
              angle: -90, 
              position: 'insideLeft',
              style: { fontSize: '12px', fill: '#595959' }
            }}
            style={{ fontSize: '12px' }}
            tick={{ fill: '#595959' }}
            tickLine={{ stroke: '#d9d9d9' }}
            axisLine={{ stroke: '#d9d9d9' }}
          />
          <Tooltip content={<CustomTooltip />} />
          <Legend 
            wrapperStyle={{ fontSize: '13px', paddingTop: '10px' }}
            iconType="line"
            iconSize={16}
          />
          <Line 
            type="monotone" 
            dataKey={t('dashboard.scope1')} 
            stroke={getDynamicScopeColors.scope1} 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name={t('dashboard.scope1')}
          />
          <Line 
            type="monotone" 
            dataKey={t('dashboard.scope2')} 
            stroke={getDynamicScopeColors.scope2} 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name={t('dashboard.scope2')}
          />
          <Line 
            type="monotone" 
            dataKey={t('dashboard.scope3')} 
            stroke={getDynamicScopeColors.scope3} 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name={t('dashboard.scope3')}
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
};

export default TimeSeriesChart;
