import React, { useState } from 'react';
import { Card, Typography, Tabs, Tag, Space, Collapse, Input } from 'antd';
import { 
  FireOutlined, 
  CarOutlined, 
  ExperimentOutlined, 
  ThunderboltOutlined,
  CarryOutOutlined,
  BuildOutlined,
  InfoCircleOutlined,
  SearchOutlined
} from '@ant-design/icons';
import { useTranslation } from 'react-i18next';

const { Title, Text } = Typography;
const { TabPane } = Tabs;
const { Panel } = Collapse;

const EmissionSourcesPage: React.FC = () => {
  const { i18n } = useTranslation();
  const [activeTab, setActiveTab] = useState('scope1');
  const [searchCode, setSearchCode] = useState('');
  const [highlightedCode, setHighlightedCode] = useState('');

  // Scope 1 - Stationary Combustion
  const scope1StationaryData = [
    // GHG-1-02A đã bị loại bỏ theo yêu cầu
    {
      key: '2',
      code: 'GHG-1-02B',
      nameVi: 'Dầu DO máy phát điện, bơm PCCC',
      nameZh: '發電機/消防泵柴油',
      descVi: 'Thống kê số liệu dầu DO  theo tháng dùng cho máy phát điện, máy bơm chữa cháy, lò đúc ',
      descZh: '發電機/消防馬達使用的柴油月統計',
      kq: true,
      bt: true,
    },
    {
      key: '3',
      code: 'GHG-1-03',
      nameVi: 'LPG',
      nameZh: '液化石油氣',
      descVi: 'Thống kê số liệu  gas LPG  theo tháng dùng cho dây chuyền sơn, đúc.',
      descZh: '塗裝壓鑄使用的LPG月統計',
      unit: 'kg',
      ef: '3.00 kg CO2/kg',
      kq: true,
      bt: true,
    },
    {
      key: '4',
      code: 'GHG-1-04',
      nameVi: 'Khí C2H2 (Axetylen)',
      nameZh: '乙炔氣體',
      descVi: 'Thống kê số liệu khí C2H2  theo tháng dùng cho máy hàn cắt axetylen',
      descZh: '乙炔使用的C2H2氣體月統計',
      unit: 'kg',
      ef: '3.14 kg CO2/kg',
      kq: true,
      bt: true,
    },
  ];

  // Scope 1 - Mobile Combustion
  const scope1MobileData = [
    {
      key: '5',
      code: 'GHG-1-05',
      nameVi: 'Xăng cho ô tô nội bộ',
      nameZh: '內部車輛汽油',
      descVi: 'Thống kê số liệu xăng theo tháng dùng cho xe ô tô phục vụ đưa đón NLĐ',
      descZh: '接送員工的車輛使用的燃料月統計',
      kq: true,
      bt: false,
    },
    {
      key: '6',
      code: 'GHG-1-06',
      nameVi: 'Dầu DO cho xe tải',
      nameZh: '卡車柴油',
      descVi: 'Thống kê số liệu DO theo tháng dùng cho xe tải',
      descZh: '接送員工的車輛使用的燃料月統計',
      kq: true,
      bt: false,
    },
    {
      key: '7',
      code: 'GHG-1-07',
      nameVi: 'Dầu DO cho xe nâng',
      nameZh: '堆高機柴油',
      descVi: 'Thống kê số liệu DO theo tháng dùng cho xe nâng',
      descZh: '接送員工的車輛使用的燃料月統計',
      kq: true,
      bt: false,
    },
  ];

  // Scope 1 - Process Emissions
  const scope1ProcessData = [
    {
      key: '8',
      code: 'GHG-1-08',
      nameVi: 'Khí CO2 hàn',
      nameZh: '焊接CO2氣體',
      descVi: 'Thống kê lượng sử dụng CO2 từ quá trình hàn theo tháng',
      descZh: '生活廢水處理量月統計',
      kq: true,
      bt: true,
    },
    {
      key: '9',
      code: 'GHG-1-09',
      nameVi: 'Nước thải sinh hoạt',
      nameZh: '生活廢水',
      descVi: 'Thống kê lượng nước thải sinh hoạt được xử lý hàng tháng',
      descZh: '生活廢水處理量月統計',
      kq: true,
      bt: true,
    },
    {
      key: '10',
      code: 'GHG-1-10',
      nameVi: 'Môi chất lạnh',
      nameZh: '冷媒',
      descVi: 'Thống kê lượng sử dụng môi chất lạnh (R134a,R22,410A,R32) của hệ thống máy điều hòa theo tháng',
      descZh: '冷媒使用量月統計',
      kq: true,
      bt: false,
    },
    {
      key: '11',
      code: 'GHG-1-11',
      nameVi: 'Cây xanh (Hấp thụ)',
      nameZh: '綠化植物（吸收）',
      descVi: 'Thống kê lượng cây xanh (tên cụ thể) ',
      descZh: '汽油使用量月統計',
      unit: 'Cây / 棵',
      ef: '-21.77 kg CO2/cây/năm',
      kq: true,
      bt: true,
    },
    {
      key: '12',
      code: 'GHG-1-12',
      nameVi: 'Rò rỉ bình chữa cháy CO2',
      nameZh: 'CO2滅火器洩漏',
      descVi: 'Thống kê lượng bình CC loại MT3, MT24 sử dụng ',
      descZh: 'CO2滅火器洩漏排放',
      kq: true,
      bt: true,
    },
    {
      key: '13',
      code: 'GHG-1-19',
      nameVi: 'Phân bón NPK',
      nameZh: 'NPK肥料',
      descVi: 'Thống kê lượng phân bón NPK xuất kho hàng tháng',
      descZh: '塑膠使用量月統計',
      kq: true,
      bt: true,
    },
  ];

  // Scope 2
  const scope2Data = [
    {
      key: '14',
      code: 'GHG-1-13',
      nameVi: 'Điện mua ngoài',
      nameZh: '外購電力',
      descVi: 'Thống kê lượng điện sử dụng hàng tháng',
      descZh: '電力月統計',
      kq: true,
      bt: true,
    },
  ];

  // Scope 3 - Transportation
  const scope3TransportData = [
    {
      key: '15',
      code: 'GHG-1-14',
      nameVi: 'Vận chuyển xuất hàng',
      nameZh: '出貨運輸',
      descVi: 'Thống kê các chuyến xe mà VPIC1 phải trả tiền thuê để xuất hàng theo tháng',
      descZh: '外租交貨卡車使用燃料月統計',
      kq: true,
      bt: false,
    },
    {
      key: '16',
      code: 'GHG-1-15',
      nameVi: 'Vận chuyển nhập hàng',
      nameZh: '進貨運輸',
      descVi: 'Thống kê các chuyến xe mà VPIC1 phải trả tiền thuê để  nhập hàng (bao gồm cả nguyên liệu) theo tháng',
      descZh: '外租進貨卡車燃料月統計',
      kq: true,
      bt: true,
    },
  ];

  // Scope 3 - Materials
  const scope3MaterialsData = [
    {
      key: '17',
      code: 'GHG-1-16A',
      nameVi: 'Thép nguyên liệu',
      nameZh: '鋼材原料',
      descVi: 'Thống kê lượng thép xuất kho  hàng tháng',
      descZh: '鐵材使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '18',
      code: 'GHG-1-16B',
      nameVi: 'Thép tư liệu sản xuất',
      nameZh: '鋼材生產資料',
      descVi: 'Thống kê lượng thép xuất kho  hàng tháng',
      descZh: '鐵材使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '19',
      code: 'GHG-1-17',
      nameVi: 'Nhôm',
      nameZh: '鋁合金',
      descVi: 'Thống kê lượng nhôm xuất kho hàng tháng',
      descZh: '鋁合金使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '20',
      code: 'GHG-1-18A1',
      nameVi: 'Nhựa PVC',
      nameZh: 'PVC塑膠',
      descVi: 'Thống kê lượng nhựa xuất kho hàng tháng',
      descZh: '鋁合金使用量月統計',
      kq: true,
      bt: false,
      excel: true,
    },
    {
      key: '21',
      code: 'GHG-1-18A2',
      nameVi: 'Nhựa PE',
      nameZh: 'PE塑膠',
      descVi: 'Thống kê lượng nhựa xuất kho hàng tháng',
      descZh: '鋁合金使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '22',
      code: 'GHG-1-20A',
      nameVi: 'Sơn nước',
      nameZh: '水性塗料',
      descVi: 'Thống kê lượng sơn nước xuất kho hàng tháng',
      descZh: '塑膠使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '23',
      code: 'GHG-1-20B',
      nameVi: 'Sơn bột',
      nameZh: '粉末塗料',
      descVi: 'Thống kê lượng sơn bột xuất kho hàng tháng',
      descZh: '塑膠使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
    {
      key: '24',
      code: 'GHG-1-21',
      nameVi: 'Axit H2SO4',
      nameZh: '硫酸',
      descVi: 'Thống kê lượng axitt xuất kho hàng tháng',
      descZh: '塑膠使用量月統計',
      kq: true,
      bt: true,
      excel: true,
    },
  ];

  // Search handler - find and scroll to emission source
  const handleSearch = () => {
    if (!searchCode.trim()) return;
    
    const code = searchCode.toUpperCase().trim();
    
    // Find which scope the code belongs to
    const allData = [
      ...scope1StationaryData,
      ...scope1MobileData,
      ...scope1ProcessData,
      ...scope2Data,
      ...scope3TransportData,
      ...scope3MaterialsData,
    ];
    
    const found = allData.find(item => item.code.toUpperCase() === code);
    
    if (found) {
      // Determine which tab to switch to
      if (scope1StationaryData.some(item => item.code === found.code) ||
          scope1MobileData.some(item => item.code === found.code) ||
          scope1ProcessData.some(item => item.code === found.code)) {
        setActiveTab('scope1');
      } else if (scope2Data.some(item => item.code === found.code)) {
        setActiveTab('scope2');
      } else if (scope3TransportData.some(item => item.code === found.code) ||
                 scope3MaterialsData.some(item => item.code === found.code)) {
        setActiveTab('scope3');
      }
      
      // Highlight the row
      setHighlightedCode(found.code);
      
      // Scroll to the row after a short delay to allow tab switch
      setTimeout(() => {
        const element = document.getElementById(`emission-row-${found.code}`);
        if (element) {
          element.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
      }, 300);
    }
  };

  // Render HTML table
  const renderTable = (data: any[]) => {
    return (
      <div style={{ width: '100%', overflowX: 'auto' }}>
        <table style={{
          width: '100%',
          borderCollapse: 'collapse',
          fontSize: '14px',
          backgroundColor: '#fff',
        }}>
          <thead>
            <tr style={{ 
              backgroundColor: '#fafafa',
              borderBottom: '2px solid #f0f0f0',
            }}>
              <th style={{
                padding: '12px 16px',
                textAlign: 'left',
                fontWeight: 600,
                color: 'rgba(0, 0, 0, 0.85)',
                width: '120px',
              }}>
                {i18n.language === 'vi' ? 'Mã' : '代碼'}
              </th>
              <th style={{
                padding: '12px 16px',
                textAlign: 'left',
                fontWeight: 600,
                color: 'rgba(0, 0, 0, 0.85)',
                width: '250px',
              }}>
                {i18n.language === 'vi' ? 'Tên nguồn phát thải' : '排放源名稱'}
              </th>
              <th style={{
                padding: '12px 16px',
                textAlign: 'left',
                fontWeight: 600,
                color: 'rgba(0, 0, 0, 0.85)',
              }}>
                {i18n.language === 'vi' ? 'Mô tả' : '描述'}
              </th>
            </tr>
          </thead>
          <tbody>
            {data.map((record) => (
              <tr 
                key={record.key}
                id={`emission-row-${record.code}`}
                style={{
                  backgroundColor: highlightedCode === record.code ? '#fff7e6' : '#fff',
                  borderBottom: '1px solid #f0f0f0',
                  transition: 'background-color 0.3s',
                }}
                onMouseEnter={(e) => {
                  if (highlightedCode !== record.code) {
                    e.currentTarget.style.backgroundColor = '#fafafa';
                  }
                }}
                onMouseLeave={(e) => {
                  if (highlightedCode !== record.code) {
                    e.currentTarget.style.backgroundColor = '#fff';
                  }
                }}
              >
                <td style={{ padding: '12px 16px' }}>
                  <Tag color="blue">{record.code}</Tag>
                </td>
                <td style={{ padding: '12px 16px', fontWeight: 500 }}>
                  {i18n.language === 'vi' ? record.nameVi : record.nameZh}
                </td>
                <td style={{ padding: '12px 16px' }}>
                  <Text style={{ fontSize: '13px' }}>
                    {i18n.language === 'vi' ? record.descVi : record.descZh}
                  </Text>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    );
  };

  return (
    <div style={{ padding: '24px', background: '#f5f5f5', minHeight: 'calc(100vh - 48px)' }}>
      <Card>
        <Space direction="vertical" size="large" style={{ width: '100%' }}>
          <div>
            <Title level={3}>
              <InfoCircleOutlined style={{ marginRight: 8, color: '#1890ff' }} />
              {i18n.language === 'vi' ? 'Thống kê các nguồn phát thải' : '排放源統計'}
            </Title>
          </div>

          <div style={{ marginBottom: 16 }}>
            <Input
              placeholder={i18n.language === 'vi' ? 'Nhập mã phát thải và bấm Enter (VD: GHG-1-16A)' : '輸入排放代碼並按Enter（例：GHG-1-16A）'}
              prefix={<SearchOutlined />}
              value={searchCode}
              onChange={(e) => setSearchCode(e.target.value)}
              onPressEnter={handleSearch}
              allowClear
              size="large"
              style={{ maxWidth: 500 }}
            />
          </div>

          <Tabs activeKey={activeTab} onChange={setActiveTab} size="large">
            <TabPane
              tab={
                <span>
                  <FireOutlined />
                  {i18n.language === 'vi' ? 'Phạm vi 1 - Phát thải trực tiếp' : '範疇1 - 直接排放'}
                </span>
              }
              key="scope1"
            >
              <Collapse defaultActiveKey={['stationary', 'mobile', 'process']} ghost>
                <Panel
                  header={
                    <Title level={5}>
                      <FireOutlined style={{ color: '#ff4d4f' }} /> {i18n.language === 'vi' ? '1. Đốt cháy cố định' : '1. 固定燃燒'}
                    </Title>
                  }
                  key="stationary"
                >
                  {renderTable(scope1StationaryData)}
                </Panel>

                <Panel
                  header={
                    <Title level={5}>
                      <CarOutlined style={{ color: '#1890ff' }} /> {i18n.language === 'vi' ? '2. Đốt cháy di động' : '2. 移動燃燒'}
                    </Title>
                  }
                  key="mobile"
                >
                  {renderTable(scope1MobileData)}
                </Panel>

                <Panel
                  header={
                    <Title level={5}>
                      <ExperimentOutlined style={{ color: '#52c41a' }} /> {i18n.language === 'vi' ? '3. Phát thải từ quá trình' : '3. 過程排放'}
                    </Title>
                  }
                  key="process"
                >
                  {renderTable(scope1ProcessData)}
                </Panel>
              </Collapse>
            </TabPane>

            <TabPane
              tab={
                <span>
                  <ThunderboltOutlined />
                  {i18n.language === 'vi' ? 'Phạm vi 2 - Năng lượng gián tiếp' : '範疇2 - 能源間接排放'}
                </span>
              }
              key="scope2"
            >
              {renderTable(scope2Data)}
            </TabPane>

            <TabPane
              tab={
                <span>
                  <CarryOutOutlined />
                  {i18n.language === 'vi' ? 'Phạm vi 3 - Phát thải gián tiếp khác' : '範疇3 - 其他間接排放'}
                </span>
              }
              key="scope3"
            >
              <Collapse defaultActiveKey={['transport', 'materials']} ghost>
                <Panel
                  header={
                    <Title level={5}>
                      <CarOutlined style={{ color: '#faad14' }} /> {i18n.language === 'vi' ? '1. Vận chuyển và phân phối' : '1. 運輸與配送'}
                    </Title>
                  }
                  key="transport"
                >
                  {renderTable(scope3TransportData)}
                </Panel>

                <Panel
                  header={
                    <Title level={5}>
                      <BuildOutlined style={{ color: '#722ed1' }} /> {i18n.language === 'vi' ? '2. Nguyên vật liệu sản xuất' : '2. 生產原物料'}
                    </Title>
                  }
                  key="materials"
                >
                  {renderTable(scope3MaterialsData)}
                </Panel>
              </Collapse>
            </TabPane>
          </Tabs>
        </Space>
      </Card>
    </div>
  );
};

export default EmissionSourcesPage;
