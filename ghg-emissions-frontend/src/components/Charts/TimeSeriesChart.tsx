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
import type { TimeSeriesData } from '../../types';

interface TimeSeriesChartProps {
  data: TimeSeriesData[];
}

const TimeSeriesChart: React.FC<TimeSeriesChartProps> = ({ data }) => {
  // Memoize chart data transformation for performance
  const chartData = useMemo(() => {
    if (!data || !Array.isArray(data) || data.length === 0) return [];
    
    return data.map(item => ({
      period: item.period,
      'Phạm vi 1': item.scope1 / 1000,
      'Phạm vi 2': item.scope2 / 1000,
      'Phạm vi 3': item.scope3 / 1000,
    }));
  }, [data]);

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
        aria-label="Không có dữ liệu biểu đồ"
      >
        <Empty 
          description="Không có dữ liệu phát thải trong khoảng thời gian này"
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
                {entry.value.toFixed(2)} tCO₂eq
              </span>
            </p>
          ))}
        </div>
      );
    }
    return null;
  };

  return (
    <div style={{ width: '100%', height: '100%', minHeight: '300px' }} role="img" aria-label="Biểu đồ xu hướng phát thải theo thời gian">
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
              value: 'tCO₂eq', 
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
            dataKey="Phạm vi 1" 
            stroke="#cf1322" 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name="Phạm vi 1"
          />
          <Line 
            type="monotone" 
            dataKey="Phạm vi 2" 
            stroke="#faad14" 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name="Phạm vi 2"
          />
          <Line 
            type="monotone" 
            dataKey="Phạm vi 3" 
            stroke="#52c41a" 
            strokeWidth={2.5}
            dot={{ r: 4, strokeWidth: 2, fill: '#fff' }}
            activeDot={{ r: 6, strokeWidth: 2 }}
            name="Phạm vi 3"
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
};

export default TimeSeriesChart;
