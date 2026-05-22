import React from 'react';
import { Card, Row, Col, Space } from 'antd';
import { useTranslation } from 'react-i18next';
import FuelPieChart, { getFuelColor } from './Charts/FuelPieChart';
import ElectricityBarChart from './Charts/ElectricityBarChart';
import type { Activity } from '../types/Activity';
import type { EmissionCategory } from '../types/EmissionCategory';
import { CategoryRow } from './CategoryRow';

interface ScopeCardProps {
  scopeName: string;
  displayOrder: number;
  categories: EmissionCategory[];
  scopeActivitiesMap: Record<number, Activity[]>;
  scopeTotal: number;
  translateScopeName: (name: string) => string;
  translateCategoryName: (name: string) => string;
  extractGHGCode: (name: string) => string;
  formatQuantityWithUnit: (quantity: number, unit?: string) => string;
  getScopeColor: (order: number) => string;
  isERPCategory: (category: EmissionCategory) => boolean;
  onViewActivities: (category: EmissionCategory, activities: Activity[]) => void;
  onAddActivity: (category: EmissionCategory) => void;
}

/**
 * ScopeCard — Displays a single GHG scope with its header, chart, and category rows.
 */
const ScopeCard: React.FC<ScopeCardProps> = ({
  scopeName,
  displayOrder,
  categories,
  scopeActivitiesMap,
  scopeTotal,
  translateScopeName,
  translateCategoryName,
  extractGHGCode,
  formatQuantityWithUnit,
  getScopeColor,
  isERPCategory,
  onViewActivities,
  onAddActivity,
}) => {
  const { t } = useTranslation();
  const scopeColor = getScopeColor(displayOrder);
  const scopeActivities = Object.values(scopeActivitiesMap).flat();
  const isScope2 = scopeName.includes('Phạm vi 2') || scopeName.includes('Scope 2');

  // ── Chart data ────────────────────────────────────────────────────────────────
  const scopeCategoryData = scopeActivities.reduce((acc: Record<string, number>, act) => {
    const ghgCode = extractGHGCode(act.categoryName);
    acc[ghgCode] = (acc[ghgCode] || 0) + (act.CO2e || 0);
    return acc;
  }, {});

  const scopeChartData = Object.entries(scopeCategoryData).map(([name, value]) => ({ name, value }));

  const monthlyData = scopeActivities.reduce((acc: Record<string, number>, act) => {
    const monthKey = act.month.toString();
    acc[monthKey] = (acc[monthKey] || 0) + (act.CO2e || 0);
    return acc;
  }, {});

  const sortedMonthlyData = Object.entries(monthlyData)
    .sort(([a], [b]) => parseInt(a) - parseInt(b))
    .map(([name, value]) => ({ name, value }));

  const NoDataPlaceholder = () => (
    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', color: '#ccc', fontSize: 16 }}>
      {t('activities.noData')}
    </div>
  );

  return (
    <div style={{ marginBottom: 24 }}>
      {/* ── Scope Header ──────────────────────────────────────────────────────── */}
      <Card
        style={{ borderRadius: 12, overflow: 'hidden', boxShadow: '0 2px 8px rgba(0,0,0,0.08)', marginBottom: 16 }}
        styles={{ body: { padding: 0 } }}
      >
        <div style={{
          background: `linear-gradient(135deg, ${scopeColor}15 0%, ${scopeColor}05 100%)`,
          borderLeft: `4px solid ${scopeColor}`,
          padding: '24px',
        }}>
          <Row gutter={[24, 16]} align="middle">
            <Col xs={24} lg={14}>
              <div style={{ display: 'flex', alignItems: 'flex-start', gap: 16 }}>
                <div style={{
                  width: 48, height: 48, borderRadius: 12,
                  background: scopeColor, display: 'flex', alignItems: 'center',
                  justifyContent: 'center', color: 'white', fontSize: 20, fontWeight: 700, flexShrink: 0,
                }}>
                  {displayOrder}
                </div>
                <div style={{ flex: 1 }}>
                  <div style={{ fontSize: 20, fontWeight: 600, color: '#1a1a1a', marginBottom: 8 }}>
                    {translateScopeName(scopeName)}
                  </div>
                  <div style={{ fontSize: 14, color: '#666', lineHeight: 1.6 }}>
                    {scopeName.includes('Phạm vi 1') || scopeName.includes('Scope 1') ? (
                      <>
                        <div>{t('activities.scope1Description')}</div>
                        <div style={{ fontSize: 13, color: '#999', marginTop: 4 }}>{t('activities.scope1Example')}</div>
                      </>
                    ) : scopeName.includes('Phạm vi 2') || scopeName.includes('Scope 2') ? (
                      <>
                        <div>{t('activities.scope2Description')}</div>
                        <div style={{ fontSize: 13, color: '#999', marginTop: 4 }}>{t('activities.scope2Example')}</div>
                      </>
                    ) : (
                      <>
                        <div>{t('activities.scope3Description')}</div>
                        <div style={{ fontSize: 13, color: '#999', marginTop: 4 }}>{t('activities.scope3Example')}</div>
                      </>
                    )}
                  </div>
                </div>
              </div>
            </Col>
            <Col xs={24} lg={10}>
              <Row gutter={16} justify="center">
                <Col span={12}>
                  <div style={{ background: 'white', borderRadius: 8, padding: '12px 16px', textAlign: 'center' }}>
                    <div style={{ fontSize: 12, color: '#999', marginBottom: 4 }}>{t('activities.totalEmissions')}</div>
                    <div style={{ fontSize: 24, fontWeight: 700, color: scopeColor }}>
                      {(scopeTotal || 0).toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </div>
                    <div style={{ fontSize: 12, color: '#666' }}>tCO₂e</div>
                  </div>
                </Col>
              </Row>
            </Col>
          </Row>
        </div>
      </Card>

      {/* ── Chart Card ───────────────────────────────────────────────────────── */}
      <Card style={{ borderRadius: 12, boxShadow: '0 2px 8px rgba(0,0,0,0.08)', marginBottom: 16 }} styles={{ body: { padding: '24px' } }}>
        {isScope2 ? (
          <Card size="small">
            <div style={{ height: 400 }}>
              {sortedMonthlyData.length > 0 ? <ElectricityBarChart data={sortedMonthlyData} /> : <NoDataPlaceholder />}
            </div>
          </Card>
        ) : (
          <Row gutter={24}>
            <Col xs={24} lg={12}>
              <Card size="small" style={{ height: '100%' }}>
                <div style={{ height: 320 }}>
                  {scopeChartData.length > 0 ? <FuelPieChart data={scopeChartData} /> : <NoDataPlaceholder />}
                </div>
              </Card>
            </Col>
            <Col xs={24} lg={12}>
              <Card title={t('activities.detailAnalysis')} size="small" style={{ height: '100%' }}>
                <div style={{ height: 320, overflowY: 'auto' }}>
                  {(() => {
                    const detailData = scopeActivities.reduce((acc: Record<string, number>, act) => {
                      acc[act.categoryName] = (acc[act.categoryName] || 0) + (act.CO2e || 0);
                      return acc;
                    }, {});
                    const total = Object.values(detailData).reduce((s, v) => s + v, 0);
                    if (total === 0) return <NoDataPlaceholder />;
                    return (
                      <Space orientation="vertical" style={{ width: '100%' }} size={16}>
                        {Object.entries(detailData)
                          .sort(([, a], [, b]) => b - a)
                          .map(([categoryName, value]) => {
                            const percentage = total > 0 ? (value / total * 100) : 0;
                            const ghgCode = extractGHGCode(categoryName);
                            const categoryActs = scopeActivities.filter(act => act.categoryName === categoryName);
                            const totalQty = categoryActs.reduce((s, act) => s + (act.quantity || 0), 0);
                            const unit = categoryActs[0]?.unit || '';
                            return (
                              <div key={categoryName}>
                                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 8, fontSize: 14 }}>
                                  <span style={{ fontWeight: 500 }}>{translateCategoryName(categoryName)}</span>
                                  <Space direction="vertical" size={2} align="end">
                                    <div>
                                      <span style={{ color: '#666', fontSize: 12 }}>
                                        {percentage.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%
                                      </span>
                                      <span style={{ fontWeight: 600, color: scopeColor, marginLeft: 8 }}>
                                        {value.toLocaleString('vi-VN', { maximumFractionDigits: 2 })} tCO₂e
                                      </span>
                                    </div>
                                    <div style={{ fontSize: 12, color: '#2E7D32' }}>
                                      {formatQuantityWithUnit(totalQty, unit)}
                                    </div>
                                  </Space>
                                </div>
                                <div style={{ height: 10, background: '#f0f0f0', borderRadius: 5, overflow: 'hidden' }}>
                                  <div style={{
                                    width: `${percentage}%`, height: '100%',
                                    background: getFuelColor(ghgCode), transition: 'width 0.3s ease',
                                  }} />
                                </div>
                              </div>
                            );
                          })}
                      </Space>
                    );
                  })()}
                </div>
              </Card>
            </Col>
          </Row>
        )}
      </Card>

      {/* ── Categories Card ───────────────────────────────────────────────────── */}
      <Card
        style={{ borderRadius: 12, boxShadow: '0 2px 8px rgba(0,0,0,0.08)' }}
        styles={{ body: { padding: '16px 24px 24px' } }}
      >
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          {categories.map(category => {
            if (category.categoryName?.includes('[GHG-1-02A]')) return null;
            const categoryActivities = scopeActivitiesMap[category.categoryId] || [];
            const categoryTotal = categoryActivities.reduce((sum, act) => sum + (act.CO2e || 0), 0);
            const isERP = isERPCategory(category);
            const totalQuantity = categoryActivities.reduce((sum, act) => sum + (act.quantity || 0), 0);
            const unit = categoryActivities[0]?.unit || '';
            return (
              <CategoryRow
                key={category.categoryId}
                category={category}
                categoryActivities={categoryActivities}
                categoryTotal={categoryTotal}
                isERP={isERP}
                totalQuantity={totalQuantity}
                unit={unit}
                translateCategoryName={translateCategoryName}
                formatQuantityWithUnit={formatQuantityWithUnit}
                onViewActivities={onViewActivities}
                onAddActivity={onAddActivity}
              />
            );
          })}
        </Space>
      </Card>
    </div>
  );
};

export default ScopeCard;
