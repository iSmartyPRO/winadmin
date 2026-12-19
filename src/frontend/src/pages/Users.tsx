import { useEffect, useState, useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Modal, Form, Input, Select, Space, Tag, Typography, App, Popconfirm } from 'antd'
import { PlusOutlined, EditOutlined, DeleteOutlined, StopOutlined, PlayCircleOutlined } from '@ant-design/icons'
import { AgGridReact } from 'ag-grid-react'
import type { ColDef } from 'ag-grid-community'
import { api } from '../api/client'
import type { UserDto } from '../api/types'

const { Title } = Typography

const ALL_SCOPES = [
  'system.read', 'disks.read',
  'services.read', 'services.manage',
  'processes.read', 'processes.manage',
  'printers.read', 'printers.manage',
  'power.manage', 'eventlogs.read',
  'software.read', 'software.manage',
  'admin',
]

export default function Users() {
  const { t } = useTranslation('pages')
  const { t: tc } = useTranslation('common')
  const { message } = App.useApp()
  const [users, setUsers] = useState<UserDto[]>([])
  const [loading, setLoading] = useState(true)

  const [createOpen, setCreateOpen] = useState(false)
  const [scopesOpen, setScopesOpen] = useState(false)
  const [passwordOpen, setPasswordOpen] = useState(false)
  const [selected, setSelected] = useState<UserDto | null>(null)

  const [createForm] = Form.useForm()
  const [scopesForm] = Form.useForm()
  const [passwordForm] = Form.useForm()

  const load = useCallback(async () => {
    setLoading(true)
    try { setUsers(await api.users()) } catch { message.error(t('users.loadFailed')) } finally { setLoading(false) }
  }, [message, t])

  useEffect(() => { load() }, [load])

  const handleCreate = async (values: { login: string; password: string; scopes: string[] }) => {
    try {
      await api.createUser(values)
      message.success(t('users.created'))
      setCreateOpen(false)
      createForm.resetFields()
      load()
    } catch (e: any) { message.error(e?.response?.data?.message ?? tc('errors.generic')) }
  }

  const handleScopes = async (values: { scopes: string[] }) => {
    if (!selected) return
    await api.updateUserScopes(selected.id, values.scopes)
    message.success(t('users.scopesUpdated'))
    setScopesOpen(false)
    load()
  }

  const handlePassword = async (values: { newPassword: string }) => {
    if (!selected) return
    await api.changeUserPassword(selected.id, values.newPassword)
    message.success(t('users.passwordChanged'))
    setPasswordOpen(false)
    passwordForm.resetFields()
  }

  const handleToggleActive = async (user: UserDto) => {
    await api.setUserActive(user.id, !user.isActive)
    message.success(user.isActive ? t('users.deactivated') : t('users.activated'))
    load()
  }

  const handleDelete = async (user: UserDto) => {
    await api.deleteUser(user.id)
    message.success(t('users.deleted'))
    load()
  }

  const cols: ColDef<UserDto>[] = [
    { field: 'login', headerName: t('users.login'), flex: 1 },
    {
      field: 'scopes', headerName: 'Scopes', flex: 2,
      cellRenderer: ({ value }: { value: string[] }) => (
        <Space wrap size={4}>
          {value.map((s) => <Tag key={s} color={s === 'admin' ? 'red' : 'blue'}>{s}</Tag>)}
        </Space>
      ),
    },
    {
      field: 'createdAt', headerName: t('users.createdAt'), width: 130,
      valueFormatter: ({ value }) => new Date(value).toLocaleDateString(),
    },
    {
      field: 'isActive', headerName: t('users.status'), width: 100,
      cellRenderer: ({ value }: { value: boolean }) =>
        <Tag color={value ? 'green' : 'default'}>{value ? t('users.active') : t('users.inactive')}</Tag>,
    },
    {
      field: 'totpEnabled', headerName: 'MFA', width: 80,
      cellRenderer: ({ value }: { value?: boolean }) =>
        <Tag color={value ? 'green' : 'default'}>{value ? 'ON' : 'OFF'}</Tag>,
    },
    {
      headerName: t('users.actions'), width: 300, sortable: false,
      cellRenderer: ({ data }: { data: UserDto }) => (
        <Space wrap>
          <Button size="small" icon={<EditOutlined />} onClick={() => {
            setSelected(data)
            scopesForm.setFieldsValue({ scopes: data.scopes })
            setScopesOpen(true)
          }}>Scopes</Button>
          <Button size="small" icon={<EditOutlined />} onClick={() => {
            setSelected(data)
            setPasswordOpen(true)
          }}>{t('users.password')}</Button>
          <Button size="small" onClick={async () => {
            try {
              if (data.totpEnabled) {
                await api.disableUserMfa(data.id)
                message.success('MFA disabled')
              } else {
                const setup = await api.beginUserMfaSetup(data.id)
                let code = ''
                Modal.confirm({
                  title: 'Enable MFA',
                  content: (
                    <div>
                      <p>Secret: <code>{setup.sharedKey}</code></p>
                      <p>Add to authenticator, then enter a code:</p>
                      <Input onChange={(e) => { code = e.target.value }} maxLength={6} />
                    </div>
                  ),
                  onOk: async () => {
                    await api.enableUserMfa(data.id, code)
                    message.success('MFA enabled')
                    load()
                  },
                })
                return
              }
              load()
            } catch (e: any) {
              message.error(e?.response?.data?.message ?? tc('errors.generic'))
            }
          }}>{data.totpEnabled ? 'Disable MFA' : 'Enable MFA'}</Button>
          <Button size="small"
            icon={data.isActive ? <StopOutlined /> : <PlayCircleOutlined />}
            onClick={() => handleToggleActive(data)}
          />
          <Popconfirm title={t('users.confirmDelete')} onConfirm={() => handleDelete(data)} okText={t('common.yes')} cancelText={t('common.no')}>
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <Title level={4} style={{ margin: 0 }}>{t('users.title')}</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
          {t('users.create')}
        </Button>
      </div>

      <div className="ag-theme-alpine-dark" style={{ height: 500 }}>
        <AgGridReact rowData={users} columnDefs={cols} loading={loading} rowHeight={48} />
      </div>

      {/* Create */}
      <Modal title={t('users.createTitle')} open={createOpen} onCancel={() => setCreateOpen(false)} footer={null}>
        <Form form={createForm} layout="vertical" onFinish={handleCreate}>
          <Form.Item name="login" label={t('users.login')} rules={[{ required: true }]}>
            <Input placeholder="admin" />
          </Form.Item>
          <Form.Item
            name="password"
            label={t('users.password')}
            rules={[
              { required: true, min: 12 },
              {
                pattern: /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{12,}$/,
                message: 'Min 12 chars with upper, lower, and digit',
              },
            ]}
          >
            <Input.Password />
          </Form.Item>
          <Form.Item name="scopes" label="Scopes" initialValue={[]}>
            <Select mode="multiple" options={ALL_SCOPES.map((s) => ({ value: s, label: s }))} placeholder={t('users.selectScopes')} />
          </Form.Item>
          <Button type="primary" htmlType="submit" block>{t('users.create')}</Button>
        </Form>
      </Modal>

      {/* Scopes */}
      <Modal title={t('users.scopesTitle', { login: selected?.login })} open={scopesOpen} onCancel={() => setScopesOpen(false)} footer={null}>
        <Form form={scopesForm} layout="vertical" onFinish={handleScopes}>
          <Form.Item name="scopes" label="Scopes">
            <Select mode="multiple" options={ALL_SCOPES.map((s) => ({ value: s, label: s }))} />
          </Form.Item>
          <Button type="primary" htmlType="submit" block>{tc('actions.save')}</Button>
        </Form>
      </Modal>

      {/* Password */}
      <Modal title={t('users.passwordTitle', { login: selected?.login })} open={passwordOpen} onCancel={() => setPasswordOpen(false)} footer={null}>
        <Form form={passwordForm} layout="vertical" onFinish={handlePassword}>
          <Form.Item
            name="newPassword"
            label={t('users.newPassword')}
            rules={[
              { required: true, min: 12 },
              {
                pattern: /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{12,}$/,
                message: 'Min 12 chars with upper, lower, and digit',
              },
            ]}
          >
            <Input.Password />
          </Form.Item>
          <Button type="primary" htmlType="submit" block>{tc('actions.save')}</Button>
        </Form>
      </Modal>
    </div>
  )
}
