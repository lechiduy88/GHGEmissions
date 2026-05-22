import React from 'react';
import {
  PieChart,
  Pie,
  Cell,
  ResponsiveContainer,
  Legend,
  Tooltip,
} from 'recharts';
import { Empty } from 'antd';
import { getFuelColor as getEmissionColor } from '../../constants/colors';

interface FuelPieChartProps {
  data: Array<{
    name: string;
    value: number;
  }>;
}

const COLORS = ['#FF6B35', '#1976D2', '#26A69A', '#7B1FA2', '#FF8C42', '#546E7A', '#E91E63', '#689F38', '#FBC02D', '#AB47BC', '#607D8B', '#00897B'];

// Enhanced color mapping function using new color scheme
export const getFuelColor = (fuelName: string) => {
  // Map GHG codes and fuel names to color keys
  const ghgToColorMap: Record<string, string> = {
    // GHG codes
    '[GHG-1-03]': 'lpg',
    '[GHG-1-04]': 'c2h2',
    '[GHG-1-05]': 'xang',
    '[GHG-1-06]': 'dieseltai',
    '[GHG-1-07]': 'dieselnang',
    '[GHG-1-08A]': 'co2',
    '[GHG-1-16A]': 'thepnvl',
    '[GHG-1-16B]': 'thepkhac',
    '[GHG-1-17]': 'nhom',
    '[GHG-1-18]': 'nhuapvc',
    '[GHG-1-18A.1]': 'nhuapvc',
    '[GHG-1-18A3]': 'nhuape',
    '[GHG-1-19]': 'phanbon',
    '[GHG-1-20A]': 'sonnuoc',
    '[GHG-1-20B]': 'sonbot',
    '[GHG-1-21]': 'axith2so4',
    // Fuel names (legacy support)
    'LPG': 'lpg',
    'Gas LPG': 'lpg',
    'C2H2': 'c2h2',
    'Acetylene': 'c2h2',
    'Xăng': 'xang',
    'Xe tải': 'dieseltai',
    'Diesel (Xe tải)': 'dieseltai',
    'Xe nâng': 'dieselnang', 
    'Diesel (Xe nâng)': 'dieselnang',
    'Khí CO2': 'co2',
    'CO2': 'co2',
    'Thép NVL': 'thepnvl',
    'Thép khác': 'thepkhac',
    'Nhôm': 'nhom',
    'Nhựa PVC': 'nhuapvc',
    'PVC': 'nhuapvc',
    'Nhựa PE': 'nhuape',
    'PE': 'nhuape',
    'Phân bón': 'phanbon',
    'Sơn nước': 'sonnuoc',
    'Sơn bột': 'sonbot',
    'Axit H2SO4': 'axith2so4',
    'H2SO4': 'axith2so4',
  };

  // Try to find exact match first
  const colorKey = ghgToColorMap[fuelName];
  if (colorKey) {
    return getEmissionColor(colorKey);
  }

  // Fallback to partial matching
  const lowerFuelName = fuelName.toLowerCase();
  for (const [key, value] of Object.entries(ghgToColorMap)) {
    if (lowerFuelName.includes(key.toLowerCase()) || key.toLowerCase().includes(lowerFuelName)) {
      return getEmissionColor(value);
    }
  }

  // Final fallback to hash-based color selection
  let hash = 0;
  for (let i = 0; i < fuelName.length; i++) {
    hash = fuelName.charCodeAt(i) + ((hash << 5) - hash);
  }
  const index = Math.abs(hash) % COLORS.length;
  return COLORS[index];
};

const FuelPieChart: React.FC<FuelPieChartProps> = ({ data }) => {
  if (!data || data.length === 0) {
    return (
      <div 
        style={{ 
          display: 'flex', 
          alignItems: 'center', 
          justifyContent: 'center', 
          height: '100%',
        }}
      >
        <Empty 
          description="Không có dữ liệu phát thải"
          image={Empty.PRESENTED_IMAGE_SIMPLE}
        />
      </div>
    );
  }

  const total = data.reduce((sum, item) => sum + item.value, 0);

  const renderLabel = (entry: any) => {
    const percentage = total > 0 ? (entry.value / total * 100) : 0;
    if (percentage < 5) return '';
    return `${percentage.toFixed(1)}%`;
  };

  const CustomTooltip = ({ active, payload }: any) => {
    if (active && payload && payload.length) {
      const data = payload[0];
      const percentage = total > 0 ? (data.value / total * 100) : 0;
      return (
        <div 
          style={{ 
            backgroundColor: 'rgba(255, 255, 255, 0.96)', 
            padding: '12px 16px', 
            border: '1px solid #d9d9d9',
            borderRadius: '6px',
            boxShadow: '0 2px 8px rgba(0,0,0,0.15)'
          }}
        >
          <p style={{ margin: '0 0 6px', fontWeight: 600, fontSize: 13, color: data.payload.fill }}>
            {data.name}
          </p>
          <p style={{ margin: '4px 0', fontSize: 12, color: '#595959' }}>
            <span style={{ fontWeight: 600 }}>{data.value.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}</span> tCO₂e
          </p>
          <p style={{ margin: '4px 0 0', fontSize: 12, color: '#8c8c8c' }}>
            {percentage.toFixed(1)}% của tổng
          </p>
        </div>
      );
    }
    return null;
  };

  return (
    <ResponsiveContainer width="100%" height="100%">
      <PieChart>
        <Pie
          data={data}
          cx="50%"
          cy="45%"
          labelLine={{
            stroke: '#8c8c8c',
            strokeWidth: 1,
          }}
          label={renderLabel}
          outerRadius="70%"
          dataKey="value"
          paddingAngle={2}
        >
          {data.map((entry, index) => (
            <Cell 
              key={`cell-${index}`} 
              fill={getFuelColor(entry.name)}
              stroke="#fff"
              strokeWidth={2}
            />
          ))}
        </Pie>
        <Tooltip content={<CustomTooltip />} />
        <Legend 
          verticalAlign="bottom" 
          height={50}
          wrapperStyle={{ fontSize: 13, paddingTop: 10 }}
          iconType="circle"
          iconSize={10}
        />
      </PieChart>
    </ResponsiveContainer>
  );
};

export default FuelPieChart;
