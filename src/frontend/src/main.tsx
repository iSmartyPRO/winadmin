import { StrictMode, useState, useEffect } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { App as AntApp, ConfigProvider } from 'antd'
import { AllCommunityModule, ModuleRegistry } from 'ag-grid-community'
import { useTranslation } from 'react-i18next'
import { WinAdminTheme } from './theme'
import App from './App'
import i18n, { antdLocaleFromLng } from './i18n'
import './index.css'

ModuleRegistry.registerModules([AllCommunityModule])

function Root() {
  const { i18n: i18nInstance } = useTranslation()
  const [antdLocale, setAntdLocale] = useState(() => antdLocaleFromLng(i18n.language))

  useEffect(() => {
    const onLang = (lng: string) => setAntdLocale(antdLocaleFromLng(lng))
    i18nInstance.on('languageChanged', onLang)
    return () => { i18nInstance.off('languageChanged', onLang) }
  }, [i18nInstance])

  return (
    <ConfigProvider theme={WinAdminTheme} locale={antdLocale}>
      <AntApp>
        <BrowserRouter>
          <App />
        </BrowserRouter>
      </AntApp>
    </ConfigProvider>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Root />
  </StrictMode>,
)
