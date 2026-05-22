import React, { useMemo } from 'react';
import {
  PieChart,
  Pie,
  Cell,
  ResponsiveContainer,
  Legend,
  Tooltip,
} from 'recharts';
import { Empty } from 'antd';
import { useTranslation } from 'react-i18next';
import type { DashboardSummary } from '../../types';

interface ScopePieChartProps {
  summary: DashboardSummary | null;
}

// Dynamic colors for scopes - Vibrant distinct colors
const getDynamicScopeColors = (summary: DashboardSummary | null) => {
  if (!summary) {
    return {
      scope1: '#FF6B35', // Orange-red for combustion (Scope 1)
      scope2: '#1976D2', // Blue for electricity (Scope 2)
      scope3: '#26A69A', // Teal for indirect (Scope 3)
    };
  }
  
  // Fixed colors for consistency
  return {
    scope1: '#FF6B35', // Always orange-red for Scope 1 (combustion)
    scope2: '#1976D2', // Always blue for Scope 2 (electricity)
    scope3: '#26A69A', // Always teal for Scope 3 (indirect)
  };
};

const ScopePieChart: React.FC<ScopePieChartProps> = ({ summary }) => {
  const { t } = useTranslation();
  
  // Memoize chart data preparation with dynamic colors
  const chartData = useMemo(() => {
    if (!summary || summary.totalCO2e === 0) return [];
    
    const dynamicColors = getDynamicScopeColors(summary);
    
    return [
      {
        name: t('dashboard.scope1'),
        value: summary.scope1,
        percentage: summary.scope1Percentage,
        color: dynamicColors.scope1,
      },
      {
        name: t('dashboard.scope2'),
        value: summary.scope2,
        percentage: summary.scope2Percentage,
        color: dynamicColors.scope2,
      },
      {
        name: t('dashboard.scope3'),
        value: summary.scope3,
        percentage: summary.scope3Percentage,
        color: dynamicColors.scope3,
      },
    ].filter(item => item.value > 0); // Only show scopes with data
  }, [summary, t]);

  if (!summary || summary.totalCO2e === 0 || chartData.length === 0) {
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
        aria-label={t('dashboard.scopePieChart')}
      >
        <Empty 
          description={t('activities.noData')}
          image={Empty.PRESENTED_IMAGE_SIMPLE}
        />
      </div>
    );
  }

  // Custom label with better visibility
  const renderLabel = (entry: any) => {
    if (entry.percentage < 5) return ''; // Hide label if too small
    return `${entry.percentage.toFixed(1)}%`;
  };

  // Custom tooltip with better formatting
  const CustomTooltip = ({ active, payload }: any) => {
    if (active && payload && payload.length) {
      const data = payload[0].payload;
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
          <p style={{ margin: '0 0 6px', fontWeight: 600, fontSize: '13px', color: data.color }}>
            {data.name}
          </p>
          <p style={{ margin: '4px 0', fontSize: '12px', color: '#595959' }}>
            <span style={{ fontWeight: 600 }}>{data.value.toFixed(2)}</span> tCO₂e
          </p>
          <p style={{ margin: '4px 0 0', fontSize: '12px', color: '#8c8c8c' }}>
            {data.percentage.toFixed(1)}% {t('dashboard.totalEmissionsTooltip').toLowerCase()}
          </p>
        </div>
      );
    }
    return null;
  };

  return (
    <div style={{ width: '100%', height: '100%', minHeight: '300px' }} role="img" aria-label={t('dashboard.scopePieChart')}>
      <ResponsiveContainer width="100%" height="100%">
        <PieChart>
          <Pie
            data={chartData}
            cx="50%"
            cy="45%"
            labelLine={{
              stroke: '#8c8c8c',
              strokeWidth: 1,
            }}
            label={renderLabel}
            outerRadius="70%"
            fill="#8884d8"
            dataKey="value"
            paddingAngle={2}
          >
            {chartData.map((entry, index) => (
              <Cell 
                key={`cell-${index}`} 
                fill={entry.color}
                stroke="#fff"
                strokeWidth={2}
              />
            ))}
          </Pie>
          <Tooltip content={<CustomTooltip />} />
          <Legend 
            verticalAlign="bottom" 
            height={50}
            wrapperStyle={{ fontSize: '13px', paddingTop: '10px' }}
            iconType="circle"
            iconSize={10}
          />
        </PieChart>
      </ResponsiveContainer>
    </div>
  );
};

export default ScopePieChart;
