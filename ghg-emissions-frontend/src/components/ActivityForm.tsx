import React, { useEffect, useState } from 'react';
import {
  Form,
  Input,
  InputNumber,
  Select,
  Button,
  Space,
  Upload,
  Row,
  Col,
  Card,
} from 'antd';
import { UploadOutlined } from '@ant-design/icons';
import type { UploadFile } from 'antd/es/upload/interface';
import type { Activity, CreateActivityRequest, UpdateActivityRequest } from '../types/Activity';
import type { EmissionCategory } from '../types/EmissionCategory';
import type { Location } from '../types/Location';
import type { Fuel, DataSource } from '../types';

const { Option } = Select;

interface ActivityFormProps {
  activity?: Activity;
  emissionCategories: EmissionCategory[];
  fuels: Fuel[];
  dataSources: DataSource[];
  locations: Location[];
  onSubmit: (values: CreateActivityRequest | UpdateActivityRequest) => Promise<void>;
  onCancel: () => void;
  loading?: boolean;
}

const ActivityForm: React.FC<ActivityFormProps> = ({
  activity,
  emissionCategories,
  fuels,
  dataSources,
  locations,
  onSubmit,
  onCancel,
  loading = false,
}) => {
  const [form] = Form.useForm();
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [selectedFuelUnit, setSelectedFuelUnit] = useState<string>('');
  const [selectedFuelId, setSelectedFuelId] = useState<number | null>(null);
  
  // FuelIds for special handling
  const FIRE_EXTINGUISHER_FUEL_IDS = [12, 13, 14]; // MT3, NCF24, 45kg
  const WASTEWATER_FUEL_ID = 26;

  useEffect(() => {
    if (activity) {
      form.setFieldsValue({
        sourceName: activity.sourceName,
        categoryId: activity.categoryId,
        fuelId: activity.fuelId,
        quantity: activity.quantity,
        equipmentName: activity.equipmentName,
        dataSourceId: activity.dataSourceId,
        year: activity.year,
        month: activity.month,
        locationId: activity.locationId,
      });

      // Set fuel unit
      const fuel = fuels.find((f) => f.fuelId === activity.fuelId);
      if (fuel) {
        setSelectedFuelUnit(fuel.unit || '');
      }

      // Set existing attachments as file list (for display only)
      if (activity.attachments) {
        setFileList(
          activity.attachments.map((att, index) => ({
            uid: `${index}`,
            name: att.fileName,
            status: 'done',
            url: att.filePath,
          }))
        );
      }
    } else {
      form.resetFields();
      setFileList([]);
      setSelectedFuelUnit('');
    }
  }, [activity, form, fuels]);

  const handleFuelChange = (fuelId: number) => {
    const fuel = fuels.find((f) => f.fuelId === fuelId);
    if (fuel) {
      setSelectedFuelUnit(fuel.unit || '');
    }
    setSelectedFuelId(fuelId);
  };

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields();
      
      // Note: File upload handling would need to be implemented separately
      // This form collects the data, but actual file upload should be done
      // through the activity service after activity creation
      
      await onSubmit(values);
      form.resetFields();
      setFileList([]);
    } catch (error) {
      // Validation error handled by form
    }
  };

  const uploadProps = {
    fileList,
    beforeUpload: (file: File) => {
      // Prevent auto upload, just add to list
      setFileList([...fileList, file as any]);
      return false;
    },
    onRemove: (file: UploadFile) => {
      setFileList(fileList.filter((f) => f.uid !== file.uid));
    },
  };

  return (
    <Form
      form={form}
      layout="vertical"
      initialValues={{
        year: new Date().getFullYear(),
        month: new Date().getMonth() + 1,
      }}
    >
      <Card title="Thông Tin Cơ Bản" style={{ marginBottom: 16 }}>
        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name="year"
              label="Năm"
              rules={[{ required: true, message: 'Vui lòng chọn năm' }]}
            >
              <InputNumber
                style={{ width: '100%' }}
                min={2000}
                max={2100}
                placeholder="Năm"
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="month"
              label="Tháng"
              rules={[{ required: true, message: 'Vui lòng chọn tháng' }]}
            >
              <Select placeholder="Chọn tháng">
                {Array.from({ length: 12 }, (_, i) => i + 1).map((month) => (
                  <Option key={month} value={month}>
                    Tháng {month}
                  </Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
        </Row>

        <Form.Item
          name="sourceName"
          label="Tên Nguồn Phát Thải"
          rules={[{ required: true, message: 'Vui lòng nhập tên nguồn phát thải' }]}
        >
          <Input placeholder="Ví dụ: Lò hơi LPG, Máy phát điện diesel..." />
        </Form.Item>

        <Form.Item
          name="categoryId"
          label="Danh Mục Phát Thải"
          rules={[{ required: true, message: 'Vui lòng chọn danh mục phát thải' }]}
        >
          <Select
            placeholder="Chọn danh mục phát thải"
            showSearch
            optionFilterProp="children"
          >
            {emissionCategories.map((category) => (
              <Option key={category.categoryId} value={category.categoryId}>
                {category.categoryName} ({category.scopeName})
              </Option>
            ))}
          </Select>
        </Form.Item>

        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name="fuelId"
              label="Nhiên Liệu"
              rules={[{ required: true, message: 'Vui lòng chọn nhiên liệu' }]}
            >
              <Select
                placeholder="Chọn nhiên liệu"
                showSearch
                onChange={handleFuelChange}
                optionFilterProp="children"
              >
                {fuels.map((fuel) => (
                  <Option key={fuel.fuelId} value={fuel.fuelId}>
                    {fuel.fuelName}
                  </Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="quantity"
              label={`Số Lượng${selectedFuelUnit ? ` (${selectedFuelUnit})` : ''}`}
              rules={[
                { required: true, message: 'Vui lòng nhập số lượng' },
                { type: 'number', min: 0.01, message: 'Số lượng phải lớn hơn 0' },
              ]}
            >
              <InputNumber
                style={{ width: '100%' }}
                placeholder="Nhập số lượng"
                min={0}
                step={0.01}
              />
            </Form.Item>
          </Col>
        </Row>

        {/* Fire Extinguisher Special Fields */}
        {selectedFuelId && FIRE_EXTINGUISHER_FUEL_IDS.includes(selectedFuelId) && (
          <Card title="Thông tin bình chữa cháy" style={{ marginBottom: 16, backgroundColor: '#f0f5ff' }}>
            <Row gutter={16}>
              <Col span={12}>
                <Form.Item
                  name="totalBottles"
                  label="Số bình đang có"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số bình đang có"
                    min={0}
                  />
                </Form.Item>
              </Col>
              <Col span={12}>
                <Form.Item
                  name="usedBottles"
                  label="Số bình đã sử dụng"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số bình đã sử dụng"
                    min={0}
                  />
                </Form.Item>
              </Col>
            </Row>
          </Card>
        )}

        {/* Wastewater Special Fields */}
        {selectedFuelId === WASTEWATER_FUEL_ID && (
          <Card title="Thông tin nước thải sinh hoạt" style={{ marginBottom: 16, backgroundColor: '#f0f5ff' }}>
            <Row gutter={16}>
              <Col span={12}>
                <Form.Item
                  name="nvKhongKTX"
                  label="Số NV không ở KTX"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số nhân viên"
                    min={0}
                  />
                </Form.Item>
              </Col>
              <Col span={12}>
                <Form.Item
                  name="nvOKTX"
                  label="Số NV ở KTX"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số nhân viên"
                    min={0}
                  />
                </Form.Item>
              </Col>
            </Row>
            <Row gutter={16}>
              <Col span={12}>
                <Form.Item
                  name="ngayLamViec"
                  label="Số ngày làm việc"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số ngày"
                    min={0}
                  />
                </Form.Item>
              </Col>
              <Col span={12}>
                <Form.Item
                  name="ngayOKTX"
                  label="Số ngày ở KTX"
                  rules={[{ required: false }]}
                >
                  <InputNumber
                    style={{ width: '100%' }}
                    placeholder="Nhập số ngày"
                    min={0}
                  />
                </Form.Item>
              </Col>
            </Row>
          </Card>
        )}

        <Form.Item
          name="equipmentName"
          label="Tên Thiết Bị / Hoạt Động"
          rules={[{ required: true, message: 'Vui lòng nhập tên thiết bị' }]}
        >
          <Input placeholder="Ví dụ: Lò hơi số 1, Xe tải vận chuyển..." />
        </Form.Item>

        <Row gutter={16}>
          <Col span={12}>
            <Form.Item
              name="dataSourceId"
              label="Nguồn Dữ Liệu"
              rules={[{ required: true, message: 'Vui lòng chọn nguồn dữ liệu' }]}
            >
              <Select placeholder="Chọn nguồn dữ liệu">
                {dataSources.map((ds: DataSource) => (
                  <Option key={ds.dataSourceId} value={ds.dataSourceId}>
                    {ds.sourceName}
                  </Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item name="locationId" label="Địa Điểm">
              <Select
                placeholder="Chọn địa điểm (tùy chọn)"
                allowClear
                showSearch
                optionFilterProp="children"
              >
                {locations.map((location) => (
                  <Option key={location.locationId} value={location.locationId}>
                    {location.locationName}
                  </Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
        </Row>
      </Card>

      <Card title="Tệp Đính Kèm" style={{ marginBottom: 16 }}>
        <Form.Item
          label="Tải Lên Tệp"
          extra="Tải lên tài liệu, hình ảnh hoặc tệp liên quan"
        >
          <Upload {...uploadProps} multiple>
            <Button icon={<UploadOutlined />}>Chọn Tệp</Button>
          </Upload>
        </Form.Item>
      </Card>

      <Form.Item>
        <Space>
          <Button type="primary" onClick={handleSubmit} loading={loading}>
            {activity ? 'Cập Nhật' : 'Tạo Mới'}
          </Button>
          <Button onClick={onCancel}>Hủy</Button>
        </Space>
      </Form.Item>
    </Form>
  );
};

export default ActivityForm;
