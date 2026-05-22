import React from 'react';
import { Row, Col, Form, InputNumber } from 'antd';
import { useTranslation } from 'react-i18next';

export const FireExtinguisherForm: React.FC = () => {
  const { t } = useTranslation();

  return (
    <div style={{ marginTop: 16 }}>
      <div style={{ marginBottom: 16, fontWeight: 500 }}>{t('activities.modal.fireExtinguisher.title')}</div>
      
      {/* Bình 3kg */}
      <div style={{ marginBottom: 16, padding: 12, border: '1px solid #d9d9d9', borderRadius: 4 }}>
        <div style={{ marginBottom: 8, fontWeight: 500 }}>{t('activities.modal.fireExtinguisher.cylinder3kg')}</div>
        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name={['cylinder3kg', 'total']}
              label={t('activities.modal.fireExtinguisher.total')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name={['cylinder3kg', 'used']}
              label={t('activities.modal.fireExtinguisher.used')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
        </Row>
      </div>
      
      {/* Bình 24kg */}
      <div style={{ marginBottom: 16, padding: 12, border: '1px solid #d9d9d9', borderRadius: 4 }}>
        <div style={{ marginBottom: 8, fontWeight: 500 }}>{t('activities.modal.fireExtinguisher.cylinder24kg')}</div>
        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name={['cylinder24kg', 'total']}
              label={t('activities.modal.fireExtinguisher.total')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name={['cylinder24kg', 'used']}
              label={t('activities.modal.fireExtinguisher.used')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
        </Row>
      </div>
      
      {/* Bình 45kg */}
      <div style={{ marginBottom: 16, padding: 12, border: '1px solid #d9d9d9', borderRadius: 4 }}>
        <div style={{ marginBottom: 8, fontWeight: 500 }}>{t('activities.modal.fireExtinguisher.cylinder45kg')}</div>
        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name={['cylinder45kg', 'total']}
              label={t('activities.modal.fireExtinguisher.total')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name={['cylinder45kg', 'used']}
              label={t('activities.modal.fireExtinguisher.used')}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="0"
                min={0}
                step={1}
              />
            </Form.Item>
          </Col>
        </Row>
      </div>
    </div>
  );
};
