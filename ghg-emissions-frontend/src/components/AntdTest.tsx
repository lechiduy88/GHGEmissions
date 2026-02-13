import React from 'react';
import { Button, Card, Space } from 'antd';

/**
 * Test component to verify Ant Design is properly configured
 */
const AntdTest: React.FC = () => {
  return (
    <Card title="Ant Design Test" style={{ margin: '20px' }}>
      <Space>
        <Button type="primary">Primary Button</Button>
        <Button>Default Button</Button>
        <Button type="dashed">Dashed Button</Button>
      </Space>
    </Card>
  );
};

export default AntdTest;
