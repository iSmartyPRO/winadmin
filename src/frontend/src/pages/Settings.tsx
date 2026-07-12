import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Card, Empty, Form, Input, List, Popconfirm, Space, Tag, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined, UserDeleteOutlined } from '@ant-design/icons'
import { api } from '../api/client'
import type { ExcludedUserDto } from '../api/types'
import PageHeader from '../components/PageHeader'

const { Text, Paragraph } = Typography

export default function Settings() {
  const { t } = useTranslation('pages')
  const { t: tc } = useTranslation('common')
  const { message } = App.useApp()
  const [excluded, setExcluded] = useState<ExcludedUserDto[]>([])
  const [loading, setLoading] = useState(true)
  const [adding, setAdding] = useState(false)
  const [form] = Form.useForm()

  const load = useCallback(async () => {
    setLoading(true)
    try {
      setExcluded(await api.settings.excludedUsers())
    } catch {
      message.error(t('settings.loadFailed'))
    } finally {
      setLoading(false)
    }
  }, [message, t])

  useEffect(() => {
    load()
  }, [load])

  const handleAdd = async (values: { userName: string }) => {
    setAdding(true)
    try {
      await api.settings.addExcludedUser(values.userName)
      message.success(t('settings.added'))
      form.resetFields()
      load()
    } catch (e: any) {
      message.error(e?.response?.data?.message ?? t('settings.addFailed'))
    } finally {
      setAdding(false)
    }
  }

  const handleRemove = async (item: ExcludedUserDto) => {
    try {
      await api.settings.removeExcludedUser(item.id)
      message.success(t('settings.removed'))
      load()
    } catch {
      message.error(t('settings.removeFailed'))
    }
  }

  return (
    <div>
      <PageHeader
        title={t('settings.title')}
        subtitle={t('settings.subtitle')}
        onRefresh={load}
        loading={loading}
      />

      <Card
        title={
          <Space>
            <UserDeleteOutlined />
            <span>{t('settings.excludedUsers')}</span>
          </Space>
        }
        style={{ maxWidth: 720 }}
      >
        <Paragraph type="secondary" style={{ marginTop: 0 }}>
          {t('settings.descriptionPrefix')} <Text code>superadmin</Text>, {t('settings.descriptionMiddle')}{' '}
          <Text code>{t('settings.domainNameExample')}</Text> {t('settings.descriptionSuffix')}
        </Paragraph>

        <Form form={form} layout="inline" onFinish={handleAdd} style={{ marginBottom: 20 }}>
          <Form.Item
            name="userName"
            rules={[{ required: true, message: t('settings.userNameRequired') }]}
            style={{ flex: 1, marginInlineEnd: 8 }}
          >
            <Input placeholder={t('settings.userNamePlaceholder')} allowClear />
          </Form.Item>
          <Form.Item style={{ marginInlineEnd: 0 }}>
            <Button type="primary" htmlType="submit" icon={<PlusOutlined />} loading={adding}>
              {tc('actions.add')}
            </Button>
          </Form.Item>
        </Form>

        {excluded.length === 0 ? (
          <Empty description={t('settings.empty')} image={Empty.PRESENTED_IMAGE_SIMPLE} />
        ) : (
          <List
            loading={loading}
            dataSource={excluded}
            renderItem={(item) => (
              <List.Item
                actions={[
                  <Popconfirm
                    key="del"
                    title={t('settings.confirmRemove')}
                    description={t('settings.removeDescription')}
                    okText={t('settings.remove')}
                    cancelText={tc('actions.cancel')}
                    onConfirm={() => handleRemove(item)}
                  >
                    <Button size="small" danger icon={<DeleteOutlined />} />
                  </Popconfirm>,
                ]}
              >
                <Space>
                  <Tag color="volcano">{item.userName}</Tag>
                  <Text type="secondary" style={{ fontSize: 12 }}>
                    {t('settings.addedAt', { date: new Date(item.createdAt).toLocaleDateString() })}
                  </Text>
                </Space>
              </List.Item>
            )}
          />
        )}
      </Card>
    </div>
  )
}
