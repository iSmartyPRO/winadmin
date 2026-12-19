import { useState } from 'react'
import { Button, Card, Form, Input, Typography, App } from 'antd'
import { LockOutlined, SafetyOutlined, UserOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { authApi, type LoginError } from '../api/authApi'
import { setStoredToken } from '../api/client'

const { Title, Paragraph } = Typography

export default function LoginForm({ onAuthed }: { onAuthed: () => void }) {
  const { message } = App.useApp()
  const { t } = useTranslation('common')
  const [loading, setLoading] = useState(false)
  const [needsMfa, setNeedsMfa] = useState(false)
  const [pending, setPending] = useState<{ login: string; password: string } | null>(null)

  const submit = async (values: { login: string; password: string; totpCode?: string }) => {
    setLoading(true)
    try {
      const login = pending?.login ?? values.login
      const password = pending?.password ?? values.password
      const resp = await authApi.login(login, password, values.totpCode)
      setStoredToken(resp.accessToken)
      message.success(t('auth.welcome'))
      onAuthed()
    } catch (err: unknown) {
      const e = err as LoginError
      if (e.code === 'mfa_required') {
        setPending({ login: values.login, password: values.password })
        setNeedsMfa(true)
        message.info('Enter the authenticator code')
      } else {
        message.error(e?.message ?? t('auth.loginError'))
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
          {!needsMfa && (
            <>
              <Form.Item
                name="login"
                label={t('auth.login')}
                rules={[{ required: true, message: t('auth.loginRequired') }]}
              >
                <Input prefix={<UserOutlined />} placeholder="admin" size="large" autoFocus />
              </Form.Item>
              <Form.Item
                name="password"
                label={t('auth.password')}
                rules={[{ required: true, message: t('auth.passwordRequired') }]}
              >
                <Input.Password prefix={<LockOutlined />} placeholder="••••••••" size="large" />
              </Form.Item>
            </>
          )}
          {needsMfa && (
            <Form.Item
              name="totpCode"
              label="Authenticator code"
              rules={[{ required: true, len: 6 }]}
            >
              <Input prefix={<SafetyOutlined />} placeholder="123456" size="large" autoFocus maxLength={6} />
            </Form.Item>
          )}
          <Button type="primary" htmlType="submit" block size="large" loading={loading}>
            {t('auth.signIn')}
          </Button>
        </Form>
      </Card>
    </div>
  )
}
