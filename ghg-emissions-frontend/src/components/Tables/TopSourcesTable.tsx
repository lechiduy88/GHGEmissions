import React, { useMemo } from 'react';
import { Table, Tag, Tooltip, Empty } from 'antd';
import { TrophyOutlined, FireOutlined, ThunderboltOutlined, GlobalOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { TopSource } from '../../types';

interface TopSourcesTableProps {
  data: TopSource[];
  loading?: boolean;
}

interface TopSourceWithRank extends TopSource {
  rank: number;
  scope: string;
  category: string;
}

const TopSourcesTable: React.FC<TopSourcesTableProps> = ({ data, loading = false }) => {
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

  // Convert kgCO2eq to tCO2eq (tons)
  const toTons = (kgCO2eq: number) => (kgCO2eq / 1000).toLocaleString('vi-VN', {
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

  const columns: ColumnsType<TopSourceWithRank> = [
    {
      title: 'Xếp hạng',
      dataIndex: 'rank',
      key: 'rank',
      width: 100,
      align: 'center',
      fixed: 'left',
      render: (rank: number) => {
        const colors = {
          1: { bg: '#fff1f0', border: '#ffa39e', text: '#cf1322' },
          2: { bg: '#fff7e6', border: '#ffd591', text: '#d46b08' },
          3: { bg: '#fffbe6', border: '#ffe58f', text: '#d48806' },
        };
        const color = colors[rank as keyof typeof colors];
        
        return (
          <Tooltip title={rank === 1 ? 'Nguồn phát thải cao nhất' : `Xếp hạng ${rank}`}>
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
      },
    },
    {
      title: 'Tên Nguồn Phát thải',
      dataIndex: 'sourceName',
      key: 'sourceName',
      ellipsis: {
        showTitle: false,
      },
      render: (name: string) => (
        <Tooltip title={name} placement="topLeft">
          <span style={{ fontWeight: 500, color: '#262626' }}>{name}</span>
        </Tooltip>
      ),
    },
    {
      title: 'Phạm vi',
      dataIndex: 'scope',
      key: 'scope',
      width: 130,
      align: 'center',
      render: (scope: string) => {
        const config = {
          '1': { color: 'red', label: 'Phạm vi 1' },
          '2': { color: 'orange', label: 'Phạm vi 2' },
          '3': { color: 'green', label: 'Phạm vi 3' },
        };
        const { color, label } = config[scope as keyof typeof config] || { color: 'default', label: 'N/A' };
        
        return (
          <Tag color={color} icon={getScopeIcon(scope)} style={{ margin: 0 }}>
            {label}
          </Tag>
        );
      },
    },
    {
      title: 'Danh mục',
      dataIndex: 'category',
      key: 'category',
      width: 200,
      ellipsis: {
        showTitle: false,
      },
      render: (category: string) => (
        <Tooltip title={category} placement="topLeft">
          <span style={{ color: '#595959' }}>{category}</span>
        </Tooltip>
      ),
    },
    {
      title: 'Lượng Phát thải (tấn CO₂eq)',
      dataIndex: 'co2eq',
      key: 'co2eq',
      width: 180,
      align: 'right',
      sorter: (a, b) => a.co2eq - b.co2eq,
      render: (co2eq: number) => (
        <span style={{ fontWeight: 600, color: '#1890ff', fontSize: '14px' }}>
          {toTons(co2eq)}
        </span>
      ),
    },
    {
      title: 'Tỷ lệ (%)',
      dataIndex: 'percentage',
      key: 'percentage',
      width: 110,
      align: 'right',
      sorter: (a, b) => a.percentage - b.percentage,
      render: (percentage: number) => (
        <span style={{ fontWeight: 500, color: '#595959' }}>
          {percentage.toFixed(1)}%
        </span>
      ),
    },
  ];

  return (
    <Table
      columns={columns}
      dataSource={dataWithRank}
      loading={loading}
      rowKey="rank"
      pagination={false}
      size="middle"
      scroll={{ x: 800 }}
      locale={{
        emptyText: (
          <Empty 
            description="Không có dữ liệu nguồn phát thải"
            image={Empty.PRESENTED_IMAGE_SIMPLE}
          />
        ),
      }}
      rowClassName={(record) => 
        record.rank === 1 ? 'top-source-row-highlight' : ''
      }
      style={{
        '--top-row-bg': '#fff1f0',
      } as React.CSSProperties}
    />
  );
};

export default TopSourcesTable;
