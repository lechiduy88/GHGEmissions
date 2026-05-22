import React, { createContext, useContext, useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { ConfigProvider } from 'antd';
import viVN from 'antd/locale/vi_VN';
import zhTW from 'antd/locale/zh_TW';
import dayjs from 'dayjs';
import 'dayjs/locale/vi';
import 'dayjs/locale/zh-tw';
import { useQueryClient } from '@tanstack/react-query';

type Language = 'vi' | 'zh';

interface LanguageContextType {
  language: Language;
  changeLanguage: (lang: Language) => void;
}

const LanguageContext = createContext<LanguageContextType | undefined>(undefined);

export const LanguageProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { i18n } = useTranslation();
  const queryClient = useQueryClient();
  const [language, setLanguage] = useState<Language>(() => {
    const saved = localStorage.getItem('language');
    return (saved === 'vi' || saved === 'zh') ? saved : 'vi';
  });

  const changeLanguage = (lang: Language) => {
    setLanguage(lang);
    i18n.changeLanguage(lang);
    localStorage.setItem('language', lang);
    
    // Update dayjs locale
    if (lang === 'vi') {
      dayjs.locale('vi');
    } else {
      dayjs.locale('zh-tw');
    }
    
    // Invalidate data sources cache to reload with new language
    queryClient.invalidateQueries({ queryKey: ['dataSources'] });
  };

  useEffect(() => {
    changeLanguage(language);
  }, []);

  const antdLocale = language === 'vi' ? viVN : zhTW;

  return (
    <LanguageContext.Provider value={{ language, changeLanguage }}>
      <ConfigProvider locale={antdLocale}>
        {children}
      </ConfigProvider>
    </LanguageContext.Provider>
  );
};

export const useLanguage = () => {
  const context = useContext(LanguageContext);
  if (!context) {
    throw new Error('useLanguage must be used within LanguageProvider');
  }
  return context;
};
