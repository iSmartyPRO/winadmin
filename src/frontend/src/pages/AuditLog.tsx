import { useTranslation } from 'react-i18next'
import { Card, Table, Tag, Typography } from 'antd'
import { CheckCircleOutlined, CloseCircleOutlined } from '@ant-design/icons'
import type { ColumnsType } from 'antd/es/table'
import { api } from '../api/client'
import { useApi } from '../hooks/useApi'
import type { AuditEntryDto } from '../api/types'
import PageHeader from '../components/PageHeader'
import { formatDateTime } from '../utils/format'

const { Text } = Typography

export default function AuditLog() {
  const { t } = useTranslation('pages')
  const { data, loading, refresh } = useApi(() => api.audit(500))

  const columns: ColumnsType<AuditEntryDto> = [
    { title: t('audit.time'), dataIndex: 'timestamp', render: (d) => formatDateTime(d), width: 180, defaultSortOrder: 'descend', sorter: (a, b) => a.id - b.id },
    { title: t('audit.action'), dataIndex: 'action', render: (a: string) => <Tag color="geekblue">{a}</Tag>, width: 160 },
    { title: t('audit.target'), dataIndex: 'target', render: (target) => target ?? <Text type="secondary">—</Text> },
    {
      title: t('audit.result'), dataIndex: 'success', width: 120,
      render: (ok: boolean) => ok
        ? <Tag icon={<CheckCircleOutlined />} color="success">{t('audit.success')}</Tag>
        : <Tag icon={<CloseCircleOutlined />} color="error">{t('audit.error')}</Tag>,
      filters: [{ text: t('audit.success'), value: true }, { text: t('audit.error'), value: false }],
      onFilter: (v, r) => r.success === v,
    },
    { title: t('audit.key'), dataIndex: 'actor', width: 160 },
    { title: 'IP', dataIndex: 'sourceIp', width: 130, render: (ip) => ip ?? '—' },
    { title: t('audit.details'), dataIndex: 'details', render: (details) => <Text type="secondary" style={{ fontSize: 12 }}>{details}</Text> },
  ]

  return (
    <>
      <PageHeader title={t('audit.title')} subtitle={data ? t('audit.subtitle', { count: data.length }) : undefined} onRefresh={refresh} loading={loading} />
      <Card variant="borderless" className="sp-glass">
        <Table rowKey="id" size="small" columns={columns} dataSource={data ?? []} loading={loading}
          pagination={{ pageSize: 25, showSizeChanger: true }} />
      </Card>
    </>
  )
}
