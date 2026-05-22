import React, { useState, useEffect } from 'react';
import {
  Table,
  Button,
  Space,
  Modal,
  Form,
  Input,
  Select,
  message,
  Popconfirm,
  Tag,
  Card,
  Switch,
  Tooltip,
} from 'antd';
import {
  PlusOutlined,
  EditOutlined,
  DeleteOutlined,
  UserOutlined,
  LockOutlined,
  CheckCircleOutlined,
  StopOutlined,
} from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { userService, type User, type CreateUserRequest, type UpdateUserRequest } from '../services/userService';
import type { ColumnsType } from 'antd/es/table';
import { useAuth } from '../contexts/AuthContext';
import LoginModal from '../components/LoginModal';

const UsersPage: React.FC = () => {
  const { t } = useTranslation();
  const { user } = useAuth();
  const [showLoginModal, setShowLoginModal] = useState(false);
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isPasswordModalOpen, setIsPasswordModalOpen] = useState(false);
  const [selectedUser, setSelectedUser] = useState<User | null>(null);
  const [createForm] = Form.useForm();
  const [editForm] = Form.useForm();
  const [passwordForm] = Form.useForm();
  const queryClient = useQueryClient();

  // Check if user is admin (case-insensitive)
  const isAdmin = user?.role?.toLowerCase() === 'admin';

  // Update login modal visibility when user changes
  useEffect(() => {
    if (isAdmin) {
      setShowLoginModal(false);
    }
  }, [isAdmin]);

  const handleLoginSuccess = () => {
    setShowLoginModal(false);
    // Force re-fetch users after login
    queryClient.invalidateQueries({ queryKey: ['users'] });
    
    // Check if user is admin after login
    setTimeout(() => {
      if (!isAdmin) {
        message.warning(t('users.noPermission'));
      }
    }, 500);
  };

  // Only fetch users if user is admin
  const { data: users, isLoading } = useQuery({
    queryKey: ['users'],
    queryFn: userService.getAll,
    enabled: isAdmin,
  });

  // Create user mutation
  const createMutation = useMutation({
    mutationFn: (data: CreateUserRequest) => userService.create(data),
    onSuccess: () => {
      message.success(t('users.createSuccess'));
      queryClient.invalidateQueries({ queryKey: ['users'] });
      setIsCreateModalOpen(false);
      createForm.resetFields();
    },
    onError: (error: any) => {
      message.error(error.response?.data?.message || t('common.error'));
    },
  });

  // Update user mutation
  const updateMutation = useMutation({
    mutationFn: ({ id, data }: { id: number; data: UpdateUserRequest }) =>
      userService.update(id, data),
    onSuccess: () => {
      message.success(t('users.updateSuccess'));
      queryClient.invalidateQueries({ queryKey: ['users'] });
      setIsEditModalOpen(false);
      setSelectedUser(null);
    },
    onError: (error: any) => {
      message.error(error.response?.data?.message || t('common.error'));
    },
  });

  // Change password mutation
  const changePasswordMutation = useMutation({
    mutationFn: ({ id, newPassword }: { id: number; newPassword: string }) =>
      userService.changePassword(id, { newPassword }),
    onSuccess: () => {
      message.success(t('users.changePasswordSuccess'));
      setIsPasswordModalOpen(false);
      setSelectedUser(null);
      passwordForm.resetFields();
    },
    onError: (error: any) => {
      message.error(error.response?.data?.message || t('common.error'));
    },
  });

  // Toggle status mutation
  const toggleStatusMutation = useMutation({
    mutationFn: (id: number) => userService.toggleStatus(id),
    onSuccess: (data) => {
      message.success(data.message);
      queryClient.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (error: any) => {
      message.error(error.response?.data?.message || t('common.error'));
    },
  });

  // Delete user mutation
  const deleteMutation = useMutation({
    mutationFn: (id: number) => userService.delete(id),
    onSuccess: () => {
      message.success(t('users.deleteSuccess'));
      queryClient.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (error: any) => {
      message.error(error.response?.data?.message || t('common.error'));
    },
  });

  const handleCreate = async () => {
    try {
      const values = await createForm.validateFields();
      createMutation.mutate(values);
    } catch (error) {
      // Validation error
    }
  };

  const handleEdit = (user: User) => {
    setSelectedUser(user);
    editForm.setFieldsValue({
      role: user.role,
    });
    setIsEditModalOpen(true);
  };

  const handleUpdate = async () => {
    if (!selectedUser) return;
    try {
      const values = await editForm.validateFields();
      updateMutation.mutate({ id: selectedUser.userId, data: values });
    } catch (error) {
      // Validation error
    }
  };

  const handleChangePassword = (user: User) => {
    setSelectedUser(user);
    passwordForm.resetFields();
    setIsPasswordModalOpen(true);
  };

  const handlePasswordSubmit = async () => {
    if (!selectedUser) return;
    try {
      const values = await passwordForm.validateFields();
      changePasswordMutation.mutate({
        id: selectedUser.userId,
        newPassword: values.newPassword,
      });
    } catch (error) {
      // Validation error
    }
  };

  const handleToggleStatus = (user: User) => {
    toggleStatusMutation.mutate(user.userId);
  };

  const handleDelete = (user: User) => {
    deleteMutation.mutate(user.userId);
  };

  const getRoleColor = (role: string) => {
    switch (role) {
      case 'Admin':
        return 'red';
      case 'Người nhập liệu':
        return 'blue';
      default:
        return 'default';
    }
  };

  const getRoleText = (role: string) => {
    switch (role) {
      case 'Admin':
        return 'Quản trị viên';
      case 'Người nhập liệu':
        return 'Người nhập liệu';
      default:
        return role;
    }
  };

  const columns: ColumnsType<User> = [
    {
      title: t('users.username'),
      dataIndex: 'userName',
      key: 'userName',
      render: (text) => (
        <Space>
          <UserOutlined />
          <strong>{text}</strong>
        </Space>
      ),
    },
    {
      title: t('users.role'),
      dataIndex: 'role',
      key: 'role',
      width: 150,
      render: (role) => (
        <Tag color={getRoleColor(role)}>{getRoleText(role)}</Tag>
      ),
    },
    {
      title: t('users.status'),
      dataIndex: 'isActive',
      key: 'isActive',
      width: 120,
      render: (isActive, record) => (
        <Tooltip title={isActive ? 'Nhấn để vô hiệu hóa' : 'Nhấn để kích hoạt'}>
          <Switch
            checked={isActive}
            onChange={() => handleToggleStatus(record)}
            checkedChildren={<CheckCircleOutlined />}
            unCheckedChildren={<StopOutlined />}
            loading={toggleStatusMutation.isPending}
          />
        </Tooltip>
      ),
    },
    {
      title: t('users.actions'),
      key: 'action',
      width: 180,
      fixed: 'right',
      render: (_, record) => (
        <Space size="small">
          <Tooltip title={t('common.edit')}>
            <Button
              type="link"
              icon={<EditOutlined />}
              onClick={() => handleEdit(record)}
            >
              {t('common.edit')}
            </Button>
          </Tooltip>
          <Tooltip title={t('users.changePassword')}>
            <Button
              type="link"
              icon={<LockOutlined />}
              onClick={() => handleChangePassword(record)}
            >
              Đổi MK
            </Button>
          </Tooltip>
          <Popconfirm
            title={t('users.deleteUser')}
            description={`Bạn có chắc chắn muốn xóa người dùng "${record.userName}"?`}
            onConfirm={() => handleDelete(record)}
            okText={t('common.delete')}
            cancelText={t('common.cancel')}
            okButtonProps={{ danger: true }}
          >
            <Button type="link" danger icon={<DeleteOutlined />}>
              {t('common.delete')}
            </Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div style={{ padding: '24px' }}>
      <LoginModal
        open={showLoginModal}
        onSuccess={handleLoginSuccess}
        requiredRole="Admin"
      />
      
      <Card
        title={
          <Space>
            <UserOutlined />
            <span>{t('users.title')}</span>
          </Space>
        }
        extra={
          isAdmin ? (
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => setIsCreateModalOpen(true)}
            >
              {t('users.addUser')}
            </Button>
          ) : null
        }
      >
        {isAdmin ? (
          <Table
            columns={columns}
            dataSource={users}
            rowKey="userId"
            loading={isLoading}
            pagination={{
              pageSize: 10,
              showSizeChanger: true,
              showTotal: (total) => `${t('common.all')} ${total} ${t('users.title').toLowerCase()}`,
            }}
          />
        ) : (
          <div style={{ textAlign: 'center', padding: '40px' }}>
            <LockOutlined style={{ fontSize: 48, color: '#d9d9d9', marginBottom: 16 }} />
            {user ? (
              <>
                <p style={{ color: '#999' }}>
                  Bạn đã đăng nhập với tài khoản: <strong>{user.username}</strong>
                </p>
                <p style={{ color: '#ff4d4f', marginTop: 8 }}>
                  {t('users.noPermission')}
                </p>
              </>
            ) : (
              <>
                <p style={{ color: '#999' }}>{t('users.loginRequired')}</p>
                <Button type="primary" onClick={() => setShowLoginModal(true)}>
                  {t('auth.login')}
                </Button>
              </>
            )}
          </div>
        )}
      </Card>

      {/* Create User Modal */}
      <Modal
        title={t('users.addUser')}
        open={isCreateModalOpen}
        onOk={handleCreate}
        onCancel={() => {
          setIsCreateModalOpen(false);
          createForm.resetFields();
        }}
        confirmLoading={createMutation.isPending}
        width={500}
        okText={t('common.add')}
        cancelText={t('common.cancel')}
      >
        <Form form={createForm} layout="vertical" style={{ marginTop: 24 }}>
          <Form.Item
            name="userName"
            label={t('users.username')}
            rules={[
              { required: true, message: t('auth.usernameRequired') },
              { min: 3, message: t('auth.usernameMinLength') },
              {
                pattern: /^[a-zA-Z0-9_]+$/,
                message: 'Tên đăng nhập chỉ được chứa chữ cái, số và dấu gạch dưới',
              },
            ]}
          >
            <Input prefix={<UserOutlined />} placeholder={t('auth.usernamePlaceholder')} />
          </Form.Item>

          <Form.Item
            name="password"
            label={t('users.password')}
            rules={[
              { required: true, message: t('auth.passwordRequired') },
              { min: 6, message: t('auth.passwordMinLength') },
            ]}
          >
            <Input.Password prefix={<LockOutlined />} placeholder={t('auth.passwordPlaceholder')} />
          </Form.Item>

          <Form.Item
            name="role"
            label={t('users.role')}
            initialValue="Người nhập liệu"
            rules={[{ required: true, message: 'Vui lòng chọn vai trò' }]}
          >
            <Select>
              <Select.Option value="Admin">Quản trị viên</Select.Option>
              <Select.Option value="Người nhập liệu">Người nhập liệu</Select.Option>
            </Select>
          </Form.Item>
        </Form>
      </Modal>

      {/* Edit User Modal */}
      <Modal
        title={`${t('users.editUser')}: ${selectedUser?.userName}`}
        open={isEditModalOpen}
        onOk={handleUpdate}
        onCancel={() => {
          setIsEditModalOpen(false);
          setSelectedUser(null);
        }}
        confirmLoading={updateMutation.isPending}
        width={500}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
      >
        <Form form={editForm} layout="vertical" style={{ marginTop: 24 }}>
          <Form.Item
            name="role"
            label={t('users.role')}
            rules={[{ required: true, message: 'Vui lòng chọn vai trò' }]}
          >
            <Select>
              <Select.Option value="Admin">Quản trị viên</Select.Option>
              <Select.Option value="Người nhập liệu">Người nhập liệu</Select.Option>
            </Select>
          </Form.Item>
        </Form>
      </Modal>

      {/* Change Password Modal */}
      <Modal
        title={`${t('users.changePassword')}: ${selectedUser?.userName}`}
        open={isPasswordModalOpen}
        onOk={handlePasswordSubmit}
        onCancel={() => {
          setIsPasswordModalOpen(false);
          setSelectedUser(null);
          passwordForm.resetFields();
        }}
        confirmLoading={changePasswordMutation.isPending}
        width={500}
        okText={t('users.changePassword')}
        cancelText={t('common.cancel')}
      >
        <Form form={passwordForm} layout="vertical" style={{ marginTop: 24 }}>
          <Form.Item
            name="newPassword"
            label={t('users.newPassword')}
            rules={[
              { required: true, message: 'Vui lòng nhập mật khẩu mới' },
              { min: 6, message: t('auth.passwordMinLength') },
            ]}
          >
            <Input.Password prefix={<LockOutlined />} placeholder="Nhập mật khẩu mới" />
          </Form.Item>

          <Form.Item
            name="confirmPassword"
            label={t('users.confirmPassword')}
            dependencies={['newPassword']}
            rules={[
              { required: true, message: 'Vui lòng xác nhận mật khẩu' },
              ({ getFieldValue }) => ({
                validator(_, value) {
                  if (!value || getFieldValue('newPassword') === value) {
                    return Promise.resolve();
                  }
                  return Promise.reject(new Error(t('users.passwordMismatch')));
                },
              }),
            ]}
          >
            <Input.Password prefix={<LockOutlined />} placeholder="Nhập lại mật khẩu mới" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
};

export default UsersPage;
