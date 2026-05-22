import React, { useState } from 'react';
import { Modal, Form, Input, Button, message } from 'antd';
import { UserOutlined, LockOutlined } from '@ant-design/icons';
import { useAuth } from '../contexts/AuthContext';

interface LoginModalProps {
  open: boolean;
  onSuccess?: () => void;
  onClose?: () => void;
  requiredRole?: string;
  onCancel?: () => void;
}

const LoginModal: React.FC<LoginModalProps> = ({ open, onSuccess, onClose, requiredRole, onCancel }) => {
  const [form] = Form.useForm();
  const [loading, setLoading] = useState(false);
  const { login } = useAuth();

  const handleLogin = async (values: { username: string; password: string }) => {
    setLoading(true);
    try {
      await login(values.username, values.password);
      message.success('Đăng nhập thành công');
      form.resetFields();
      setLoading(false);
      
      // Wait a bit for auth context to update, then call callbacks
      setTimeout(() => {
        if (onSuccess) onSuccess();
        if (onClose) onClose();
      }, 100);
    } catch (error: any) {
      message.error(error.response?.data?.message || 'Đăng nhập thất bại');
      setLoading(false);
    }
  };

  const handleCancel = () => {
    form.resetFields();
    if (onCancel) {
      onCancel();
    }
    if (onClose) {
      onClose();
    }
  };

  return (
    <Modal
      title="Đăng nhập"
      open={open}
      onCancel={handleCancel}
      footer={null}
      width={400}
      closable={true}
      zIndex={2000}
      centered
    >
      <Form
        form={form}
        name="login"
        onFinish={handleLogin}
        autoComplete="off"
        layout="vertical"
      >
        {requiredRole && (
          <div style={{ marginBottom: 16, padding: 12, background: '#fff7e6', border: '1px solid #ffd591', borderRadius: 4 }}>
            <p style={{ margin: 0, color: '#d46b08' }}>
              Trang này yêu cầu quyền: <strong>{requiredRole}</strong>
            </p>
          </div>
        )}
        
        <Form.Item
          name="username"
          rules={[{ required: true, message: 'Vui lòng nhập tên đăng nhập!' }]}
        >
          <Input
            prefix={<UserOutlined />}
            placeholder="Tên đăng nhập"
            size="large"
          />
        </Form.Item>

        <Form.Item
          name="password"
          rules={[{ required: true, message: 'Vui lòng nhập mật khẩu!' }]}
        >
          <Input.Password
            prefix={<LockOutlined />}
            placeholder="Mật khẩu"
            size="large"
          />
        </Form.Item>

        <Form.Item>
          <Button
            type="primary"
            htmlType="submit"
            loading={loading}
            block
            size="large"
          >
            Đăng nhập
          </Button>
        </Form.Item>
      </Form>
    </Modal>
  );
};

export default LoginModal;
