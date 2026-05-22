// GHG Emissions Color Scheme - Vibrant Multi-Color Theme
// Organized by fuel/material type with distinct, easily recognizable colors

export const EMISSION_COLORS = {
  // Nhiên liệu đốt (Combustion Fuels) - Red/Orange tones (fire colors)
  COMBUSTION: {
    LPG: '#FF6B35',           // [GHG-1-03] LPG - Bright orange-red
    C2H2: '#FF8C42',          // [GHG-1-04] C2H2 (Acetylene) - Orange
    CO2: '#D32F2F',           // [GHG-1-08A] Khí CO2 - Deep red
  },

  // Nhiên liệu vận tải (Transportation) - Blue/Purple tones (vehicle colors)
  TRANSPORTATION: {
    TRUCK: '#1976D2',         // [GHG-1-06] Xe tải - Blue
    FORKLIFT: '#7B1FA2',      // [GHG-1-07] Xe nâng - Purple
  },

  // Vật liệu công nghiệp (Industrial Materials) - Gray/Steel tones
  INDUSTRIAL: {
    ALUMINUM: '#78909C',      // [GHG-1-17] Nhôm - Blue gray
    STEEL_NVL: '#546E7A',     // [GHG-1-16A] Thép NVL - Dark gray
    STEEL: '#607D8B',         // [GHG-1-16B] Thép khác - Medium gray
    PVC: '#26A69A',           // [GHG-1-18] Nhựa PVC - Teal
    PE: '#00897B',            // [GHG-1-18A3] Nhựa PE - Dark teal
  },

  // Hóa chất (Chemicals) - Green tones (chemical/nature)
  CHEMICALS: {
    ACID: '#FBC02D',          // [GHG-1-21] Axit H2SO4 - Yellow (acid color)
    FERTILIZER: '#689F38',    // [GHG-1-19] Phân bón - Green
  },

  // Sơn phủ (Coatings) - Pink/Magenta tones (paint colors)
  COATINGS: {
    WATER_PAINT: '#E91E63',   // [GHG-1-20A] Sơn nước - Pink
    POWDER_PAINT: '#AB47BC',  // [GHG-1-20B] Sơn bột - Purple-pink
  },

  // Tổng hợp
  ALL: '#1976D2',             // TẤT CẢ - Primary blue
} as const;

// Mapping function for easy access by GHG code
export const getEmissionColor = (ghgCode: string): string => {
  const colorMap: Record<string, string> = {
    'GHG-1-03': EMISSION_COLORS.COMBUSTION.LPG,
    'GHG-1-04': EMISSION_COLORS.COMBUSTION.C2H2,
    'GHG-1-06': EMISSION_COLORS.TRANSPORTATION.TRUCK,
    'GHG-1-07': EMISSION_COLORS.TRANSPORTATION.FORKLIFT,
    'GHG-1-08A': EMISSION_COLORS.COMBUSTION.CO2,
    'GHG-1-16A': EMISSION_COLORS.INDUSTRIAL.STEEL_NVL,
    'GHG-1-16B': EMISSION_COLORS.INDUSTRIAL.STEEL,
    'GHG-1-17': EMISSION_COLORS.INDUSTRIAL.ALUMINUM,
    'GHG-1-18': EMISSION_COLORS.INDUSTRIAL.PVC,
    'GHG-1-18A3': EMISSION_COLORS.INDUSTRIAL.PE,
    'GHG-1-19': EMISSION_COLORS.CHEMICALS.FERTILIZER,
    'GHG-1-20A': EMISSION_COLORS.COATINGS.WATER_PAINT,
    'GHG-1-20B': EMISSION_COLORS.COATINGS.POWDER_PAINT,
    'GHG-1-21': EMISSION_COLORS.CHEMICALS.ACID,
    'ALL': EMISSION_COLORS.ALL,
  };

  return colorMap[ghgCode] || '#1976D2'; // fallback to primary blue
};

// Mapping by fuel type for backward compatibility
export const getFuelColor = (fuelType: string): string => {
  const fuelColorMap: Record<string, string> = {
    'lpg': EMISSION_COLORS.COMBUSTION.LPG,
    'c2h2': EMISSION_COLORS.COMBUSTION.C2H2,
    'dieseltai': EMISSION_COLORS.TRANSPORTATION.TRUCK,
    'dieselnang': EMISSION_COLORS.TRANSPORTATION.FORKLIFT,
    'co2': EMISSION_COLORS.COMBUSTION.CO2,
    'thepnvl': EMISSION_COLORS.INDUSTRIAL.STEEL_NVL,
    'thepkhac': EMISSION_COLORS.INDUSTRIAL.STEEL,
    'nhom': EMISSION_COLORS.INDUSTRIAL.ALUMINUM,
    'nhuapvc': EMISSION_COLORS.INDUSTRIAL.PVC,
    'nhuape': EMISSION_COLORS.INDUSTRIAL.PE,
    'phanbon': EMISSION_COLORS.CHEMICALS.FERTILIZER,
    'sonnuoc': EMISSION_COLORS.COATINGS.WATER_PAINT,
    'sonbot': EMISSION_COLORS.COATINGS.POWDER_PAINT,
    'axith2so4': EMISSION_COLORS.CHEMICALS.ACID,
    'all': EMISSION_COLORS.ALL,
  };

  return fuelColorMap[fuelType.toLowerCase()] || '#1976D2';
};

// Ant Design compatible color names for Tags - Blue theme
export const getAntdColor = (ghgCode: string): string => {
  const antdColorMap: Record<string, string> = {
    'GHG-1-03': 'blue',         // LPG - Deep blue
    'GHG-1-04': 'geekblue',     // C2H2 - Medium blue
    'GHG-1-06': 'blue',         // Xe tải - Bright blue
    'GHG-1-07': 'geekblue',     // Xe nâng - Light blue
    'GHG-1-08A': 'blue',        // Khí CO2 - Dark blue
    'GHG-1-16A': 'cyan',        // Thép NVL - Cyan
    'GHG-1-16B': 'cyan',        // Thép khác - Light cyan
    'GHG-1-17': 'cyan',         // Nhôm - Dark cyan
    'GHG-1-18': 'cyan',         // Nhựa PVC - Bright cyan
    'GHG-1-18A3': 'cyan',       // Nhựa PE - Cyan
    'GHG-1-19': 'geekblue',     // Phân bón - Light indigo
    'GHG-1-20A': 'cyan',        // Sơn nước - Dark teal
    'GHG-1-20B': 'cyan',        // Sơn bột - Teal
    'GHG-1-21': 'geekblue',     // Axit H2SO4 - Indigo
  };

  return antdColorMap[ghgCode] || 'blue';
};