import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  Alert, Button, Card, DatePicker, Form, Input, Modal, Popconfirm, Select,
  Space, Table, Tag, Typography, App,
} from 'antd'
import { DeleteOutlined, PlusOutlined, CopyOutlined, KeyOutlined } from '@ant-design/icons'
import type { ColumnsType } from 'antd/es/table'
import type { Dayjs } from 'dayjs'
import { api } from '../api/client'
import { useApi } from '../hooks/useApi'
import type { ApiKeyDto } from '../api/types'
import PageHeader from '../components/PageHeader'
import { formatDateTime } from '../utils/format'

const { Text } = Typography

export default function ApiKeys() {
  const { t } = useTranslation('pages')
  const { t: tc } = useTranslation('common')
  const { data, loading, refresh } = useApi(api.apiKeys)
  const { data: scopes } = useApi(api.availableScopes)
  const { message } = App.useApp()
  const [form] = Form.useForm()
  const [open, setOpen] = useState(false)
  const [creating, setCreating] = useState(false)
  const [newSecret, setNewSecret] = useState<string>()

  const submit = async () => {
    const v = await form.validateFields() as { name: string; scopes: string[]; expiresAt?: Dayjs }
    setCreating(true)
    try {
      const created = await api.createKey(v.name, v.scopes, v.expiresAt?.toISOString())
      setNewSecret(created.plaintextKey)
      setOpen(false)
      form.resetFields()
      await refresh(true)
    } catch (e) {
      message.error((e as { response?: { data?: { message?: string } } })?.response?.data?.message ?? t('apiKeys.createFailed'))
    } finally {
      setCreating(false)
    }
  }

  const revoke = async (id: string) => {
    try {
      await api.revokeKey(id)
      message.success(t('apiKeys.revoked'))
      await refresh(true)
    } catch {
      message.error(t('apiKeys.revokeFailed'))
    }
  }

  const copy = (text: string) => {
    navigator.clipboard.writeText(text)
    message.success(t('apiKeys.copied'))
  }

  const columns: ColumnsType<ApiKeyDto> = [
    {
      title: t('common.name'), dataIndex: 'name',
      render: (name: string, r) => (
        <Space>
          <KeyOutlined style={{ color: '#7aa0ff' }} />
          <span>{name}</span>
          {r.hint && <Text type="secondary" code>…{r.hint}</Text>}
        </Space>
      ),
    },
    {
      title: 'Scopes', dataIndex: 'scopes',
      render: (s: string[]) => (
        <Space size={[4, 4]} wrap>
          {s.map((x) => <Tag key={x} color={x === 'admin' ? 'gold' : 'blue'}>{x}</Tag>)}
        </Space>
      ),
    },
    { title: t('apiKeys.createdAt'), dataIndex: 'createdAt', render: (d) => formatDateTime(d), width: 170 },
    { title: t('apiKeys.lastUsedAt'), dataIndex: 'lastUsedAt', render: (d) => formatDateTime(d), width: 170 },
    {
      title: t('apiKeys.status'), dataIndex: 'isRevoked', width: 110,
      render: (revoked: boolean) => revoked ? <Tag color="error">{t('apiKeys.revokedStatus')}</Tag> : <Tag color="success">{t('apiKeys.activeStatus')}</Tag>,
    },
    {
      title: '', width: 60,
      render: (_, r) => !r.isRevoked && (
        <Popconfirm title={t('apiKeys.confirmRevoke')} description={t('apiKeys.revokeDescription')} onConfirm={() => revoke(r.id)} okText={t('apiKeys.revoke')} okButtonProps={{ danger: true }} cancelText={tc('actions.cancel')}>
          <Button type="text" danger icon={<DeleteOutlined />} />
        </Popconfirm>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={t('apiKeys.title')}
        subtitle={t('apiKeys.subtitle')}
        onRefresh={refresh}
        loading={loading}
        extra={<Button type="primary" icon={<PlusOutlined />} onClick={() => setOpen(true)}>{t('apiKeys.create')}</Button>}
      />

      <Card variant="borderless" className="sp-glass">
        <Table rowKey="id" columns={columns} dataSource={data ?? []} loading={loading} pagination={false} />
      </Card>

      <Modal title={t('apiKeys.newTitle')} open={open} onOk={submit} confirmLoading={creating} onCancel={() => setOpen(false)} okText={t('users.create')}>
        <Form form={form} layout="vertical" initialValues={{ scopes: [] }}>
          <Form.Item name="name" label={t('common.name')} rules={[{ required: true, message: t('apiKeys.nameRequired') }]}>
            <Input placeholder={t('apiKeys.namePlaceholder')} />
          </Form.Item>
          <Form.Item name="scopes" label={t('apiKeys.scopesLabel')} rules={[{ required: true, message: t('apiKeys.scopeRequired') }]}>
            <Select mode="multiple" placeholder={t('apiKeys.scopesPlaceholder')}
              options={(scopes ?? []).map((s) => ({ label: s, value: s }))} />
          </Form.Item>
          <Form.Item name="expiresAt" label={t('apiKeys.expiresAt')}>
            <DatePicker showTime style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={t('apiKeys.createdTitle')}
        open={Boolean(newSecret)}
        onCancel={() => setNewSecret(undefined)}
        footer={[<Button key="ok" type="primary" onClick={() => setNewSecret(undefined)}>{t('apiKeys.done')}</Button>]}
      >
        <Alert type="warning" showIcon style={{ marginBottom: 12 }}
          message={t('apiKeys.saveKeyWarning')} />
        <Space.Compact style={{ display: 'flex', width: '100%' }}>
          <Input readOnly value={newSecret} />
          <Button icon={<CopyOutlined />} onClick={() => newSecret && copy(newSecret)}>{t('apiKeys.copy')}</Button>
        </Space.Compact>
      </Modal>
    </>
  )
}
