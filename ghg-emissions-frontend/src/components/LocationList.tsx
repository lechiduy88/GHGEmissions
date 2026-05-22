import React from 'react';
import { Table, Space, Typography, Button, Tooltip } from 'antd';
import { EditOutlined, DeleteOutlined, EnvironmentOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { Location } from '../types/Location';

const { Text } = Typography;

interface LocationListProps {
  locations: Location[];
  loading?: boolean;
  onEdit?: (location: Location) => void;
  onDelete?: (locationId: number) => void;
  readOnly?: boolean;
}

const LocationList: React.FC<LocationListProps> = ({
  locations,
  loading = false,
  onEdit,
  onDelete,
  readOnly = false,
}) => {
  const columns: ColumnsType<Location> = [
    {
      title: 'Mã Địa Điểm',
      dataIndex: 'locationCode',
      key: 'locationCode',
      width: 120,
      render: (text: string) => <Text strong>{text}</Text>,
      sorter: (a, b) => a.locationCode.localeCompare(b.locationCode),
    },
    {
      title: 'Tên Địa Điểm',
      dataIndex: 'locationName',
      key: 'locationName',
      render: (text: string) => (
        <Space>
          <EnvironmentOutlined style={{ color: '#1976D2' }} />
          <Text>{text}</Text>
        </Space>
      ),
      sorter: (a, b) => a.locationName.localeCompare(b.locationName),
    },
    {
      title: 'Mô Tả',
      dataIndex: 'description',
      key: 'description',
      render: (text: string) => (
        <Text type="secondary">{text || '—'}</Text>
      ),
    },
    {
      title: 'Địa Chỉ',
      dataIndex: 'address',
      key: 'address',
      render: (text: string) => (
        <Text type="secondary">{text || '—'}</Text>
      ),
    },
    {
      title: 'Thứ Tự',
      dataIndex: 'displayOrder',
      key: 'displayOrder',
      width: 100,
      align: 'center',
      sorter: (a, b) => a.displayOrder - b.displayOrder,
    },
  ];

  if (!readOnly && (onEdit || onDelete)) {
    columns.push({
      title: 'Thao Tác',
      key: 'actions',
      width: 120,
      align: 'center',
      render: (_, record: Location) => (
        <Space>
          {onEdit && (
            <Tooltip title="Chỉnh sửa">
              <Button
                type="link"
                icon={<EditOutlined />}
                onClick={() => onEdit(record)}
              />
            </Tooltip>
          )}
          {onDelete && (
            <Tooltip title="Xóa">
              <Button
                type="link"
                danger
                icon={<DeleteOutlined />}
                onClick={() => onDelete(record.locationId)}
              />
            </Tooltip>
          )}
        </Space>
      ),
    });
  }

  return (
    <Table
      columns={columns}
      dataSource={locations}
      rowKey="locationId"
      loading={loading}
      pagination={{
        pageSize: 10,
        showSizeChanger: true,
        showTotal: (total) => `Tổng ${total} địa điểm`,
      }}
    />
  );
};

export default LocationList;
