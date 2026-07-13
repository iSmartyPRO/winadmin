import { Alert, App, Button, Drawer, Progress, Space, Spin, Tag, Typography } from 'antd'
import { useTranslation } from 'react-i18next'
import type { SoftwareJob } from '../api/types'

const { Paragraph, Text } = Typography

type SoftwareOperationDrawerProps = {
  job?: SoftwareJob
  open: boolean
  onClose: () => void
  onMinimize: () => void
}

const typeColor: Record<SoftwareJob['type'], string> = {
  UninstallApp: 'blue',
  UninstallUpdate: 'geekblue',
  RollbackUpdate: 'purple',
}

const statusColor: Record<SoftwareJob['status'], string> = {
  Queued: 'default',
  Running: 'processing',
  Succeeded: 'success',
  Failed: 'error',
}

const isTerminal = (job: SoftwareJob) => job.status === 'Succeeded' || job.status === 'Failed'
const needsReboot = (message: string) => /reboot|restart|перезагруз/i.test(message)

export default function SoftwareOperationDrawer({
  job,
  open,
  onClose,
  onMinimize,
}: SoftwareOperationDrawerProps) {
  const { t } = useTranslation(['pages', 'common'])
  const { modal } = App.useApp()
  const running = job?.status === 'Queued' || job?.status === 'Running'
  const failed = job?.status === 'Failed'
  const progressStatus = failed ? 'exception' : running ? 'active' : 'success'
  const showIndeterminateHint = running && job?.progressPercent == null
  const showRebootAlert = job?.status === 'Succeeded' && needsReboot(job.statusMessage)

  const typeLabel: Record<SoftwareJob['type'], string> = {
    UninstallApp: t('softwareJob.uninstallApp'),
    UninstallUpdate: t('softwareJob.uninstallUpdate'),
    RollbackUpdate: t('softwareJob.rollbackUpdate'),
  }

  const statusLabel: Record<SoftwareJob['status'], string> = {
    Queued: t('softwareJob.queued'),
    Running: t('softwareJob.running'),
    Succeeded: t('softwareJob.succeeded'),
    Failed: t('softwareJob.failed'),
  }

  const requestClose = () => {
    if (running) {
      modal.confirm({
        title: t('softwareJob.stillRunningTitle'),
        content: t('softwareJob.stillRunningContent'),
        okText: t('softwareJob.hide'),
        cancelText: t('common:actions.cancel'),
        onOk: onMinimize,
      })
      return
    }

    onClose()
  }

  return (
    <Drawer
      title={job?.targetName ?? t('softwareJob.operation')}
      placement="right"
      width={400}
      open={open}
      onClose={requestClose}
      footer={(
        <Space style={{ display: 'flex', justifyContent: 'flex-end' }}>
          {running && <Button onClick={onMinimize}>{t('softwareJob.minimize')}</Button>}
          <Button type={job && isTerminal(job) ? 'primary' : 'default'} onClick={requestClose}>
            {t('softwareJob.close')}
          </Button>
        </Space>
      )}
    >
      {job ? (
        <Space direction="vertical" size="middle" style={{ width: '100%' }}>
          <Space wrap>
            <Tag color={typeColor[job.type]}>{typeLabel[job.type]}</Tag>
            <Tag color={statusColor[job.status]}>{statusLabel[job.status]}</Tag>
          </Space>

          <Progress
            percent={job.progressPercent ?? undefined}
            status={progressStatus}
          />

          {showIndeterminateHint && (
            <Space>
              <Spin size="small" />
              <Text type="secondary">{t('softwareJob.waitingProgress')}</Text>
            </Space>
          )}

          <Paragraph>{job.statusMessage}</Paragraph>

          {failed && job.error && (
            <Alert type="error" showIcon message={t('softwareJob.failedAlert')} description={job.error} />
          )}

          {showRebootAlert && (
            <Alert type="warning" showIcon message={t('softwareJob.rebootAlert')} description={job.statusMessage} />
          )}
        </Space>
      ) : (
        <Text type="secondary">{t('softwareJob.noActive')}</Text>
      )}
    </Drawer>
  )
}
