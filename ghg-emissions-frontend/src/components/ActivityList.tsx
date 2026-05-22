import React from 'react';
import { Table, Space, Typography, Button, Tooltip } from 'antd';
import { EditOutlined, DeleteOutlined, EnvironmentOutlined, FileTextOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { Activity } from '../types/Activity';
import dayjs from 'dayjs';
import utc from 'dayjs/plugin/utc';
import timezone from 'dayjs/plugin/timezone';
import { useTranslation } from 'react-i18next';

const { Text } = Typography;

// Configure dayjs with timezone support
dayjs.extend(utc);
dayjs.extend(timezone);



interface ActivityListProps {
  activities: Activity[];
  loading?: boolean;
  onEdit?: (activity: Activity) => void;
  onDelete?: (activityId: number) => void;
  onExport?: (activity: Activity) => void;
  readOnly?: boolean;
}

const ActivityList: React.FC<ActivityListProps> = ({
  activities,
  loading = false,
  onEdit,
  onDelete,
  onExport,
  readOnly = false,
}) => {
  const { t } = useTranslation();
  
  // Check if activity is from ERP based on category name
  const isERPActivity = (activity: Activity): boolean => {
    const erpCategoryNames = [
      '[GHG-1-03] LPG',
      '[GHG-1-03] Sấy sơn, Lò nung nhôm (LPG)',
      '[GHG-1-04] C2H2',
      '[GHG-1-04] Hàn C2H2 (Acetylen)',
      '[GHG-1-06] Xe tải (Diesel)',
      '[GHG-1-07] Xe nâng (Diesel)',
      '[GHG-1-08A] Khí CO2',
      '[GHG-1-08A] Hàn CO2',
      '[GHG-1-16A] Thép nguyên liệu',
      '[GHG-1-16A] Thép NVL',
      '[GHG-1-16B] Thép khác',
      '[GHG-1-17] Nhôm',
      '[GHG-1-18] Nhựa PVC',
      '[GHG-1-18A.1] Nhựa PVC nguyên liệu',
      '[GHG-1-18A3] Nhựa PE',
      '[GHG-1-19] Phân bón',
      '[GHG-1-20A] Sơn nước',
      '[GHG-1-20B] Sơn bột',
      '[GHG-1-21] Axit H2SO4',
    ];
    
    return erpCategoryNames.some(erpName => 
      activity.categoryName.startsWith(erpName) || 
      activity.categoryName.includes(erpName)
    );
  };

  const formatNumber = (num: number | undefined): string => {
    if (num === undefined || num === null) return '—';
    return new Intl.NumberFormat('vi-VN', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(num);
  };

  // Check if there are any ERP activities
  const hasERPActivities = activities.some(activity => isERPActivity(activity));

  const columns: ColumnsType<Activity> = [
    {
      title: t('activities.location'),
      dataIndex: 'locationName',
      key: 'locationName',
      width: 120,
      ellipsis: true,
      render: (text: string | undefined) => (
        text ? (
          <Space>
            <EnvironmentOutlined style={{ color: '#1976D2' }} />
            <Text>{text}</Text>
          </Space>
        ) : (
          <Text type="secondary">—</Text>
        )
      ),
    },
    {
      title: t('dashboard.month'),
      dataIndex: 'month',
      key: 'month',
      width: 105,
      align: 'center',
      sorter: (a, b) => a.month - b.month,
    },
    {
      title: t('activities.category'),
      dataIndex: 'sourceName',
      key: 'sourceName',
      ellipsis: true,
      render: (text: string) => <Text strong>{text}</Text>,
    },
    {
      title: t('activities.quantity'),
      dataIndex: 'quantity',
      key: 'quantity',
      width: 140,
      align: 'right',
      render: (value: number, record: Activity) => {
        const formattedValue = formatNumber(value);
        const unit = record.unit || '';
        return (
          <span>
            {formattedValue} {unit && <span style={{ color: '#999', marginLeft: 4 }}>{unit}</span>}
          </span>
        );
      },
    },
    {
      title: t('activities.fuelType'),
      dataIndex: 'fuelName',
      key: 'fuelName',
      width: 140,
      ellipsis: true,
    },
    {
      title: t('activities.emissions'),
      dataIndex: 'CO2e',
      key: 'CO2e',
      width: 120,
      align: 'right',
      render: (value: number | undefined) => (
        <Text strong style={{ color: value ? '#1976D2' : undefined }}>
          {formatNumber(value)}
        </Text>
      ),
      sorter: (a, b) => (a.CO2e || 0) - (b.CO2e || 0),
    },
    {
      title: t('activities.updatedAt'),
      dataIndex: 'createdAt',
      key: 'createdAt',
      width: 150,
      align: 'center',
      render: (value: string | undefined) => {
        if (!value) return <Text type="secondary">—</Text>;
        // Convert UTC to GMT+7 (Asia/Bangkok timezone)
        return <Text>{dayjs.utc(value).tz('Asia/Bangkok').format('DD/MM/YYYY HH:mm')}</Text>;
      },
      sorter: (a, b) => {
        if (!a.createdAt && !b.createdAt) return 0;
        if (!a.createdAt) return 1;
        if (!b.createdAt) return -1;
        return new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime();
      },
    },
  ];

  // Only add "Chi tiết" column if there are ERP activities
  if (hasERPActivities) {
    columns.push({
      title: t('activities.details'), // Changed from exportExcel to details
      key: 'export',
      width: 80, // Reduced width since only icon
      align: 'center',
      fixed: 'right',
      render: (_, record: Activity) => {
        // Only show for ERP activities
        if (!isERPActivity(record)) {
          return <Text type="secondary">—</Text>;
        }
        
        // Check if this category supports export
        // Backend has export APIs for these categories:
        // 3=LPG, 6=Diesel Xe tải, 7=C2H2, 8=CO2, 5=Diesel Xe nâng
        // 16=Thép NVL, 17=Thép khác, 18=Nhôm, 19=Nhựa PVC, 20=Nhựa PE, 21=Phân bón, 22=Sơn nước, 23=Sơn bột, 24=Axit H2SO4
        const supportedExportIds = [3, 5, 6, 7, 8, 16, 17, 18, 19, 20, 21, 22, 23, 24];
        if (!supportedExportIds.includes(record.categoryId)) {
          return <Text type="secondary">—</Text>;
        }
        
        return (
          <Tooltip title={t('activities.exportDetail')}>
            <Button
              type="primary"
              size="small"
              icon={<FileTextOutlined />}
              onClick={() => onExport && onExport(record)}
            />
          </Tooltip>
        );
      },
    });
  }

  // Only add "Thao Tác" column if edit/delete handlers exist
  if (!readOnly && (onEdit || onDelete)) {
    columns.push({
      title: t('activities.actions'),
      key: 'actions',
      width: 150,
      align: 'center',
      fixed: 'right',
      render: (_, record: Activity) => {
        const isERP = isERPActivity(record);
        // File download disabled - files are not saved to disk
        
        // Don't show edit/delete buttons for ERP activities
        if (isERP) {
          return <Text type="secondary">—</Text>;
        }
        
        return (
          <Space>
            {onEdit && (
              <Tooltip title={t('common.edit')}>
                <Button
                  type="link"
                  icon={<EditOutlined />}
                  onClick={() => onEdit(record)}
                />
              </Tooltip>
            )}
            {onDelete && (
              <Tooltip title={t('common.delete')}>
                <Button
                  type="link"
                  danger
                  icon={<DeleteOutlined />}
                  onClick={() => onDelete(record.activityId)}
                />
              </Tooltip>
            )}
            {/* File download removed - files are processed in memory only */}
          </Space>
        );
      },
    });
  }

  return (
    <Table
      columns={columns}
      dataSource={activities}
      rowKey="activityId"
      loading={loading}
      scroll={{ x: 1150 }}
      pagination={{
        pageSize: 20,
        showSizeChanger: true,
        showTotal: (total) => t('activities.totalActivitiesCount', { total }),
      }}
    />
  );
};

export default ActivityList;
