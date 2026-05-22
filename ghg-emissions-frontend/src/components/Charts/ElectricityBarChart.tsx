import React from 'react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer, Cell } from 'recharts';

interface ElectricityBarChartProps {
  data: Array<{ name: string; value: number }>;
}

const ElectricityBarChart: React.FC<ElectricityBarChartProps> = ({ data }) => {
  // Color for electricity (Scope 2)
  const ELECTRICITY_COLOR = '#00838F';

  const formatValue = (value: number) => {
    return value.toLocaleString('vi-VN', { 
      minimumFractionDigits: 2,
      maximumFractionDigits: 2 
    });
  };

  return (
    <ResponsiveContainer width="100%" height="100%">
      <BarChart
        data={data}
        margin={{ top: 20, right: 30, left: 20, bottom: 40 }}
      >
        <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
        <XAxis 
          dataKey="name" 
          tick={{ fontSize: 14 }}
          label={{ 
            value: 'Tháng', 
            position: 'insideBottom', 
            offset: -10,
            style: { fontSize: 14, fontWeight: 500 }
          }}
        />
        <YAxis 
          tick={{ fontSize: 12 }}
          label={{ 
            value: 'tCO₂e', 
            angle: -90, 
            position: 'insideLeft',
            style: { fontSize: 12 }
          }}
        />
        <Tooltip 
          formatter={(value: any) => [formatValue(Number(value || 0)) + ' tCO₂e', 'Phát thải']}
          contentStyle={{ 
            backgroundColor: 'rgba(255, 255, 255, 0.95)',
            border: '1px solid #ccc',
            borderRadius: 4
          }}
        />
        <Legend 
          wrapperStyle={{ paddingTop: 10 }}
          formatter={() => 'Phát thải điện'}
        />
        <Bar 
          dataKey="value" 
          fill={ELECTRICITY_COLOR}
          radius={[8, 8, 0, 0]}
          maxBarSize={60}
        >
          {data.map((_entry, index) => (
            <Cell key={`cell-${index}`} fill={ELECTRICITY_COLOR} />
          ))}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
};

export default ElectricityBarChart;
