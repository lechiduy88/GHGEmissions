import React from 'react';
import { List, Button, Space, Typography, message, Popconfirm } from 'antd';
import { DeleteOutlined, DownloadOutlined, FileOutlined } from '@ant-design/icons';
import type { AttachmentInfo } from '../types/Activity';

const { Text } = Typography;

interface AttachmentListProps {
  attachments: AttachmentInfo[];
  onDelete?: (fileName: string) => Promise<void>;
  readOnly?: boolean;
}

const AttachmentList: React.FC<AttachmentListProps> = ({
  attachments,
  onDelete,
  readOnly = false,
}) => {
  const formatFileSize = (bytes: number): string => {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return Math.round(bytes / Math.pow(k, i) * 100) / 100 + ' ' + sizes[i];
  };

  const handleDelete = async (fileName: string) => {
    if (!onDelete) return;
    
    try {
      await onDelete(fileName);
      message.success('Đã xóa tệp đính kèm');
    } catch (error) {
      message.error('Không thể xóa tệp đính kèm');
    }
  };

  const handleDownload = (attachment: AttachmentInfo) => {
    // Create download link
    const link = document.createElement('a');
    link.href = attachment.filePath;
    link.download = attachment.fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  };

  if (!attachments || attachments.length === 0) {
    return (
      <div style={{ textAlign: 'center', padding: '20px', color: '#999' }}>
        <FileOutlined style={{ fontSize: '24px', marginBottom: '8px' }} />
        <div>Không có tệp đính kèm</div>
      </div>
    );
  }

  return (
    <List
      dataSource={attachments}
      renderItem={(attachment) => (
        <List.Item
          actions={[
            <Button
              type="link"
              icon={<DownloadOutlined />}
              onClick={() => handleDownload(attachment)}
            >
              Tải xuống
            </Button>,
            !readOnly && onDelete && (
              <Popconfirm
                title="Xóa tệp đính kèm"
                description="Bạn có chắc chắn muốn xóa tệp này?"
                onConfirm={() => handleDelete(attachment.fileName)}
                okText="Xóa"
                cancelText="Hủy"
              >
                <Button type="link" danger icon={<DeleteOutlined />}>
                  Xóa
                </Button>
              </Popconfirm>
            ),
          ].filter(Boolean)}
        >
          <List.Item.Meta
            avatar={<FileOutlined style={{ fontSize: '24px' }} />}
            title={<Text strong>{attachment.fileName}</Text>}
            description={
              <Space orientation="vertical" size={0}>
                <Text type="secondary">{attachment.fileType}</Text>
                <Text type="secondary">{formatFileSize(attachment.fileSize)}</Text>
                <Text type="secondary">
                  Tải lên: {new Date(attachment.uploadedAt).toLocaleString('vi-VN')}
                </Text>
              </Space>
            }
          />
        </List.Item>
      )}
    />
  );
};

export default AttachmentList;
