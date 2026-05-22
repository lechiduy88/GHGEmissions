import React from 'react';
import { Select } from 'antd';
import { GlobalOutlined } from '@ant-design/icons';
import { useLanguage } from '../contexts/LanguageContext';

// Flag component using CSS
const Flag: React.FC<{ country: 'vn' | 'tw' }> = ({ country }) => {
  const flagStyles: Record<string, React.CSSProperties> = {
    vn: {
      display: 'inline-block',
      width: '20px',
      height: '14px',
      background: 'linear-gradient(to bottom, #DA251D 0%, #DA251D 100%)',
      borderRadius: '2px',
      position: 'relative',
      border: '1px solid rgba(0,0,0,0.1)',
    },
    tw: {
      display: 'inline-block',
      width: '20px',
      height: '14px',
      background: 'linear-gradient(to bottom, #FE0000 0%, #FE0000 50%, #000095 50%, #000095 100%)',
      borderRadius: '2px',
      position: 'relative',
      border: '1px solid rgba(0,0,0,0.1)',
    }
  };

  const starStyle: React.CSSProperties = {
    position: 'absolute',
    top: '50%',
    left: '50%',
    transform: 'translate(-50%, -50%)',
    color: country === 'vn' ? '#FFFF00' : '#FE0000',
    fontSize: '10px',
    fontWeight: 'bold',
  };

  return (
    <span style={flagStyles[country]}>
      {country === 'vn' && <span style={starStyle}>★</span>}
      {country === 'tw' && (
        <span style={{ 
          position: 'absolute', 
          top: '1px', 
          left: '1px', 
          width: '8px', 
          height: '7px', 
          background: '#000095',
          borderRadius: '1px'
        }}>
          <span style={{ ...starStyle, fontSize: '6px', color: '#fff', top: '3px', left: '4px' }}>★</span>
        </span>
      )}
    </span>
  );
};

const LanguageSwitcher: React.FC = () => {
  const { language, changeLanguage } = useLanguage();

  return (
    <Select
      value={language}
      onChange={changeLanguage}
      style={{ width: 160 }}
      suffixIcon={<GlobalOutlined />}
      options={[
        { 
          value: 'vi', 
          label: (
            <span style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
              <Flag country="vn" />
              <span>Tiếng Việt</span>
            </span>
          )
        },
        { 
          value: 'zh', 
          label: (
            <span style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
              <Flag country="tw" />
              <span>繁體中文</span>
            </span>
          )
        }
      ]}
    />
  );
};

export default LanguageSwitcher;
