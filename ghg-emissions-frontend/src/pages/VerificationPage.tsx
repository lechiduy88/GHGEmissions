import React from 'react';
import { Card } from 'antd';
import { useTranslation } from 'react-i18next';

const VerificationPage: React.FC = () => {
  const { t } = useTranslation();
  
  return (
    <div style={{ padding: '24px' }}>
      <Card title={t('verification.title')}>
        <p>{t('verification.comingSoon')}</p>
      </Card>
    </div>
  );
};

export default VerificationPage;
