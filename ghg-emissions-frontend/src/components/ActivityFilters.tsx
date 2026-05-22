import React from 'react';
import { Row, Col, Space, Select } from 'antd';
import { useTranslation } from 'react-i18next';
import type { Location } from '../types/Location';

interface ActivityFiltersProps {
  selectedYear: number;
  setSelectedYear: (year: number) => void;
  selectedMonth: number | 'all';
  setSelectedMonth: (month: number | 'all') => void;
  selectedLocation: number | 'all';
  setSelectedLocation: (location: number | 'all') => void;
  locations: Location[];
  translateLocationName: (name: string) => string;
}

/**
 * ActivityFilters — Year / Month / Location filter bar for the Scopes Activities page.
 */
const ActivityFilters: React.FC<ActivityFiltersProps> = ({
  selectedYear,
  setSelectedYear,
  selectedMonth,
  setSelectedMonth,
  selectedLocation,
  setSelectedLocation,
  locations,
  translateLocationName,
}) => {
  const { t } = useTranslation();
  const currentYear = new Date().getFullYear();
  const years = Array.from({ length: 10 }, (_, i) => currentYear - i);
  const months = Array.from({ length: 12 }, (_, i) => i + 1);

  const labelStyle: React.CSSProperties = {
    fontSize: 13,
    color: '#666',
    fontWeight: 500,
  };

  return (
    <Row justify="space-between" align="middle" style={{ marginBottom: 16 }} gutter={[16, 16]}>
      <Col>
        <h1 style={{ margin: 0, fontSize: 24, fontWeight: 600 }}>
          {t('activities.pageTitle')}
        </h1>
      </Col>
      <Col>
        <Space size={12}>
          {/* Year filter */}
          <Space size={6}>
            <span style={labelStyle}>{t('activities.selectYear')}</span>
            <Select
              value={selectedYear}
              onChange={(year: number) => setSelectedYear(year)}
              style={{ width: 90 }}
              size="small"
            >
              {years.map(year => (
                <Select.Option key={year} value={year}>{year}</Select.Option>
              ))}
            </Select>
          </Space>

          {/* Month filter */}
          <Space size={6}>
            <span style={labelStyle}>{t('activities.selectMonth')}</span>
            <Select
              value={selectedMonth}
              onChange={(month: number | 'all') => setSelectedMonth(month)}
              style={{ width: 110 }}
              size="small"
              placeholder={t('activities.selectMonth')}
            >
              <Select.Option value="all">{t('activities.allMonths')}</Select.Option>
              {months.map(month => (
                <Select.Option key={month} value={month}>
                  {t('activities.month')} {month}
                </Select.Option>
              ))}
            </Select>
          </Space>

          {/* Location filter */}
          <Space size={6}>
            <span style={labelStyle}>{t('activities.selectLocation')}</span>
            <Select
              value={selectedLocation}
              onChange={setSelectedLocation}
              style={{ width: 150 }}
              size="small"
              placeholder={t('activities.selectLocation')}
            >
              <Select.Option value="all">{t('activities.allLocations')}</Select.Option>
              {locations.map(location => (
                <Select.Option key={location.locationId} value={location.locationId}>
                  {translateLocationName(location.locationName)}
                </Select.Option>
              ))}
            </Select>
          </Space>
        </Space>
      </Col>
    </Row>
  );
};

export default ActivityFilters;
