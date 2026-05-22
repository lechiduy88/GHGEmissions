import React from 'react';
import { Card, Tag, Space, Button, Tooltip } from 'antd';
import { FundViewOutlined, LockOutlined, PlusOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import type { Activity } from '../types/Activity';
import type { EmissionCategory } from '../types/EmissionCategory';

interface CategoryRowProps {
  category: EmissionCategory;
  categoryActivities: Activity[];
  categoryTotal: number;
  isERP: boolean;
  totalQuantity: number;
  unit: string;
  translateCategoryName: (name: string) => string;
  formatQuantityWithUnit: (quantity: number, unit?: string) => string;
  onViewActivities: (category: EmissionCategory, activities: Activity[]) => void;
  onAddActivity: (category: EmissionCategory) => void;
}

/**
 * CategoryRow — Displays a single emission category within a Scope card.
 */
export const CategoryRow: React.FC<CategoryRowProps> = ({
  category,
  categoryActivities,
  categoryTotal,
  isERP,
  totalQuantity,
  unit,
  translateCategoryName,
  formatQuantityWithUnit,
  onViewActivities,
  onAddActivity,
}) => {
  const { t } = useTranslation();

  return (
    <Card
      key={category.categoryId}
      size="small"
      style={{
        background: isERP ? '#fff7e6' : '#fafafa',
        borderRadius: 8,
        border: isERP ? '1px solid #ffd591' : '1px solid #f0f0f0',
      }}
      styles={{ body: { padding: '12px 16px' } }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
          <Button
            type="text"
            icon={<FundViewOutlined style={{ fontSize: 18, color: '#1976D2' }} />}
            size="small"
            onClick={() => onViewActivities(category, categoryActivities)}
            style={{ padding: '4px 8px', height: 'auto' }}
          />
          <span style={{ fontWeight: 500, fontSize: 15 }}>
            {translateCategoryName(category.categoryName)}
          </span>
          {isERP && (
            <Tag color="orange" icon={<LockOutlined />} style={{ margin: 0 }}>ERP</Tag>
          )}
        </div>
        <Space size={8}>
          {!isERP && (
            <Tooltip title={t('activities.inputData')}>
              <Button
                type="primary"
                size="small"
                icon={<PlusOutlined />}
                onClick={() => onAddActivity(category)}
                style={{ borderRadius: 4 }}
              />
            </Tooltip>
          )}
          <Tooltip title={t('activities.quantity')}>
            <Tag color="green" style={{ margin: 0, borderRadius: 4, fontSize: 12, fontWeight: 600, cursor: 'help' }}>
              {formatQuantityWithUnit(totalQuantity, unit)}
            </Tag>
          </Tooltip>
          <Tag color="red" style={{ margin: 0, borderRadius: 4, fontSize: 12, fontWeight: 600 }}>
            {categoryTotal.toLocaleString('vi-VN', { maximumFractionDigits: 2 })} tCO₂e
          </Tag>
        </Space>
      </div>
    </Card>
  );
};
