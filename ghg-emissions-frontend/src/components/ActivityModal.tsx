import React from 'react';
import { Modal, Form, Select, InputNumber, Alert } from 'antd';
import { useTranslation } from 'react-i18next';
import { useActivityForm } from '../hooks/useActivityForm';
import { WastewaterForm } from './WastewaterForm';
import { FireExtinguisherForm } from './FireExtinguisherForm';
import { RefrigerantForm } from './RefrigerantForm';
import { ExcelImportSection } from './ExcelImportSection';
import type { Activity } from '../types/Activity';
import type { DataSource } from '../types';

interface ActivityModalProps {
  open: boolean;
  onClose: () => void;
  scopeId?: number;
  activity?: Activity;
  defaultYear?: number;
  defaultLocation?: number | string;
  isERPCategory?: boolean;
  onActivityUpdated?: (updatedActivity: Activity) => void;
}

const ActivityModal: React.FC<ActivityModalProps> = ({ 
  open, 
  onClose, 
  scopeId, 
  activity,
  defaultYear,
  defaultLocation,
  isERPCategory = false,
  onActivityUpdated
}) => {
  const { t } = useTranslation();
  const {
    form,
    dataSources,
    filteredCategories,
    isExcelImport,
    selectedFuelUnit,
    isPending,
    isWastewater,
    isFireExtinguisher,
    isRefrigerant,
    supportsExcelImport,
    handleSubmit,
    handleExcelUpload,
    translateCategoryName,
  } = useActivityForm({
    open,
    onClose,
    scopeId,
    activity,
    defaultYear,
    defaultLocation,
    onActivityUpdated,
  });

  return (
    <Modal
      title={
        <div>
          <div style={{ fontSize: 18, fontWeight: 600 }}>
            {activity ? t('activities.modal.editTitle') : t('activities.modal.addTitle')}
          </div>
          {scopeId && !activity && filteredCategories.length > 0 && (
            <div style={{ 
              fontSize: 14, 
              fontWeight: 400, 
              color: '#666',
              marginTop: 4,
            }}>
              {t('activities.modal.category')}: {translateCategoryName(filteredCategories[0]?.categoryName)}
            </div>
          )}
        </div>
      }
      open={open}
      onOk={handleSubmit}
      onCancel={() => {
        onClose();
        form.resetFields();
      }}
      confirmLoading={isPending}
      width={600}
      okText={t('activities.modal.save')}
      cancelText={t('activities.modal.cancel')}
      zIndex={1050}
      centered
    >
      {isERPCategory && (
        <Alert
          message={t('activities.modal.erpWarningTitle')}
          description={t('activities.modal.erpWarningDesc')}
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
        />
      )}

      <Form
        form={form}
        layout="vertical"
        initialValues={{
          dataSourceId: 2,
          month: 1,
        }}
      >
        <Form.Item
          name="dataSourceId"
          label={t('activities.modal.dataSource')}
          rules={[{ required: true, message: t('activities.modal.selectDataSource') }]}
        >
          <Select placeholder={t('activities.modal.dataSourcePlaceholder')}>
            {dataSources.map((ds: DataSource) => (
              <Select.Option key={ds.dataSourceId} value={ds.dataSourceId}>
                {ds.sourceName}
              </Select.Option>
            ))}
          </Select>
        </Form.Item>

        <Form.Item
          name="month"
          label={t('activities.modal.month')}
          rules={[{ required: true, message: t('activities.modal.selectMonth') }]}
        >
          <Select placeholder={t('activities.modal.selectMonth')}>
            {Array.from({ length: 12 }, (_, i) => i + 1).map(month => (
              <Select.Option key={month} value={month}>
                {t('activities.modal.monthLabel')} {month}
              </Select.Option>
            ))}
          </Select>
        </Form.Item>

        {isWastewater ? (
          <WastewaterForm />
        ) : isFireExtinguisher ? (
          <FireExtinguisherForm />
        ) : isRefrigerant ? (
          <RefrigerantForm />
        ) : (
          <>
            {supportsExcelImport && !activity && (
              <ExcelImportSection
                onExcelUpload={handleExcelUpload}
                importText={t('activities.modal.importExcel')}
              />
            )}
            
            <Form.Item
              name="quantity"
              label={`${t('activities.modal.quantity')}${selectedFuelUnit ? ` (${selectedFuelUnit})` : ''}`}
              rules={[{ required: !isExcelImport, message: t('activities.modal.enterQuantity') }]}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder={t('activities.modal.quantityPlaceholder')}
                min={0}
                step={0.01}
                disabled={isExcelImport}
              />
            </Form.Item>
          </>
        )}

        <Form.Item name="fuelId" hidden>
          <InputNumber />
        </Form.Item>
      </Form>
    </Modal>
  );
};

export default ActivityModal;
