import React from 'react';
import { Card, Row, Col } from 'antd';

const ScopesPage: React.FC = () => {
  return (
    <div style={{ padding: '24px' }}>
      <h1>Quản lý Phạm vi</h1>
      <Row gutter={[16, 16]}>
        <Col span={8}>
          <Card title="Phạm vi 1" hoverable>
            <h3>Phát thải trực tiếp</h3>
            <ul>
              <li>Đốt cháy cố định</li>
              <li>Đốt cháy di động</li>
              <li>Phát thải rò rỉ</li>
            </ul>
          </Card>
        </Col>
        <Col span={8}>
          <Card title="Phạm vi 2" hoverable>
            <h3>Phát thải gián tiếp từ năng lượng</h3>
            <ul>
              <li>Điện</li>
              <li>Hơi</li>
              <li>Nhiệt</li>
            </ul>
          </Card>
        </Col>
        <Col span={8}>
          <Card title="Phạm vi 3" hoverable>
            <h3>Phát thải gián tiếp khác</h3>
            <ul>
              <li>Dịch vụ vận tải</li>
              <li>Sử dụng sản phẩm bên ngoài</li>
              <li>Sử dụng sản phẩm của tổ chức</li>
              <li>Các nguồn khác</li>
            </ul>
          </Card>
        </Col>
      </Row>
    </div>
  );
};

export default ScopesPage;
