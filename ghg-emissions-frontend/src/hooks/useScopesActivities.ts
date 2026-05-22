import { useState, useMemo } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Modal, message } from 'antd';
import { apiService } from '../services/apiService';
import { API_BASE_URL } from '../constants/api';
import { useAuth } from '../contexts/AuthContext';
import type { Activity } from '../types/Activity';
import type { EmissionCategory } from '../types/EmissionCategory';
import type { Location } from '../types/Location';

interface PagedResult {
  items: Activity[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

// ─── Hook Return Type ──────────────────────────────────────────────────────────
export interface ScopesActivitiesState {
  // Filter state
  selectedYear: number;
  setSelectedYear: (year: number) => void;
  selectedMonth: number | 'all';
  setSelectedMonth: (month: number | 'all') => void;
  selectedLocation: number | 'all';
  setSelectedLocation: (location: number | 'all') => void;

  // Modal state
  modalVisible: boolean;
  selectedCategory: { category: EmissionCategory; activities: Activity[] } | null;
  activityModalOpen: boolean;
  selectedCategoryForInput: EmissionCategory | null;
  showLoginModal: boolean;
  editingActivity: Activity | null;

  // Data
  locations: Location[];
  filteredScopes: { scopeName: string; categories: EmissionCategory[] }[];
  activities: Activity[];
  isLoading: boolean;
  emissionsByScope: Record<string, number>;
  activitiesByScopeAndCategory: Record<string, Record<number, Activity[]>>;

  // Utilities
  translateLocationName: (locationName: string) => string;
  translateScopeName: (scopeName: string) => string;
  translateCategoryName: (categoryName: string) => string;
  extractGHGCode: (categoryName: string) => string;
  formatQuantityWithUnit: (quantity: number, unit?: string) => string;
  getScopeColor: (displayOrder: number) => string;
  isERPCategory: (category: EmissionCategory) => boolean;
  isERPCategoryName: (categoryName: string) => boolean;

  // Handlers
  handleViewActivities: (category: EmissionCategory, activities: Activity[]) => void;
  handleCloseModal: () => void;
  handleAddActivity: (category: EmissionCategory) => void;
  handleLoginSuccess: () => void;
  handleEditActivity: (activity: Activity) => void;
  handleDeleteActivity: (activityId: number) => void;
  handleActivityModalClose: () => void;
  handleActivityUpdated: (updatedActivity: Activity) => void;
  handleExportDetail: (activity: Activity) => Promise<void>;
  handleExportCategoryExcel: () => Promise<void>;
  setShowLoginModal: (show: boolean) => void;
}

// ─── List of ERP-synced category names ────────────────────────────────────────
const ERP_CATEGORY_NAMES = [
  '[GHG-1-03] LPG',
  '[GHG-1-03] Sấy sơn, Lò nung nhôm (LPG)',
  '[GHG-1-04] C2H2',
  '[GHG-1-04] Hàn C2H2 (Acetylen)',
  '[GHG-1-06] Xe tải (Diesel)',
  '[GHG-1-07] Xe nâng (Diesel)',
  '[GHG-1-08A] Khí CO2',
  '[GHG-1-08A] Hàn CO2',
  '[GHG-1-16A] Thép nguyên liệu',
  '[GHG-1-16A] Thép NVL',
  '[GHG-1-16B] Thép khác',
  '[GHG-1-17] Nhôm',
  '[GHG-1-18] Nhựa PVC',
  '[GHG-1-18A.1] Nhựa PVC nguyên liệu',
  '[GHG-1-18A3] Nhựa PE',
  '[GHG-1-19] Phân bón',
  '[GHG-1-20A] Sơn nước',
  '[GHG-1-20B] Sơn bột',
  '[GHG-1-21] Axit H2SO4',
];

const ENDPOINT_MAP: Record<number, string> = {
  3: 'export-lpg-detail',
  5: 'export-diesel-tai-detail',
  6: 'export-diesel-nang-detail',
  7: 'export-c2h2-detail',
  8: 'export-co2-detail',
  16: 'export-thepnvl-detail',
  17: 'export-thepkhac-detail',
  18: 'export-nhom-detail',
  19: 'export-nhua-pvc-detail',
  20: 'export-nhua-pe-detail',
  21: 'export-phan-bon-detail',
  22: 'export-son-nuoc-detail',
  23: 'export-son-bot-detail',
  24: 'export-axith2so4-detail',
};

const FILE_PREFIX_MAP: Record<number, string> = {
  3: 'LPG',
  5: 'Diesel_Xe_Tai',
  6: 'Diesel_Xe_Nang',
  7: 'C2H2',
  8: 'Khi_CO2',
  16: 'Thep_NVL',
  17: 'Thep_Khac',
  18: 'Nhom',
  19: 'Nhua_PVC',
  20: 'Nhua_PE',
  21: 'Phan_Bon',
  22: 'Son_Nuoc',
  23: 'Son_Bot',
  24: 'Axit_H2SO4',
};

// ─── Main Hook ────────────────────────────────────────────────────────────────
export function useScopesActivities(): ScopesActivitiesState {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const [searchParams] = useSearchParams();
  const scopeFilter = searchParams.get('scope');

  // Filter state
  const [selectedYear, setSelectedYear] = useState<number>(new Date().getFullYear());
  const [selectedMonth, setSelectedMonth] = useState<number | 'all'>('all');
  const [selectedLocation, setSelectedLocation] = useState<number | 'all'>('all');

  // Modal state
  const [modalVisible, setModalVisible] = useState(false);
  const [selectedCategory, setSelectedCategory] = useState<{ category: EmissionCategory; activities: Activity[] } | null>(null);
  const [activityModalOpen, setActivityModalOpen] = useState(false);
  const [selectedCategoryForInput, setSelectedCategoryForInput] = useState<EmissionCategory | null>(null);
  const [showLoginModal, setShowLoginModal] = useState(false);
  const [pendingExportActivity, setPendingExportActivity] = useState<Activity | null>(null);
  const [editingActivity, setEditingActivity] = useState<Activity | null>(null);

  // ── Data fetching ────────────────────────────────────────────────────────────
  const { data: locations = [] } = useQuery<Location[]>({
    queryKey: ['locations'],
    queryFn: () => apiService.getLocations(),
  });

  const { data: emissionCategories = [] } = useQuery<EmissionCategory[]>({
    queryKey: ['emission-categories'],
    queryFn: () => apiService.getEmissionCategories(),
  });

  const { data: activitiesResponse, isLoading } = useQuery<PagedResult>({
    queryKey: ['activities', selectedYear, selectedMonth, selectedLocation],
    queryFn: async () => {
      const params: Record<string, unknown> = {
        yearFrom: selectedYear,
        monthFrom: selectedMonth === 'all' ? 1 : selectedMonth,
        yearTo: selectedYear,
        monthTo: selectedMonth === 'all' ? 12 : selectedMonth,
        pageSize: 1000,
        _t: Date.now(),
      };
      if (selectedLocation !== 'all') params.locationId = selectedLocation;
      return apiService.getActivities(params);
    },
    staleTime: 0,
    refetchOnMount: 'always',
    refetchOnWindowFocus: true,
  });

  const activities = activitiesResponse?.items || [];

  // ── Memoized data transformations ────────────────────────────────────────────
  const scopesWithCategories = useMemo(() => {
    const scopes = new Map<string, { scopeName: string; categories: EmissionCategory[] }>();
    emissionCategories.forEach(category => {
      if (!scopes.has(category.scopeName)) {
        scopes.set(category.scopeName, { scopeName: category.scopeName, categories: [] });
      }
      scopes.get(category.scopeName)!.categories.push(category);
    });
    return Array.from(scopes.values());
  }, [emissionCategories]);

  const filteredScopes = useMemo(() => {
    if (!scopeFilter) return scopesWithCategories;
    return scopesWithCategories.filter(scope => {
      const scopeNum = scope.scopeName.replace(/\D/g, '');
      return scopeNum === scopeFilter;
    });
  }, [scopesWithCategories, scopeFilter]);

  const filteredActivities = useMemo(() =>
    activities.filter(activity => !activity.categoryName?.includes('[GHG-1-02A]')),
    [activities]
  );

  const activitiesByScopeAndCategory = useMemo(() => {
    const grouped: Record<string, Record<number, Activity[]>> = {};
    filteredScopes.forEach(scope => {
      grouped[scope.scopeName] = {};
      scope.categories.forEach(category => {
        if (category.categoryName?.includes('[GHG-1-02A]')) return;
        grouped[scope.scopeName][category.categoryId] = filteredActivities.filter(
          activity => activity.categoryId === category.categoryId
        );
      });
    });
    return grouped;
  }, [filteredActivities, filteredScopes]);

  const emissionsByScope = useMemo(() => {
    const totals: Record<string, number> = {};
    filteredScopes.forEach(scope => {
      const categoriesInScope = activitiesByScopeAndCategory[scope.scopeName] || {};
      totals[scope.scopeName] = Object.values(categoriesInScope)
        .flat()
        .reduce((sum, activity) => sum + (activity.CO2e || 0), 0);
    });
    return totals;
  }, [activitiesByScopeAndCategory, filteredScopes]);

  // ── Utility functions ─────────────────────────────────────────────────────────
  const translateLocationName = (locationName: string) => {
    if (i18n.language === 'zh') {
      if (locationName.includes('Khai Quang')) return '開光廠區';
      if (locationName.includes('Bá Thiện')) return '百善廠區';
    }
    return locationName;
  };

  const formatQuantityWithUnit = (quantity: number, unit?: string) => {
    if (!quantity && quantity !== 0) return '';
    const formattedQuantity = quantity.toLocaleString('vi-VN', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
    return unit ? `${formattedQuantity} ${unit}` : formattedQuantity;
  };

  const getScopeColor = (displayOrder: number) => {
    const colors = ['#0D47A1', '#00838F', '#1976D2'];
    return colors[displayOrder - 1] || '#1976D2';
  };

  const translateScopeName = (scopeName: string) => {
    if (scopeName.includes('Phạm vi 1') || scopeName.includes('Scope 1')) return t('dashboard.scope1');
    if (scopeName.includes('Phạm vi 2') || scopeName.includes('Scope 2')) return t('dashboard.scope2');
    if (scopeName.includes('Phạm vi 3') || scopeName.includes('Scope 3')) return t('dashboard.scope3');
    return scopeName;
  };

  const translateCategoryName = (categoryName: string) => {
    const ghgCodeMatch = categoryName.match(/\[GHG-[^\]]+\]/);
    const ghgCode = ghgCodeMatch ? ghgCodeMatch[0] : '';
    if (categoryName.includes('Thép nguyên liệu')) return `${ghgCode} ${t('activities.categoryNames.steel')}`;
    if (categoryName.includes('Nhôm') && !categoryName.includes('Lò nung')) return `${ghgCode} ${t('activities.categoryNames.aluminum')}`;
    if (categoryName.includes('Thuê xe nhập hàng')) return `${ghgCode} ${t('activities.categoryNames.transportInbound')}`;
    if (categoryName.includes('Thuê xe giao hàng')) return `${ghgCode} ${t('activities.categoryNames.transportOutbound')}`;
    if (categoryName.includes('Sơn bột')) return `${ghgCode} ${t('activities.categoryNames.paintPowder')}`;
    if (categoryName.includes('Sơn nước')) return `${ghgCode} ${t('activities.categoryNames.paintWater')}`;
    if (categoryName.includes('Thép khác')) return `${ghgCode} ${t('activities.categoryNames.steelOther')}`;
    if (categoryName.includes('Nhựa PVC nguyên liệu')) return `${ghgCode} ${t('activities.categoryNames.pvcRaw')}`;
    if (categoryName.includes('Nhựa PVC') && !categoryName.includes('nguyên liệu')) return `${ghgCode} ${t('activities.categoryNames.pvc')}`;
    if (categoryName.includes('Nhựa PE')) return `${ghgCode} ${t('activities.categoryNames.pe')}`;
    if (categoryName.includes('Phân bón')) return `${ghgCode} ${t('activities.categoryNames.fertilizer')}`;
    if (categoryName.includes('Axit')) return `${ghgCode} ${t('activities.categoryNames.acid')}`;
    if (categoryName.includes('Sấy sơn, Lò nung nhôm')) return `${ghgCode} ${t('activities.categoryNames.lpg')}`;
    if (categoryName.includes('Hàn C2H2')) return `${ghgCode} ${t('activities.categoryNames.c2h2')}`;
    if (categoryName.includes('Xe tải')) return `${ghgCode} ${t('activities.categoryNames.dieselTruck')}`;
    if (categoryName.includes('Xe nâng')) return `${ghgCode} ${t('activities.categoryNames.dieselForklift')}`;
    if (categoryName.includes('Hàn CO2')) return `${ghgCode} ${t('activities.categoryNames.co2Gas')}`;
    if (categoryName.includes('Xe con')) return `${ghgCode} ${t('activities.categoryNames.gasoline')}`;
    if (categoryName.includes('Máy phát điện')) return `${ghgCode} ${t('activities.categoryNames.dieselGenerator')}`;
    if (categoryName.includes('Bình chữa cháy')) return `${ghgCode} ${t('activities.categoryNames.fireExtinguisher')}`;
    if (categoryName.includes('Điều hòa') || categoryName.includes('Môi chất lạnh')) return `${ghgCode} ${t('activities.categoryNames.refrigerant')}`;
    if (categoryName.includes('Nước thải')) return `${ghgCode} ${t('activities.categoryNames.wastewater')}`;
    if (categoryName.includes('Tiêu thụ điện')) return `${ghgCode} ${t('activities.categoryNames.electricity')}`;
    if (categoryName.includes('Lò nung nhôm') && categoryName.includes('Diesel')) return `${ghgCode} ${t('activities.categoryNames.aluminumFurnace')}`;
    if (categoryName.includes('WD-40') || categoryName.includes('chống rỉ')) return `${ghgCode} ${t('activities.categoryNames.wd40')}`;
    return categoryName;
  };

  const extractGHGCode = (categoryName: string) => {
    const match = categoryName.match(/\[GHG-[^\]]+\]/);
    return match ? match[0] : categoryName;
  };

  const isERPCategoryName = (categoryName: string): boolean =>
    ERP_CATEGORY_NAMES.some(erpName =>
      categoryName.startsWith(erpName) || categoryName.includes(erpName)
    );

  const isERPCategory = (category: EmissionCategory): boolean =>
    isERPCategoryName(category.categoryName);

  // ── Event handlers ─────────────────────────────────────────────────────────
  const handleViewActivities = (category: EmissionCategory, acts: Activity[]) => {
    setSelectedCategory({ category, activities: acts });
    setModalVisible(true);
  };

  const handleCloseModal = () => {
    setModalVisible(false);
    setSelectedCategory(null);
  };

  const handleAddActivity = (category: EmissionCategory) => {
    if (selectedLocation === 'all') {
      message.warning(t('activities.selectLocationFirst'));
      return;
    }
    if (isERPCategory(category)) {
      Modal.warning({
        title: t('activities.cannotInput'),
        content: t('activities.erpCategoryWarning'),
      });
      return;
    }
    setSelectedCategoryForInput(category);
    if (!localStorage.getItem('token')) {
      setShowLoginModal(true);
      return;
    }
    setActivityModalOpen(true);
  };

  const handleLoginSuccess = () => {
    setShowLoginModal(false);
    if (pendingExportActivity) {
      handleExportDetail(pendingExportActivity);
      setPendingExportActivity(null);
    } else {
      setActivityModalOpen(true);
    }
  };

  const handleExportDetail = async (activity: Activity) => {
    const supportedExportIds = [3, 5, 6, 7, 8, 16, 17, 18, 19, 20, 21, 22, 23, 24];
    if (!supportedExportIds.includes(activity.categoryId)) {
      message.warning(t('activities.exportNotSupported'));
      return;
    }
    if (!activity.locationId) {
      message.error(t('activities.locationNotFound'));
      return;
    }
    const token = localStorage.getItem('token');
    if (!token) {
      setPendingExportActivity(activity);
      setShowLoginModal(true);
      return;
    }
    try {
      message.loading({ content: t('activities.exportingExcel'), key: 'export' });
      const exportEndpoint = ENDPOINT_MAP[activity.categoryId] || 'export-lpg-detail';
      const filePrefix = FILE_PREFIX_MAP[activity.categoryId] || 'Unknown';
      const response = await fetch(
        `${API_BASE_URL}/sync/${exportEndpoint}?year=${activity.year}&month=${activity.month}&locationId=${activity.locationId}`,
        { method: 'GET', headers: { Authorization: `Bearer ${token}` } }
      );
      if (!response.ok) {
        if (response.status === 401) {
          message.error({ content: t('activities.sessionExpired'), key: 'export' });
          setPendingExportActivity(activity);
          setShowLoginModal(true);
          return;
        }
        const errorData = await response.json().catch(() => ({ message: t('activities.exportError') }));
        throw new Error(errorData.message || t('activities.exportError'));
      }
      const blob = await response.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      const loc = locations.find(l => l.locationId === activity.locationId);
      const locationCode = loc ? loc.locationCode : 'Unknown';
      a.download = `Chi_tiet_phat_thai_${filePrefix}_Thang_${activity.month}_${activity.year}_${locationCode}.xlsx`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);
      message.success({ content: t('activities.exportSuccess'), key: 'export' });
    } catch (error: unknown) {
      const errorMessage = error instanceof Error ? error.message : t('activities.exportError');
      message.error({ content: errorMessage, key: 'export' });
    }
  };

