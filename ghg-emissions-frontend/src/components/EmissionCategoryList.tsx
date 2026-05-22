import React from 'react';
import { Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import type { EmissionCategory } from '../types/EmissionCategory';

const { Text } = Typography;

interface EmissionCategoryListProps {
  categories: EmissionCategory[];
  loading?: boolean;
  onCategoryClick?: (category: EmissionCategory) => void;
}

const EmissionCategoryList: React.FC<EmissionCategoryListProps> = ({
  categories,
  loading = false,
  onCategoryClick,
}) => {
  const getScopeColor = (scopeName: string): string => {
    const scopeColors: Record<string, string> = {
      'Scope 1': 'red',
      'Scope 2': 'orange',
      'Scope 3': 'blue',
    };
    return scopeColors[scopeName] || 'default';
  };

  const columns: ColumnsType<EmissionCategory> = [
    {
      title: 'Icon',
      dataIndex: 'icon',
      key: 'icon',
      width: 60,
      render: (icon: string) => (
        <span style={{ fontSize: '24px' }}>{icon || '📊'}</span>
      ),
    },
    {
      title: 'Tên Danh Mục',
      dataIndex: 'categoryName',
      key: 'categoryName',
      render: (text: string) => <Text strong>{text}</Text>,
    },
    {
      title: 'Phạm Vi',
      dataIndex: 'scopeName',
      key: 'scopeName',
      width: 120,
      render: (scopeName: string) => (
        <Tag color={getScopeColor(scopeName)}>{scopeName}</Tag>
      ),
      filters: [
        { text: 'Scope 1', value: 'Scope 1' },
        { text: 'Scope 2', value: 'Scope 2' },
        { text: 'Scope 3', value: 'Scope 3' },
      ],
      onFilter: (value, record) => record.scopeName === value,
    },
    {
      title: 'Mô Tả',
      dataIndex: 'description',
      key: 'description',
      render: (text: string) => (
        <Text type="secondary">{text || '—'}</Text>
      ),
    },
  ];

  return (
    <Table
      columns={columns}
      dataSource={categories}
      rowKey="categoryId"
      loading={loading}
      pagination={{
        pageSize: 10,
        showSizeChanger: true,
        showTotal: (total) => `Tổng ${total} danh mục`,
      }}
      onRow={(record) => ({
        onClick: () => onCategoryClick?.(record),
        style: { cursor: onCategoryClick ? 'pointer' : 'default' },
      })}
    />
  );
};

export default EmissionCategoryList;
