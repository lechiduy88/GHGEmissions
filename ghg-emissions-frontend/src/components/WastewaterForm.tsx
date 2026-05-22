import React from 'react';
import { Row, Col, Form, InputNumber } from 'antd';
import { useTranslation } from 'react-i18next';

export const WastewaterForm: React.FC = () => {
  const { t } = useTranslation();

  return (
    <>
      <Row gutter={16}>
        <Col span={12}>
          <Form.Item
            name="nonKTX"
            label={t('activities.modal.wastewater.nonKTX')}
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
            name="ktx"
            label={t('activities.modal.wastewater.ktx')}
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
      <Row gutter={16}>
        <Col span={12}>
          <Form.Item
            name="workingDays"
            label={t('activities.modal.wastewater.workingDays')}
            tooltip={t('activities.modal.wastewater.workingDaysTooltip')}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder="22"
              min={0}
              max={31}
              step={1}
            />
          </Form.Item>
        </Col>
        <Col span={12}>
          <Form.Item
            name="ktxDays"
            label={t('activities.modal.wastewater.ktxDays')}
            tooltip={t('activities.modal.wastewater.ktxDaysTooltip')}
          >
            <InputNumber
              style={{ width: '100%' }}
              placeholder="31"
              min={0}
              max={31}
              step={1}
            />
          </Form.Item>
        </Col>
      </Row>
    </>
  );
};
