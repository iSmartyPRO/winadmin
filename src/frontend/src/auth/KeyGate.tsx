import { useState } from 'react'
import { Button, Card, Form, Input, Typography, App } from 'antd'
import { KeyOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { api, setStoredKey } from '../api/client'

const { Title, Paragraph } = Typography

export default function KeyGate({ onAuthed }: { onAuthed: () => void }) {
  const { message } = App.useApp()
  const { t } = useTranslation('common')
  const [loading, setLoading] = useState(false)

  const submit = async ({ key }: { key: string }) => {
    setLoading(true)
    setStoredKey(key.trim())
    try {
      // Any read endpoint confirms that the key is valid.
      await api.system()
      message.success(t('auth.accessGranted'))
      onAuthed()
    } catch {
      try {
        // The key may lack system.read but still be admin, so check scopes.
        await api.availableScopes()
        onAuthed()
      } catch {
        message.error(t('auth.keyInvalid'))
      }
    } finally {
      setLoading(false)
    }
  }

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: 24 }}>
      <Card className="sp-glass sp-fade-in" style={{ width: 420, maxWidth: '100%' }} variant="borderless">
        <div style={{ textAlign: 'center', marginBottom: 12 }}>
          <img src="/favicon.svg" alt="" width={42} height={42} />
          <Title level={3} style={{ marginTop: 12, marginBottom: 0 }}>WinAdmin</Title>
          <Paragraph type="secondary" style={{ marginTop: 6 }}>
            {t('auth.tagline')}
          </Paragraph>
        </div>
        <Form layout="vertical" onFinish={submit}>
          <Form.Item
            name="key"
            label={t('auth.apiKey')}
            rules={[{ required: true, message: t('auth.apiKeyRequired') }]}
          >
            <Input.Password prefix={<KeyOutlined />} placeholder="sp_..." size="large" autoFocus />
          </Form.Item>
          <Button type="primary" htmlType="submit" block size="large" loading={loading}>
            {t('auth.signIn')}
          </Button>
        </Form>
        <Paragraph type="secondary" style={{ fontSize: 12, marginTop: 16, marginBottom: 0 }}>
          {t('auth.bootstrapHint')}
        </Paragraph>
      </Card>
    </div>
  )
}
