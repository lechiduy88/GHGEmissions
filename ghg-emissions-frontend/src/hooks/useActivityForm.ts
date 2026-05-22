import { useEffect, useState } from 'react';
import { Form, Modal, message } from 'antd';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiService } from '../services/apiService';
import * as XLSX from 'xlsx';
import type { Activity, CreateActivityRequest, ImportExcelActivityDto } from '../types/Activity';
import type { EmissionCategory } from '../types/EmissionCategory';
import type { Fuel, DataSource } from '../types';

interface ExcelRow {
  Date?: string;
  Vehicle?: string;
  FuelType?: string;
  Quantity: number;
}

interface ExcelSheet {
  SheetName: string;
  Rows: ExcelRow[];
}

interface UseActivityFormParams {
  open: boolean;
  onClose: () => void;
  scopeId?: number;
  activity?: Activity;
  defaultYear?: number;
  defaultLocation?: number | string;
  onActivityUpdated?: (updatedActivity: Activity) => void;
}

export const useActivityForm = ({
  open,
  onClose,
  scopeId,
  activity,
  defaultYear,
  defaultLocation,
  onActivityUpdated,
}: UseActivityFormParams) => {
  const { t } = useTranslation();
  const [form] = Form.useForm();
  const queryClient = useQueryClient();
  const [selectedFuelUnit, setSelectedFuelUnit] = useState<string>('');
  const [excelData, setExcelData] = useState<ExcelSheet[]>([]);
  const [isExcelImport, setIsExcelImport] = useState<boolean>(false);
  const [excelFile, setExcelFile] = useState<{ base64: string; fileName: string } | null>(null);

  // Fetch data for dropdowns
  const { data: categories = [] } = useQuery<EmissionCategory[]>({
    queryKey: ['emissionCategories'],
    queryFn: () => apiService.getEmissionCategories(),
  });

  const { data: fuels = [] } = useQuery<Fuel[]>({
    queryKey: ['fuels'],
    queryFn: () => apiService.getFuels(),
  });

  const { data: dataSources = [] } = useQuery<DataSource[]>({
    queryKey: ['dataSources'],
    queryFn: () => apiService.getDataSources(),
  });

  // Filter categories
  const filteredCategories = categories.filter((c: EmissionCategory) => {
    if (scopeId && !activity) {
      return c.categoryId === scopeId;
    }
    return true;
  });

  const isWastewater = filteredCategories.some((c: EmissionCategory) => 
    c.categoryId === scopeId && c.categoryName.includes('[GHG-1-09]')
  );
  
  const isFireExtinguisher = filteredCategories.some((c: EmissionCategory) => 
    c.categoryId === scopeId && c.categoryName.includes('[GHG-1-12]')
  );

  const isRefrigerant = filteredCategories.some((c: EmissionCategory) => 
    c.categoryId === scopeId && c.categoryName.includes('[GHG-1-10]')
  );

  // Check if this category supports Excel import
  const supportsExcelImport = filteredCategories.some((c: EmissionCategory) => 
    c.categoryId === scopeId && (
      c.categoryName.includes('[GHG-1-05]') || // Gasoline
      c.categoryName.includes('[GHG-1-14]') || // Transport outbound
      c.categoryName.includes('[GHG-1-15]')    // Transport inbound
    )
  );

  // Get default fuel for category
  const getDefaultFuelForCategory = (categoryId: number) => {
    const category = categories.find((c: EmissionCategory) => c.categoryId === categoryId);
    if (!category) return null;
    
    const categoryName = category.categoryName;
    
    if (categoryName.includes('[GHG-1-02B]')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Diesel') || f.fuelName.includes('Dầu'));
    } else if (categoryName.includes('[GHG-1-09]')) {
      return { fuelId: 26, fuelName: 'Nước thải sinh hoạt', unit: 'người' } as Fuel;
    } else if (categoryName.includes('[GHG-1-10]')) {
      return { fuelId: 9, fuelName: 'Môi chất lạnh', unit: 'kg' } as Fuel;
    } else if (categoryName.includes('[GHG-1-12]')) {
      return { fuelId: 12, fuelName: 'CO2', unit: 'bình' } as Fuel;
    } else if (categoryName.includes('[GHG-1-13]')) {
      return { fuelId: 15, fuelName: 'Điện', unit: 'kWh' } as Fuel;
    } else if (categoryName.includes('[GHG-1-14]')) {
      return { fuelId: 16, fuelName: 'KM', unit: 'km' } as Fuel;
    } else if (categoryName.includes('[GHG-1-15]')) {
      return { fuelId: 16, fuelName: 'KM', unit: 'km' } as Fuel;
    } else if (categoryName.includes('LPG')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('LPG'));
    } else if (categoryName.includes('Diesel')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Diesel'));
    } else if (categoryName.includes('Xăng') || categoryName.includes('Gasoline')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Xăng') || f.fuelName.includes('Gasoline'));
    } else if (categoryName.includes('Điện')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Điện'));
    } else if (categoryName.includes('C2H2') || categoryName.includes('Acetylen')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('C2H2') || f.fuelName.includes('Acetylen'));
    } else if (categoryName.includes('CO2')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('CO2'));
    } else if (categoryName.includes('Thép')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Thép'));
    } else if (categoryName.includes('Nhôm')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Nhôm'));
    } else if (categoryName.includes('Nhựa PVC nguyên liệu')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('PVC'));
    } else if (categoryName.includes('Nhựa PVC') && !categoryName.includes('nguyên liệu')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('PVC'));
    } else if (categoryName.includes('Nhựa PE')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('PE'));
    } else if (categoryName.includes('Phân bón')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Phân bón'));
    } else if (categoryName.includes('Sơn')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Sơn'));
    } else if (categoryName.includes('Axit')) {
      return fuels.find((f: Fuel) => f.fuelName.includes('Axit') || f.fuelName.includes('H2SO4'));
    }
    
    return null;
  };

  // Create/Update mutation
  const mutation = useMutation<Activity, Error, Record<string, any>>({
    mutationFn: (values: Record<string, any>) => {
      if (activity) {
        return apiService.updateActivity(activity.activityId, values as any);
      }
      return apiService.createActivity(values as CreateActivityRequest);
    },
    onSuccess: async (updatedActivity) => {
      await queryClient.invalidateQueries({ queryKey: ['activities'], refetchType: 'active' });
      if (activity && updatedActivity && onActivityUpdated) {
        onActivityUpdated(updatedActivity);
      }
    },
    onError: (error: any) => {
      let errorMessage = t('common.error');
      if (error.response?.data) {
        const data = error.response.data;
        if (data.errors) {
          const errorMessages: string[] = [];
          Object.keys(data.errors).forEach(key => {
            const messages = data.errors[key];
            if (Array.isArray(messages)) {
              errorMessages.push(...messages);
            }
          });
          if (errorMessages.length > 0) {
            errorMessage = errorMessages.join(', ');
          }
        } else if (data.message) {
          errorMessage = data.message;
        }
      }
      message.error(errorMessage, 5);
    },
  });

  useEffect(() => {
    if (open) {
      form.resetFields();
      setExcelData([]);
      setIsExcelImport(false);
      
      if (activity) {
        const initialValues: Record<string, any> = {
          dataSourceId: activity.dataSourceId,
          month: activity.month,
          categoryId: activity.categoryId,
          fuelId: activity.fuelId,
          sourceName: activity.sourceName,
          equipmentName: activity.equipmentName,
          quantity: activity.quantity,
        };
        
        const fuel = fuels.find((f: Fuel) => f.fuelId === activity.fuelId);
        if (fuel) {
          setSelectedFuelUnit(fuel.unit || '');
        }
        
        form.setFieldsValue(initialValues);
      } else {
        const initialValues: Record<string, any> = {
          dataSourceId: 2,
          month: 1,
        };
        
        if (scopeId) {
          initialValues.categoryId = scopeId;
          const defaultFuel = getDefaultFuelForCategory(scopeId);
          if (defaultFuel) {
            initialValues.fuelId = defaultFuel.fuelId;
            setSelectedFuelUnit(defaultFuel.unit || '');
          }
        }
        
        form.setFieldsValue(initialValues);
      }
    }
  }, [open, scopeId, activity, form, categories, fuels]);

  const handleSubmit = async () => {
    try {
      const token = localStorage.getItem('token');
      if (!token) {
        message.error(t('activities.messages.loginRequired'));
        return;
      }
      
      if (!defaultLocation || defaultLocation === 'all') {
        message.error(t('activities.messages.selectLocationFirst'));
        return;
      }
      
      const values = await form.validateFields();
      const category = categories.find((c: EmissionCategory) => c.categoryId === (scopeId || values.categoryId));
      const isGasoline = category?.categoryName.includes('[GHG-1-05]');
      const isDieselGenerator = category?.categoryName.includes('[GHG-1-02B]');
      const isTransport = category?.categoryName.includes('[GHG-1-14]');
      const isTransport15 = category?.categoryName.includes('[GHG-1-15]');
      const isElectricity = category?.categoryName.includes('[GHG-1-13]');
      
      const year = defaultYear || new Date().getFullYear();
      
      // Handle Excel import
      if (isExcelImport && excelData.length > 0 && (isGasoline || isTransport || isTransport15)) {
        try {
          const payload: ImportExcelActivityDto = {
            CategoryId: scopeId || values.categoryId,
            Year: year,
            Month: values.month,
            LocationId: defaultLocation !== 'all' ? defaultLocation as number : undefined,
            DataSourceId: values.dataSourceId,
            Sheets: excelData,
            ExcelFileBase64: excelFile?.base64,
            ExcelFileName: excelFile?.fileName,
          };
          
          const response = await apiService.importExcelActivities(payload);
          const successMsg = response?.message || 'Đã lưu thành công';
          message.success(successMsg);
          
          await queryClient.invalidateQueries({ queryKey: ['activities'] });
          
          form.resetFields();
          setExcelData([]);
          setIsExcelImport(false);
          setExcelFile(null);
          onClose();
          return;
        } catch (error: any) {
          const errorMsg = error.response?.data?.message || t('activities.messages.excelProcessError');
          message.error(errorMsg);
          return;
        }
      }
      
      let calculatedCO2e = undefined;
      let finalQuantity = values.quantity || 0;
      
      if (isFireExtinguisher) {
        const cylinder3kg = values.cylinder3kg || { total: 0, used: 0 };
        const cylinder24kg = values.cylinder24kg || { total: 0, used: 0 };
        const cylinder45kg = values.cylinder45kg || { total: 0, used: 0 };
        
        const cylinders = [
          { name: '3kg', weight: 3, fuelId: 12, data: cylinder3kg },
          { name: '24kg', weight: 24, fuelId: 13, data: cylinder24kg },
          { name: '45kg', weight: 45, fuelId: 14, data: cylinder45kg }
        ];
        
        let createdCount = 0;
        
        for (const cylinder of cylinders) {
          if (cylinder.data.total > 0) {
            const payload: CreateActivityRequest = {
              sourceName: `${category?.categoryName} - ${t('activities.types.cylinder')} ${cylinder.name}`,
              categoryId: scopeId || values.categoryId,
              fuelId: cylinder.fuelId,
              quantity: cylinder.data.total,
              totalBottles: cylinder.data.total,
              usedBottles: cylinder.data.used,
              month: values.month,
              year: year,
              dataSourceId: values.dataSourceId,
              equipmentName: `${t('activities.types.cylinder')} ${cylinder.name}`,
              locationId: defaultLocation !== 'all' ? defaultLocation as number : undefined
            };
            
            await mutation.mutateAsync(payload);
            createdCount++;
          }
        }
        
        if (createdCount > 0) {
          message.success(t('activities.messages.fireExtinguisherCreated', { count: createdCount, month: values.month, year }));
        } else {
          message.warning(t('activities.messages.noCylindersEntered'));
        }
        
        form.resetFields();
        onClose();
        return;
      }
      else if (isRefrigerant) {
        const r22 = values.r22 || 0;
        const r410a = values.r410a || 0;
        const r32 = values.r32 || 0;
        const r407c = values.r407c || 0;
        const r134a = values.r134a || 0;
        
        if (r22 === 0 && r410a === 0 && r32 === 0 && r407c === 0 && r134a === 0) {
          message.error(t('activities.messages.refrigerantRequired'));
          return;
        }
        
        const refrigerants = [
          { name: 'R22', quantity: r22, gwp: 1960, fuelId: 7 },
          { name: 'R410A', quantity: r410a, gwp: 2256, fuelId: 8 },
          { name: 'R32', quantity: r32, gwp: 771, fuelId: 9 },
          { name: 'R407C', quantity: r407c, gwp: 1907.93, fuelId: 10 },
          { name: 'R134a', quantity: r134a, gwp: 1530, fuelId: 11 }
        ];
        
        let createdCount = 0;
        
        for (const refrigerant of refrigerants) {
          if (refrigerant.quantity > 0) {
            const co2e = refrigerant.quantity * refrigerant.gwp / 1000;
            
            const payload: CreateActivityRequest = {
              sourceName: `${category?.categoryName} - ${refrigerant.name}`,
              categoryId: scopeId || values.categoryId,
              fuelId: refrigerant.fuelId,
              quantity: refrigerant.quantity,
              month: values.month,
              year: year,
              dataSourceId: values.dataSourceId,
              equipmentName: `${t('activities.types.refrigerant')} ${refrigerant.name}`,
              locationId: defaultLocation !== 'all' ? defaultLocation as number : undefined,
              CO2eq: co2e
            };
            
            await mutation.mutateAsync(payload);
            createdCount++;
          }
        }
        
        if (createdCount > 0) {
          message.success(t('activities.messages.refrigerantCreated', { count: createdCount, month: values.month, year }));
        } else {
          message.warning(t('activities.messages.noRefrigerantEntered'));
        }
        
        form.resetFields();
        onClose();
        return;
      }
      else if (isWastewater) {
        const nonKTXEmployees = values.nonKTX || 0;
        const ktxEmployees = values.ktx || 0;
        const workingDays = values.workingDays || 22;
        const ktxDays = values.ktxDays || 31;
        
        const payload: CreateActivityRequest = {
          sourceName: `${category?.categoryName}`,
          categoryId: scopeId || values.categoryId,
          fuelId: 26,
          quantity: nonKTXEmployees + ktxEmployees,
          month: values.month,
          year: year,
          dataSourceId: values.dataSourceId,
          equipmentName: t('activities.types.wastewater'),
          locationId: defaultLocation !== 'all' ? defaultLocation as number : undefined,
          NvKhongKTX: nonKTXEmployees,
          NvOKTX: ktxEmployees,
          NgayLamViec: workingDays,
          NgayOKTX: ktxDays
        };
        
        await mutation.mutateAsync(payload);
        
        message.success(t('activities.messages.activityCreated', { month: values.month, year }));
        form.resetFields();
        onClose();
        return;
      }
      else if (isGasoline) {
        const liters = finalQuantity;
        const co2 = liters * 0.73 * 44.3 / 1000000 * 69300 / 1000;
        const ch4 = liters * 0.73 * 44.3 / 1000000 * 33 / 1000;
        const n2o = liters * 0.73 * 44.3 / 1000000 * 3.2 / 1000;
        calculatedCO2e = co2 + ch4 * 27.9 + n2o * 273;
      }
      else if (isDieselGenerator) {
        const liters = finalQuantity;
        const co2 = liters * 0.84 * 43 / 1000000 * 74100 / 1000;
        const ch4 = liters * 0.84 * 43 / 1000000 * 3 / 1000;
        const n2o = liters * 0.84 * 43 / 1000000 * 0.6 / 1000;
        calculatedCO2e = co2 + ch4 * 27.9 + n2o * 273;
      }
      else if (isTransport) {
        const distance = finalQuantity;
        calculatedCO2e = distance * 0.25561 / 1000;
      }
      else if (isTransport15) {
        const distance = finalQuantity;
        calculatedCO2e = distance * 0.70603 / 1000;
      }
      else if (isElectricity) {
        const kWh = finalQuantity;
        calculatedCO2e = kWh * 0.6592 / 1000;
      }
      
      const payload: CreateActivityRequest = {
        sourceName: category?.categoryName || t('activities.modal.manualEntry'),
        categoryId: scopeId || values.categoryId,
        fuelId: values.fuelId || form.getFieldValue('fuelId'),
        quantity: finalQuantity,
        month: values.month,
        year: year,
        dataSourceId: values.dataSourceId,
        equipmentName: category?.categoryName || t('activities.modal.manualEntry'),
        locationId: defaultLocation !== 'all' ? defaultLocation as number : undefined,
      };
      
      if (calculatedCO2e !== undefined) {
        payload.CO2eq = calculatedCO2e;
      }
      
      await mutation.mutateAsync(payload);
      
      if (activity) {
        message.success(t('activities.messages.activityUpdated'));
      } else {
        message.success(t('activities.messages.activityCreated', { month: values.month, year }));
        form.resetFields();
        onClose();
      }
    } catch (error) {
      console.error('Submit error:', error);
    }
  };

  const handleExcelUpload = (file: File) => {
    const reader = new FileReader();
    reader.onload = (e) => {
      try {
        const data = new Uint8Array(e.target?.result as ArrayBuffer);
        let binary = '';
        const len = data.byteLength;
        for (let i = 0; i < len; i++) {
          binary += String.fromCharCode(data[i]);
        }
        const base64 = btoa(binary);
        setExcelFile({ base64, fileName: file.name });
        
        const workbook = XLSX.read(data, { type: 'array' });
        const selectedMonth = form.getFieldValue('month');
        if (!selectedMonth) {
          message.error('Vui lòng chọn tháng trước khi nhập Excel');
          return;
        }
        
        const sheetName = findSheetForMonth(workbook, selectedMonth);
        
        if (!sheetName) {
          if (workbook.SheetNames.length === 1) {
            const singleSheet = workbook.SheetNames[0];
            Modal.confirm({
              title: 'Xác nhận nhập dữ liệu',
              content: `File chỉ có 1 sheet "${singleSheet}". Bạn có muốn nhập dữ liệu này cho Tháng ${selectedMonth}?`,
              onOk: () => {
                processSheet(workbook, singleSheet);
              },
              okText: 'Đồng ý',
              cancelText: 'Hủy'
            });
          } else {
            message.error(`Không tìm thấy sheet cho Tháng ${selectedMonth}. Vui lòng đặt tên sheet là: T${selectedMonth}, Thang${selectedMonth}, hoặc Month${selectedMonth}`);
          }
          return;
        }
        
        processSheet(workbook, sheetName);
      } catch (error) {
        console.error('Excel import error:', error);
        message.error(t('activities.messages.excelImportError'));
      }
    };
    reader.readAsArrayBuffer(file);
    return false;
  };

  const findSheetForMonth = (workbook: XLSX.WorkBook, month: number): string | null => {
    const monthStr = String(month);
    const patterns = [
      `T${monthStr}`,
      `T${monthStr.padStart(2, '0')}`,
      `Thang${monthStr}`,
      `Thang ${monthStr}`,
      `Thang${monthStr.padStart(2, '0')}`,
      `Month${monthStr}`,
      `Month ${monthStr}`,
      `Month${monthStr.padStart(2, '0')}`,
    ];
    
    const monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    const monthFullNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
    
    if (month >= 1 && month <= 12) {
      patterns.push(monthNames[month - 1]);
      patterns.push(monthFullNames[month - 1]);
    }
    
    for (const pattern of patterns) {
      const found = workbook.SheetNames.find((name: string) => 
        name.toLowerCase().trim() === pattern.toLowerCase()
      );
      if (found) {
        return found;
      }
    }
    return null;
  };

  const processSheet = (workbook: XLSX.WorkBook, sheetName: string) => {
    try {
      const worksheet = workbook.Sheets[sheetName];
      const jsonData: unknown[][] = XLSX.utils.sheet_to_json(worksheet, { header: 1, defval: null });
      
      let headerRowIndex = -1;
      for (let i = 0; i < Math.min(jsonData.length, 20); i++) {
        const row = jsonData[i] as unknown[];
        if (!row || row.length === 0) continue;
        
        const rowStr = row.map((cell: unknown) => {
          if (cell === null || cell === undefined) return '';
          return String(cell).toLowerCase().trim().normalize('NFC');
        }).join('|');
        
        const hasDate = rowStr.includes('ngày') || rowStr.includes('ngay') || rowStr.includes('date') || rowStr.includes('tháng');
        const hasQuantity = rowStr.includes('lượng') || rowStr.includes('luong') || rowStr.includes('sl') || rowStr.includes('quantity');
        const hasDistance = rowStr.includes('quãng đường') || rowStr.includes('quang duong') || rowStr.includes('khoảng cách') || (rowStr.includes('km') && rowStr.includes('đường'));
        const hasTrips = rowStr.includes('số chuyến') || rowStr.includes('so chuyen') || rowStr.includes('chuyến') || rowStr.includes('chuyen');
        
        if ((hasDate && hasQuantity) || (hasDistance && hasTrips) || (hasDate && hasDistance)) {
          headerRowIndex = i;
          break;
        }
      }
      
      if (headerRowIndex === -1) {
        message.error(`Sheet "${sheetName}": Không tìm thấy dòng tiêu đề. Vui lòng kiểm tra cấu trúc file Excel.`);
        return;
      }
      
      const headerRow = jsonData[headerRowIndex] as unknown[];
      let dateCol = -1;
      let vehicleCol = -1;
      let fuelTypeCol = -1;
      let quantityCol = -1;
      let distanceCol = -1;
      let tripsCol = -1;
      
      for (let i = 0; i < headerRow.length; i++) {
        const cell = headerRow[i];
        if (cell === null || cell === undefined) continue;
        
        const cellStr = String(cell).toLowerCase().trim().normalize('NFC');
        const cellStrNoSpace = cellStr.replace(/\s+/g, '');
        
        if (cellStr.includes('ngày') || cellStr.includes('ngay') || cellStr.includes('date')) {
          dateCol = i;
        }
        if (cellStr.includes('số xe') || cellStr.includes('so xe') || cellStr.includes('xe') || cellStr.includes('vehicle')) {
          vehicleCol = i;
        }
        if (cellStr.includes('tên hàng') || cellStr.includes('ten hang') || cellStr.includes('hàng') || cellStr.includes('hang') || cellStr.includes('fuel')) {
          fuelTypeCol = i;
        }
        if (cellStr.includes('số lượng') || cellStr.includes('so luong') || cellStrNoSpace.includes('sốlượng') || cellStrNoSpace.includes('soluong') || cellStr.includes('lượng') || cellStr.includes('luong') || cellStr === 'sl' || cellStr.includes('quantity')) {
          quantityCol = i;
        }
        if (cellStr.includes('quãng đường') || cellStr.includes('quang duong') || cellStr.includes('khoảng cách') || cellStr.includes('khoang cach')) {
          distanceCol = i;
        } else if (distanceCol === -1 && cellStr.includes('km') && !cellStr.includes('lít') && !cellStr.includes('hệ số') && !cellStr.includes('he so')) {
          distanceCol = i;
        }
        if (cellStr.includes('số chuyến') || cellStr.includes('so chuyen') || cellStr.includes('chuyến') || cellStr.includes('chuyen') || cellStr.includes('trips')) {
          tripsCol = i;
        }
      }
      
      const isTransportCategory = distanceCol >= 0 && tripsCol >= 0;
      
      if (quantityCol === -1 && !isTransportCategory) {
        message.error(`Sheet "${sheetName}": Không tìm thấy cột dữ liệu cần thiết. Vui lòng kiểm tra file Excel.`);
        return;
      }
      
      const rows: ExcelRow[] = [];
      const dataStartRow = headerRowIndex + 1;
      
      for (let i = dataStartRow; i < jsonData.length; i++) {
        const row = jsonData[i] as unknown[];
        if (!row || row.length === 0) continue;
        
        const rowStr = row.map((cell: unknown) => String(cell || '').toUpperCase()).join('|');
        if (rowStr.includes('TỔNG') || rowStr.includes('TOTAL')) {
          break;
        }
        
        let finalQuantity = 0;
        
        if (isTransportCategory && tripsCol >= 0 && distanceCol >= 0) {
          const trips = row[tripsCol];
          const distance = row[distanceCol];
          if (trips !== null && trips !== undefined && distance !== null && distance !== undefined && !isNaN(parseFloat(String(trips))) && !isNaN(parseFloat(String(distance)))) {
            finalQuantity = parseFloat(String(trips)) * parseFloat(String(distance));
          }
        } else if (quantityCol >= 0) {
          const quantity = row[quantityCol];
          if (quantity !== null && quantity !== undefined && !isNaN(parseFloat(String(quantity)))) {
            finalQuantity = parseFloat(String(quantity));
          }
        }
        
        if (finalQuantity > 0) {
          rows.push({
            Date: dateCol >= 0 && row[dateCol] ? String(row[dateCol]) : undefined,
            Vehicle: vehicleCol >= 0 && row[vehicleCol] ? String(row[vehicleCol]) : undefined,
            FuelType: fuelTypeCol >= 0 && row[fuelTypeCol] ? String(row[fuelTypeCol]) : undefined,
            Quantity: finalQuantity,
          });
        }
      }
      
      if (rows.length === 0) {
        message.error(`Sheet "${sheetName}": Không tìm thấy dữ liệu hợp lệ.`);
        return;
      }
      
      const totalQuantity = rows.reduce((sum, row) => sum + row.Quantity, 0);
      const category = categories.find((c: EmissionCategory) => c.categoryId === scopeId);
      const isTransport = category?.categoryName.includes('[GHG-1-14]') || category?.categoryName.includes('[GHG-1-15]');
      const unit = isTransport ? 'km' : 'lít';
      
      const sheetData = [{
        SheetName: sheetName,
        Rows: rows,
      }];
      
      setExcelData(sheetData);
      setIsExcelImport(true);
      message.success(`Đã nhập thành công từ sheet "${sheetName}": ${totalQuantity.toFixed(2)} ${unit} (${rows.length} dòng)`);
    } catch (error) {
      console.error('Sheet processing error:', error);
      message.error(`Lỗi khi xử lý sheet "${sheetName}": ${error}`);
    }
  };

  const translateCategoryName = (categoryName: string) => {
    const ghgCodeMatch = categoryName.match(/\[GHG-[^\]]+\]/);
    const ghgCode = ghgCodeMatch ? ghgCodeMatch[0] : '';
    
    if (categoryName.includes('Thép nguyên liệu')) {
      return `${ghgCode} ${t('activities.categoryNames.steel')}`;
    } else if (categoryName.includes('Nhôm') && !categoryName.includes('Lò nung')) {
      return `${ghgCode} ${t('activities.categoryNames.aluminum')}`;
    } else if (categoryName.includes('Thuê xe nhập hàng')) {
      return `${ghgCode} ${t('activities.categoryNames.transportInbound')}`;
    } else if (categoryName.includes('Thuê xe giao hàng')) {
      return `${ghgCode} ${t('activities.categoryNames.transportOutbound')}`;
    } else if (categoryName.includes('Sơn bột')) {
      return `${ghgCode} ${t('activities.categoryNames.paintPowder')}`;
    } else if (categoryName.includes('Sơn nước')) {
      return `${ghgCode} ${t('activities.categoryNames.paintWater')}`;
    } else if (categoryName.includes('Thép khác')) {
      return `${ghgCode} ${t('activities.categoryNames.steelOther')}`;
    } else if (categoryName.includes('Nhựa PVC nguyên liệu')) {
      return `${ghgCode} ${t('activities.categoryNames.pvcRaw')}`;
    } else if (categoryName.includes('Nhựa PVC') && !categoryName.includes('nguyên liệu')) {
      return `${ghgCode} ${t('activities.categoryNames.pvc')}`;
    } else if (categoryName.includes('Nhựa PE')) {
      return `${ghgCode} ${t('activities.categoryNames.pe')}`;
    } else if (categoryName.includes('Phân bón')) {
      return `${ghgCode} ${t('activities.categoryNames.fertilizer')}`;
    } else if (categoryName.includes('Axit')) {
      return `${ghgCode} ${t('activities.categoryNames.acid')}`;
    } else if (categoryName.includes('Sấy sơn, Lò nung nhôm')) {
      return `${ghgCode} ${t('activities.categoryNames.lpg')}`;
    } else if (categoryName.includes('Hàn C2H2')) {
      return `${ghgCode} ${t('activities.categoryNames.c2h2')}`;
    } else if (categoryName.includes('Xe tải')) {
      return `${ghgCode} ${t('activities.categoryNames.dieselTruck')}`;
    } else if (categoryName.includes('Xe nâng')) {
      return `${ghgCode} ${t('activities.categoryNames.dieselForklift')}`;
    } else if (categoryName.includes('Hàn CO2')) {
      return `${ghgCode} ${t('activities.categoryNames.co2Gas')}`;
    } else if (categoryName.includes('Xe con')) {
      return `${ghgCode} ${t('activities.categoryNames.gasoline')}`;
    } else if (categoryName.includes('Máy phát điện')) {
      return `${ghgCode} ${t('activities.categoryNames.dieselGenerator')}`;
    } else if (categoryName.includes('Bình chữa cháy')) {
      return `${ghgCode} ${t('activities.categoryNames.fireExtinguisher')}`;
    } else if (categoryName.includes('Điều hòa') || categoryName.includes('Môi chất lạnh')) {
      return `${ghgCode} ${t('activities.categoryNames.refrigerant')}`;
    } else if (categoryName.includes('Nước thải')) {
      return `${ghgCode} ${t('activities.categoryNames.wastewater')}`;
    } else if (categoryName.includes('Tiêu thụ điện')) {
      return `${ghgCode} ${t('activities.categoryNames.electricity')}`;
    } else if (categoryName.includes('Lò nung nhôm') && categoryName.includes('Diesel')) {
      return `${ghgCode} ${t('activities.categoryNames.aluminumFurnace')}`;
    } else if (categoryName.includes('WD-40') || categoryName.includes('chống rỉ')) {
      return `${ghgCode} ${t('activities.categoryNames.wd40')}`;
    }
    
    return categoryName;
  };

  return {
    form,
    t,
    categories,
    fuels,
    dataSources,
    filteredCategories,
    isExcelImport,
    setIsExcelImport,
    excelData,
    excelFile,
    selectedFuelUnit,
    isPending: mutation.isPending,
    isWastewater,
    isFireExtinguisher,
    isRefrigerant,
    supportsExcelImport,
    handleSubmit,
    handleExcelUpload,
    translateCategoryName,
  };
};
