import { Layout, Menu, Typography, Button, Tooltip, Grid } from 'antd'
import {
  DashboardOutlined, HddOutlined, ApiOutlined, AppstoreOutlined,
  PrinterOutlined, PoweroffOutlined, KeyOutlined, FileSearchOutlined,
  BookOutlined, LogoutOutlined, DesktopOutlined, TeamOutlined,
  FileTextOutlined, SettingOutlined, CodeOutlined,
} from '@ant-design/icons'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useAuth } from '../auth/AuthProvider'

const { Sider, Header, Content, Footer } = Layout
const { Text } = Typography

export default function AppLayout({ machine }: { machine?: string; onLogout: () => void }) {
  const location = useLocation()
  const navigate = useNavigate()
  const screens = Grid.useBreakpoint()
  const collapsed = !screens.lg
  const { user, logout } = useAuth()
  const { t } = useTranslation('common')
  const isAdmin = user?.scopes.includes('admin') ?? false

  const items = [
    { key: '/', icon: <DashboardOutlined />, label: t('nav.dashboard') },
    { key: '/disks', icon: <HddOutlined />, label: t('nav.disks') },
    { key: '/services', icon: <ApiOutlined />, label: t('nav.services') },
    { key: '/processes', icon: <AppstoreOutlined />, label: t('nav.processes') },
    {
      key: '/software', icon: <CodeOutlined />, label: t('nav.software'),
      children: [
        { key: '/software/apps', label: t('nav.applications') },
        { key: '/software/updates', label: t('nav.updates') },
      ],
    },
    { key: '/printers', icon: <PrinterOutlined />, label: t('nav.printers') },
    { key: '/power', icon: <PoweroffOutlined />, label: t('nav.power') },
    {
      key: '/logs', icon: <FileTextOutlined />, label: t('nav.eventLogs'),
      children: [
        { key: '/logs/auth', label: t('nav.auth') },
        { key: '/logs/security', label: t('nav.securityAll') },
        { key: '/logs/system', label: t('nav.system') },
        { key: '/logs/application', label: t('nav.application') },
        { key: '/logs/powershell', label: t('nav.powershell') },
        { key: '/logs/setup', label: t('nav.setup') },
        { type: 'divider' as const },
        { key: '/logs/custom', label: t('nav.customLog') },
      ],
    },
    { type: 'divider' as const },
    ...(isAdmin ? [{ key: '/cp/users', icon: <TeamOutlined />, label: t('nav.users') }] : []),
    { key: '/cp/apikeys', icon: <KeyOutlined />, label: t('nav.apiKeys') },
    { key: '/cp/audit', icon: <FileSearchOutlined />, label: t('nav.audit') },
    ...(isAdmin ? [{ key: '/cp/settings', icon: <SettingOutlined />, label: t('nav.settings') }] : []),
    { key: '/docs', icon: <BookOutlined />, label: t('nav.apiDocs') },
  ]

  return (
    <Layout style={{ minHeight: '100vh', background: 'transparent' }}>
      <Sider
        theme="dark"
        collapsed={collapsed}
        collapsedWidth={64}
        width={236}
        style={{ borderRight: '1px solid #1b212c', position: 'sticky', top: 0, height: '100vh' }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, padding: collapsed ? '18px 0' : '18px 20px', justifyContent: collapsed ? 'center' : 'flex-start' }}>
          <img src="/favicon.svg" alt="" width={22} height={22} />
          {!collapsed && <Text strong style={{ fontSize: 18, letterSpacing: 0.3 }}>WinAdmin</Text>}
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[location.pathname]}
          defaultOpenKeys={location.pathname.startsWith('/software') ? ['/logs', '/software'] : ['/logs']}
          items={items}
          onClick={({ key }) => navigate(key)}
          style={{ background: 'transparent', borderInlineEnd: 'none' }}
        />
      </Sider>

      <Layout style={{ background: 'transparent' }}>
        <Header
          className="sp-glass"
          style={{
            display: 'flex', alignItems: 'center', justifyContent: 'space-between',
            padding: '0 20px', position: 'sticky', top: 0, zIndex: 10, height: 56,
          }}
        >
          <Text type="secondary">
            <DesktopOutlined style={{ marginRight: 8 }} />
            {machine ?? t('header.localMachine')}
          </Text>
          <Tooltip title={t('header.logoutTooltip')}>
            <Button type="text" icon={<LogoutOutlined />} onClick={logout}>
              {t('header.logout')}
            </Button>
          </Tooltip>
        </Header>
        <Content style={{ padding: 24 }}>
          <div className="sp-fade-in" key={location.pathname}>
            <Outlet />
          </div>
        </Content>
        <Footer style={{ textAlign: 'center', padding: '12px 24px' }}>
          <Text type="secondary" style={{ fontSize: 12 }}>
            WinAdmin v{__APP_VERSION__} · Powered by{' '}
            <a href="https://www.ismarty.pro" target="_blank" rel="noopener noreferrer">
              iSmartyPro
            </a>
            ®
          </Text>
        </Footer>
      </Layout>
    </Layout>
  )
}
