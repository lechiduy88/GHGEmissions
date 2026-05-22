import React from 'react';
import { Row, Col, Form, InputNumber } from 'antd';
import { useTranslation } from 'react-i18next';

export const RefrigerantForm: React.FC = () => {
  const { t } = useTranslation();

  return (
    <div style={{ marginTop: 16 }}>
      <div style={{ marginBottom: 16, fontWeight: 500 }}>{t('activities.modal.refrigerant.title')}</div>
      
      {/* R22 */}
      <Row gutter={16}>
        <Col span={12}>
          <Form.Item
            name="r22"
            label="R22"
            tooltip={t('activities.modal.refrigerant.gwpFactor', { factor: '1960' })}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder={t('activities.modal.quantityPlaceholder')}
              min={0}
              step={0.01}
            />
          </Form.Item>
        </Col>
        <Col span={12}>
          <Form.Item
            name="r410a"
            label="R410A"
            tooltip={t('activities.modal.refrigerant.gwpFactor', { factor: '2256' })}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder={t('activities.modal.quantityPlaceholder')}
              min={0}
              step={0.01}
            />
          </Form.Item>
        </Col>
      </Row>
      
      {/* R32 and R407C */}
      <Row gutter={16}>
        <Col span={12}>
          <Form.Item
            name="r32"
            label="R32"
            tooltip={t('activities.modal.refrigerant.gwpFactor', { factor: '771' })}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder={t('activities.modal.quantityPlaceholder')}
              min={0}
              step={0.01}
            />
          </Form.Item>
        </Col>
        <Col span={12}>
          <Form.Item
            name="r407c"
            label="R407C"
            tooltip={t('activities.modal.refrigerant.gwpFactor', { factor: '1907.93' })}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder={t('activities.modal.quantityPlaceholder')}
              min={0}
              step={0.01}
            />
          </Form.Item>
        </Col>
      </Row>
      
      {/* R134a */}
      <Row gutter={16}>
        <Col span={12}>
          <Form.Item
            name="r134a"
            label="R134a"
            tooltip={t('activities.modal.refrigerant.gwpFactor', { factor: '1530' })}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder={t('activities.modal.quantityPlaceholder')}
              min={0}
              step={0.01}
            />
          </Form.Item>
        </Col>
      </Row>
    </div>
  );
};
