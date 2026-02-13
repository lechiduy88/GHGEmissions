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
import type { DashboardSummary } from '../../types';

interface ScopePieChartProps {
  summary: DashboardSummary | null;
}

const COLORS = {
  scope1: '#cf1322', // Red for Scope 1 - Direct emissions
  scope2: '#faad14', // Orange for Scope 2 - Indirect energy
  scope3: '#52c41a', // Green for Scope 3 - Value chain
};

const ScopePieChart: React.FC<ScopePieChartProps> = ({ summary }) => {
  // Memoize chart data preparation
  const chartData = useMemo(() => {
    if (!summary || summary.totalCO2eq === 0) return [];
    
    return [
      {
        name: 'Phạm vi 1',
        value: summary.scope1,
        percentage: summary.scope1Percentage,
        color: COLORS.scope1,
      },
      {
        name: 'Phạm vi 2',
        value: summary.scope2,
        percentage: summary.scope2Percentage,
        color: COLORS.scope2,
      },
      {
        name: 'Phạm vi 3',
        value: summary.scope3,
        percentage: summary.scope3Percentage,
        color: COLORS.scope3,
      },
    ].filter(item => item.value > 0); // Only show scopes with data
  }, [summary]);

  if (!summary || summary.totalCO2eq === 0 || chartData.length === 0) {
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
        aria-label="Không có dữ liệu biểu đồ"
      >
        <Empty 
          description="Không có dữ liệu phát thải"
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
            <span style={{ fontWeight: 600 }}>{(data.value / 1000).toFixed(2)}</span> tCO₂eq
          </p>
          <p style={{ margin: '4px 0 0', fontSize: '12px', color: '#8c8c8c' }}>
            {data.percentage.toFixed(1)}% của tổng
          </p>
        </div>
      );
    }
    return null;
  };

  return (
    <div style={{ width: '100%', height: '100%', minHeight: '300px' }} role="img" aria-label="Biểu đồ tỷ lệ phát thải theo phạm vi">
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
