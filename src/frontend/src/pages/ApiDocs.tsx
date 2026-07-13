import { useTranslation } from 'react-i18next'
import { Card, Col, Row, Table, Tag, Typography, Button, Space } from 'antd'
import { ApiOutlined, FileTextOutlined, LinkOutlined } from '@ant-design/icons'
import PageHeader from '../components/PageHeader'

const { Paragraph, Text, Title } = Typography

const endpoints = [
  { method: 'GET', path: '/api/v1/system', scope: 'system.read', descKey: 'system' },
  { method: 'GET', path: '/api/v1/system/metrics', scope: 'system.read', descKey: 'metrics' },
  { method: 'GET', path: '/api/v1/disks', scope: 'disks.read', descKey: 'disks' },
  { method: 'GET', path: '/api/v1/services', scope: 'services.read', descKey: 'services' },
  { method: 'POST', path: '/api/v1/services/{name}/{start|stop|restart}', scope: 'services.manage', descKey: 'serviceControl' },
  { method: 'GET', path: '/api/v1/processes', scope: 'processes.read', descKey: 'processes' },
  { method: 'DELETE', path: '/api/v1/processes/{pid}', scope: 'processes.manage', descKey: 'processKill' },
  { method: 'GET', path: '/api/v1/printers', scope: 'printers.read', descKey: 'printers' },
  { method: 'POST', path: '/api/v1/printers/{name}/{pause|resume|purge}', scope: 'printers.manage', descKey: 'printerControl' },
  { method: 'POST', path: '/api/v1/power/reboot', scope: 'power.manage', descKey: 'reboot' },
  { method: 'POST', path: '/api/v1/power/shutdown', scope: 'power.manage', descKey: 'shutdown' },
  { method: 'POST', path: '/api/v1/power/cancel', scope: 'power.manage', descKey: 'cancelPower' },
  { method: 'GET', path: '/api/v1/software/applications', scope: 'software.read', descKey: 'softwareApps' },
  { method: 'POST', path: '/api/v1/software/applications/{id}/uninstall', scope: 'software.manage', descKey: 'softwareUninstallApp' },
  { method: 'GET', path: '/api/v1/software/updates', scope: 'software.read', descKey: 'softwareUpdates' },
  { method: 'POST', path: '/api/v1/software/updates/{id}/uninstall', scope: 'software.manage', descKey: 'softwareUninstallUpdate' },
  { method: 'POST', path: '/api/v1/software/updates/{id}/rollback', scope: 'software.manage', descKey: 'softwareRollback' },
  { method: 'GET', path: '/api/v1/software/jobs/{jobId}', scope: 'software.manage', descKey: 'softwareJob' },
  { method: 'GET', path: '/api/v1/software/jobs/active', scope: 'software.manage', descKey: 'softwareActiveJob' },
  { method: 'GET', path: '/api/v1/apikeys', scope: 'admin', descKey: 'apiKeys' },
  { method: 'GET', path: '/api/v1/audit', scope: 'admin', descKey: 'audit' },
]

const methodColor: Record<string, string> = { GET: 'green', POST: 'blue', DELETE: 'red' }

export default function ApiDocs() {
  const { t } = useTranslation('pages')
  const curlExample = `curl -H "X-API-Key: sp_${t('apiDocs.sampleKey')}" \\
  https://host/api/v1/system`
  const psExample = `Invoke-RestMethod -Uri "https://host/api/v1/services/Spooler/restart" \`
  -Method Post -Headers @{ "X-API-Key" = "sp_${t('apiDocs.sampleKey')}" }`
  const endpointRows = endpoints.map((endpoint) => ({
    ...endpoint,
    desc: t(`apiDocs.endpointDescriptions.${endpoint.descKey}`),
  }))

  return (
    <>
      <PageHeader
        title={t('apiDocs.title')}
        subtitle={t('apiDocs.subtitle')}
        extra={
          <Space>
            <Button icon={<ApiOutlined />} href="/swagger" target="_blank">Swagger UI</Button>
            <Button icon={<FileTextOutlined />} href="/swagger/v1/swagger.json" target="_blank">OpenAPI JSON</Button>
          </Space>
        }
      />

      <Card variant="borderless" className="sp-glass" style={{ marginBottom: 16 }}>
        <Title level={5}>{t('apiDocs.authTitle')}</Title>
        <Paragraph>
          {t('apiDocs.authTextStart')} <Text code>/health</Text> {t('apiDocs.authTextMiddle')}{' '}
          <Text code>X-API-Key</Text> {t('apiDocs.authTextEnd')} <Tag color="gold">admin</Tag>{' '}
          {t('apiDocs.authTextAdminEnd')}
        </Paragraph>
        <Row gutter={16}>
          <Col xs={24} md={12}>
            <Text type="secondary">curl</Text>
            <pre style={preStyle}>{curlExample}</pre>
          </Col>
          <Col xs={24} md={12}>
            <Text type="secondary">PowerShell</Text>
            <pre style={preStyle}>{psExample}</pre>
          </Col>
        </Row>
        <Paragraph type="secondary" style={{ marginTop: 8 }}>
          <LinkOutlined /> {t('apiDocs.examplesText')} <Text code>docs/04-integration-guides.md</Text>.
        </Paragraph>
      </Card>

      <Card variant="borderless" className="sp-glass" title={t('apiDocs.endpoints')}>
        <Table
          rowKey="path"
          size="small"
          pagination={false}
          dataSource={endpointRows}
          columns={[
            { title: t('apiDocs.method'), dataIndex: 'method', width: 90, render: (m: string) => <Tag color={methodColor[m]}>{m}</Tag> },
            { title: t('apiDocs.path'), dataIndex: 'path', render: (p: string) => <Text code>{p}</Text> },
            { title: 'Scope', dataIndex: 'scope', width: 160, render: (s: string) => <Tag color={s === 'admin' ? 'gold' : 'geekblue'}>{s}</Tag> },
            { title: t('apiDocs.description'), dataIndex: 'desc' },
          ]}
        />
      </Card>
    </>
  )
}

const preStyle: React.CSSProperties = {
  background: '#0b0f16',
  border: '1px solid #222a36',
  borderRadius: 8,
  padding: 12,
  fontSize: 12,
  overflow: 'auto',
  marginTop: 4,
}
