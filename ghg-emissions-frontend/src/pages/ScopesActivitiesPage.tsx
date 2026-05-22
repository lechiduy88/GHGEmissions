import React from 'react';
import { Card, Modal, Button, Tooltip } from 'antd';
import { FileTextOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import ActivityModal from '../components/ActivityModal';
import ActivityList from '../components/ActivityList';
import LoginModal from '../components/LoginModal';
import ActivityFilters from '../components/ActivityFilters';
import ScopeCard from '../components/ScopeCard';
import { useScopesActivities } from '../hooks/useScopesActivities';
import './ScopesActivitiesPage.css';

/**
 * ScopesActivitiesPage — GHG emission activities organised by scope.
 *
 * All data fetching, state management and business logic live in
 * `useScopesActivities`. This component is purely presentational.
 */
const ScopesActivitiesPage: React.FC = () => {
  const { t } = useTranslation();
  const {
    selectedYear, setSelectedYear,
    selectedMonth, setSelectedMonth,
    selectedLocation, setSelectedLocation,
    modalVisible, selectedCategory,
    activityModalOpen, selectedCategoryForInput,
    showLoginModal, setShowLoginModal,
    editingActivity,
    locations, filteredScopes, isLoading,
    emissionsByScope, activitiesByScopeAndCategory,
    translateLocationName, translateScopeName, translateCategoryName,
    extractGHGCode, formatQuantityWithUnit, getScopeColor,
    isERPCategory, isERPCategoryName,
    handleViewActivities, handleCloseModal, handleAddActivity,
    handleLoginSuccess, handleEditActivity, handleDeleteActivity,
    handleActivityModalClose, handleActivityUpdated,
    handleExportDetail, handleExportCategoryExcel,
  } = useScopesActivities();

  return (
    <div className="scopes-activities-page">
      {/* ── Filters ────────────────────────────────────────────────────────────── */}
      <ActivityFilters
        selectedYear={selectedYear}
        setSelectedYear={setSelectedYear}
        selectedMonth={selectedMonth}
        setSelectedMonth={setSelectedMonth}
        selectedLocation={selectedLocation}
        setSelectedLocation={setSelectedLocation}
        locations={locations}
        translateLocationName={translateLocationName}
      />

      {/* ── Scope Cards ────────────────────────────────────────────────────────── */}
      <div style={{ marginBottom: 24 }}>
        {filteredScopes.map((scope, index) => (
          <ScopeCard
            key={scope.scopeName}
            scopeName={scope.scopeName}
            displayOrder={index + 1}
            categories={scope.categories}
            scopeActivitiesMap={activitiesByScopeAndCategory[scope.scopeName] || {}}
            scopeTotal={emissionsByScope[scope.scopeName] || 0}
            translateScopeName={translateScopeName}
            translateCategoryName={translateCategoryName}
            extractGHGCode={extractGHGCode}
            formatQuantityWithUnit={formatQuantityWithUnit}
            getScopeColor={getScopeColor}
            isERPCategory={isERPCategory}
            onViewActivities={handleViewActivities}
            onAddActivity={handleAddActivity}
          />
        ))}
      </div>

      {/* ── Empty State ────────────────────────────────────────────────────────── */}
      {filteredScopes.length === 0 && (
        <Card>
          <div style={{ textAlign: 'center', padding: '40px 0' }}>
            <FileTextOutlined style={{ fontSize: 48, color: '#ccc' }} />
            <p style={{ marginTop: 16, color: '#999' }}>{t('activities.noScopeData')}</p>
          </div>
        </Card>
      )}

      {/* ── Activities Detail Modal ───────────────────────────────────────────── */}
      <Modal
        title={
          <div style={{ display: 'flex', alignItems: 'center', paddingRight: 24 }}>
            <div style={{ fontSize: 18, fontWeight: 600 }}>
              {selectedCategory ? translateCategoryName(selectedCategory.category.categoryName) : ''}
            </div>
            {selectedCategory && selectedCategory.activities.length > 0 && (
              <Tooltip title={t('activities.exportSummary')}>
                <Button
                  type="default"
                  icon={<FileTextOutlined />}
                  onClick={handleExportCategoryExcel}
                  style={{ marginLeft: 12, color: '#52c41a', borderColor: '#52c41a' }}
                />
              </Tooltip>
            )}
          </div>
        }
        open={modalVisible}
        onCancel={handleCloseModal}
        footer={null}
        width={1400}
        centered
        styles={{ body: { maxHeight: '70vh', overflowY: 'auto' } }}
      >
        <ActivityList
          activities={selectedCategory?.activities || []}
          loading={isLoading}
          onEdit={handleEditActivity}
          onDelete={handleDeleteActivity}
          onExport={handleExportDetail}
          readOnly={false}
        />
      </Modal>

      {/* ── Activity Input/Edit Modal ─────────────────────────────────────────── */}
      <ActivityModal
        open={activityModalOpen}
        onClose={handleActivityModalClose}
        scopeId={editingActivity?.categoryId || selectedCategoryForInput?.categoryId}
        activity={editingActivity || undefined}
        defaultYear={selectedYear}
        defaultLocation={selectedLocation}
        isERPCategory={
          editingActivity
            ? isERPCategoryName(editingActivity.categoryName)
            : selectedCategoryForInput
              ? isERPCategory(selectedCategoryForInput)
              : false
        }
        onActivityUpdated={handleActivityUpdated}
      />

      {/* ── Login Modal ───────────────────────────────────────────────────────── */}
      <LoginModal
        open={showLoginModal}
        onCancel={() => setShowLoginModal(false)}
        onSuccess={handleLoginSuccess}
      />
    </div>
  );
};

export default ScopesActivitiesPage;
