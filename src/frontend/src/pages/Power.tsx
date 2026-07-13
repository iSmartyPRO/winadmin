import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  Alert, Button, Card, Col, Form, Input, InputNumber, Row, Switch, Typography, App,
} from 'antd'
import {
  PoweroffOutlined, ReloadOutlined, StopOutlined, WarningOutlined,
} from '@ant-design/icons'
import { api } from '../api/client'
import type { PowerRequest } from '../api/types'
import PageHeader from '../components/PageHeader'

const { Text, Paragraph } = Typography

export default function Power() {
  const { t } = useTranslation('pages')
  const { t: tc } = useTranslation('common')
  const { message, modal } = App.useApp()
  const [form] = Form.useForm()
  const [busy, setBusy] = useState(false)

  const run = async (kind: 'reboot' | 'shutdown') => {
    const values = form.getFieldsValue() as PowerRequest
    const title = kind === 'reboot' ? t('power.confirmRestart') : t('power.confirmShutdown')
    const okText = kind === 'reboot' ? t('power.restart') : t('power.shutdown')
    modal.confirm({
      title,
      icon: <WarningOutlined style={{ color: '#f59e0b' }} />,
      content: (
        <Paragraph>
          {t('power.confirmDelay')} <b>{values.delaySeconds ?? 30} {t('power.secondsShort')}</b>.
          {values.force && <> {t('power.confirmForce')}</>}
          {' '}{t('power.confirmCancelHint')}
        </Paragraph>
      ),
      okText,
      okButtonProps: { danger: true },
      cancelText: tc('actions.cancel'),
      onOk: async () => {
        setBusy(true)
        try {
          const r = kind === 'reboot' ? await api.reboot(values) : await api.shutdown(values)
          r.success ? message.success(r.message) : message.error(r.message)
        } catch (e) {
          message.error((e as { response?: { data?: { message?: string } } })?.response?.data?.message ?? t('power.actionFailed'))
        } finally {
          setBusy(false)
        }
      },
    })
  }

  const cancel = async () => {
    setBusy(true)
    try {
      const r = await api.cancelPower()
      r.success ? message.success(r.message) : message.warning(r.message)
    } catch (e) {
      message.error((e as { response?: { data?: { message?: string } } })?.response?.data?.message ?? t('power.cancelFailed'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <PageHeader title={t('power.title')} subtitle={t('power.subtitle')} />
      <Alert
        type="warning"
        showIcon
        style={{ marginBottom: 16 }}
        message={t('power.warningTitle')}
        description={t('power.warningDescription')}
      />
      <Row gutter={[16, 16]}>
        <Col xs={24} lg={14}>
          <Card variant="borderless" className="sp-glass" title={t('power.parameters')}>
            <Form form={form} layout="vertical" initialValues={{ delaySeconds: 30, force: false, comment: '' }}>
              <Form.Item name="delaySeconds" label={t('power.delaySeconds')}>
                <InputNumber min={0} max={86400} style={{ width: 200 }} />
              </Form.Item>
              <Form.Item name="comment" label={t('power.comment')}>
                <Input placeholder={t('power.commentPlaceholder')} maxLength={256} />
              </Form.Item>
              <Form.Item name="force" label={t('power.force')} valuePropName="checked">
                <Switch />
              </Form.Item>
            </Form>
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <Card variant="borderless" className="sp-glass" title={t('power.actions')}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <Button size="large" icon={<ReloadOutlined />} loading={busy} onClick={() => run('reboot')} block>
                {t('power.restart')}
              </Button>
              <Button size="large" danger icon={<PoweroffOutlined />} loading={busy} onClick={() => run('shutdown')} block>
                {t('power.shutdown')}
              </Button>
              <Button size="large" type="dashed" icon={<StopOutlined />} loading={busy} onClick={cancel} block>
                {t('power.cancel')}
              </Button>
              <Text type="secondary" style={{ fontSize: 12 }}>
                {t('power.tip')}
              </Text>
            </div>
          </Card>
        </Col>
      </Row>
    </>
  )
}
