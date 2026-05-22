import React from 'react';
import { Upload, Button } from 'antd';
import { UploadOutlined } from '@ant-design/icons';

interface ExcelImportSectionProps {
  onExcelUpload: (file: File) => boolean;
  importText: string;
}

export const ExcelImportSection: React.FC<ExcelImportSectionProps> = ({
  onExcelUpload,
  importText,
}) => {
  return (
    <div style={{ marginBottom: 16 }}>
      <Upload
        accept=".xlsx,.xls"
        beforeUpload={(file) => onExcelUpload(file as File)}
        showUploadList={false}
        maxCount={1}
      >
        <Button icon={<UploadOutlined />} type="dashed" block>
          {importText}
        </Button>
      </Upload>
    </div>
  );
};