  const handleExportCategoryExcel = async () => {
    if (!selectedCategory || !selectedCategory.activities.length) {
      message.warning('Không có dữ liệu để xuất');
      return;
    }
    // Dynamically import xlsx to avoid bundle bloat
    const XLSX = await import('xlsx');
    try {
      message.loading({ content: 'Đang xuất Excel...', key: 'export-category' });
      const sortedActivities = [...selectedCategory.activities].sort((a, b) => {
        if (a.year !== b.year) return a.year - b.year;
        return a.month - b.month;
      });
      const totalQuantity = sortedActivities.reduce((sum, act) => sum + (act.quantity || 0), 0);
      const totalCO2e = sortedActivities.reduce((sum, act) => sum + (act.CO2e || 0), 0);
      const unit = sortedActivities[0]?.unit || '';
      const htmlTable = `
        <html><head><meta charset="utf-8"><style>
          table{border-collapse:collapse;width:100%;font-family:Arial,sans-serif}
          th,td{border:1px solid black;padding:8px;text-align:left}
          th{background-color:#4472C4;color:white;font-weight:bold;text-align:center}
          .title{background-color:#D9D9D9;font-weight:bold;font-size:14pt;text-align:center;padding:10px}
          .summary{font-weight:bold;padding:5px}
          .number{text-align:right}
        </style></head><body>
        <table>
          <tr><td colspan="6" class="title">CHI TIẾT HOẠT ĐỘNG - ${translateCategoryName(selectedCategory.category.categoryName)}</td></tr>
          <tr><td colspan="6"></td></tr>
          <tr><td colspan="6" class="summary">Tổng số hoạt động: ${sortedActivities.length}</td></tr>
          <tr><td colspan="6" class="summary">Tổng khối lượng: ${totalQuantity.toLocaleString('vi-VN', { maximumFractionDigits: 2 })} ${unit}</td></tr>
          <tr><td colspan="6" class="summary">Tổng phát thải: ${totalCO2e.toLocaleString('vi-VN', { maximumFractionDigits: 2 })} tCO₂e</td></tr>
          <tr><td colspan="6"></td></tr>
          <tr><th>Tháng</th><th>Năm</th><th>Địa điểm</th><th>Khối lượng</th><th>Đơn vị</th><th>CO₂e (tấn)</th></tr>
          ${sortedActivities.map(act => `
            <tr>
              <td style="text-align:center">${act.month}</td>
              <td style="text-align:center">${act.year}</td>
              <td>${act.locationName || ''}</td>
              <td class="number">${(act.quantity || 0).toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</td>
              <td style="text-align:center">${act.unit || ''}</td>
              <td class="number">${(act.CO2e || 0).toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</td>
            </tr>`).join('')}
        </table></body></html>`;
      const wb = XLSX.read(htmlTable, { type: 'string', cellStyles: true });
      const ws = wb.Sheets[wb.SheetNames[0]];
      ws['!cols'] = [{ wch: 10 }, { wch: 10 }, { wch: 20 }, { wch: 15 }, { wch: 12 }, { wch: 15 }];
      const ghgCode = selectedCategory.category.categoryName.match(/\[([^\]]+)\]/)?.[1] || 'Category';
      let locationName = 'TatCa';
      if (selectedLocation !== 'all') {
        const loc = locations.find(l => l.locationId === selectedLocation);
        locationName = loc
          ? loc.locationName
              .normalize('NFD')
              .replace(/[\u0300-\u036f]/g, '')
              .replace(/[đĐ]/g, 'd')
              .replace(/\s+/g, '')
          : 'Unknown';
      }
      const monthName = selectedMonth === 'all' ? 'TatCa' : `Thang${selectedMonth}`;
      XLSX.writeFile(wb, `${ghgCode}_${monthName}_${selectedYear}_${locationName}.xlsx`);
      message.success({ content: 'Xuất Excel thành công!', key: 'export-category' });
    } catch (error: unknown) {
      const errorMessage = error instanceof Error ? error.message : 'Lỗi không xác định';
      message.error({ content: 'Lỗi khi xuất Excel: ' + errorMessage, key: 'export-category' });
    }
  };

  const handleEditActivity = (activity: Activity) => {
    if (!user) { setShowLoginModal(true); return; }
    if (isERPCategoryName(activity.categoryName)) {
      Modal.warning({ title: t('activities.cannotEdit'), content: t('activities.erpCategoryWarning') });
      return;
    }
    setEditingActivity(activity);
    setActivityModalOpen(true);
  };

  const handleDeleteActivity = (activityId: number) => {
    if (!user) { setShowLoginModal(true); return; }
    Modal.confirm({
      title: t('activities.confirmDelete'),
      content: t('activities.deleteWarning'),
      okText: t('common.confirm'),
      cancelText: t('common.cancel'),
      okButtonProps: { danger: true },
      onOk: async () => {
        try {
          await apiService.deleteActivity(activityId);
          message.success(t('activities.deleteSuccess'));
          await queryClient.invalidateQueries({ queryKey: ['activities'] });
          if (selectedCategory) {
            setSelectedCategory({
              ...selectedCategory,
              activities: selectedCategory.activities.filter(act => act.activityId !== activityId),
            });
          }
        } catch (error: unknown) {
          const errorMessage = error instanceof Error ? error.message : t('activities.deleteError');
          message.error(errorMessage);
        }
      },
    });
  };

  const handleActivityModalClose = () => {
    setActivityModalOpen(false);
    setSelectedCategoryForInput(null);
    setEditingActivity(null);
  };

  const handleActivityUpdated = (updatedActivity: Activity) => {
    setEditingActivity(updatedActivity);
  };

  return {
    selectedYear, setSelectedYear,
    selectedMonth, setSelectedMonth,
    selectedLocation, setSelectedLocation,
    modalVisible, selectedCategory,
    activityModalOpen, selectedCategoryForInput,
    showLoginModal, setShowLoginModal,
    editingActivity,
    locations, filteredScopes, activities, isLoading,
    emissionsByScope, activitiesByScopeAndCategory,
    translateLocationName, translateScopeName, translateCategoryName,
    extractGHGCode, formatQuantityWithUnit, getScopeColor,
    isERPCategory, isERPCategoryName,
    handleViewActivities, handleCloseModal, handleAddActivity,
    handleLoginSuccess, handleEditActivity, handleDeleteActivity,
    handleActivityModalClose, handleActivityUpdated,
    handleExportDetail, handleExportCategoryExcel,
  };
}
