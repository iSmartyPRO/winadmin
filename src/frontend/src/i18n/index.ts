import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import enUS from 'antd/locale/en_US'
import ruRU from 'antd/locale/ru_RU'
import type { Locale } from 'antd/es/locale'

import enCommon from './locales/en/common.json'
import enPages from './locales/en/pages.json'
import enLogs from './locales/en/logs.json'
import ruCommon from './locales/ru/common.json'
import ruPages from './locales/ru/pages.json'
import ruLogs from './locales/ru/logs.json'

void i18n.use(initReactI18next).init({
  lng: 'en',
  fallbackLng: 'en',
  defaultNS: 'common',
  ns: ['common', 'pages', 'logs'],
  resources: {
    en: { common: enCommon, pages: enPages, logs: enLogs },
    ru: { common: ruCommon, pages: ruPages, logs: ruLogs },
  },
  interpolation: { escapeValue: false },
})

export function antdLocaleFromLng(lng?: string): Locale {
  return (lng ?? i18n.language)?.startsWith('ru') ? ruRU : enUS
}

export default i18n
