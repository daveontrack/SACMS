import { createContext, useContext, useState } from 'react';
import en from '../locales/en.json';
import am from '../locales/am.json';

const dict = { en, am };
const LanguageContext = createContext(null);

export function LanguageProvider({ children }) {
  const [lang, setLang] = useState(localStorage.getItem('lang') || 'en');
  const t = (key) => dict[lang]?.[key] || key;
  const setLanguage = (l) => { localStorage.setItem('lang', l); setLang(l); };
  return (
    <LanguageContext.Provider value={{ lang, setLanguage, t }}>
      {children}
    </LanguageContext.Provider>
  );
}

export const useLang = () => useContext(LanguageContext);
