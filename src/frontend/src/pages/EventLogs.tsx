// src/frontend/src/pages/EventLogs.tsx
import { useEffect, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import {
  Alert, Button, Card, DatePicker, Input, Modal, Select, Space, Switch, Table, Tag, Tooltip, Typography,
} from 'antd'
import { InfoCircleOutlined } from '@ant-design/icons'
import type { ColumnsType } from 'antd/es/table'
import dayjs from 'dayjs'
import type { Dayjs } from 'dayjs'
import { api } from '../api/client'
import { useApi } from '../hooks/useApi'
import type { EventLogEntryDto } from '../api/types'
import PageHeader from '../components/PageHeader'
import { formatDateTime } from '../utils/format'
import { findPreset } from '../config/eventLogPresets'
import { groupAuthEvents, isAuthEventGroup } from '../utils/authEventGrouping'
import type { AuthEventRow } from '../utils/authEventGrouping'

const { RangePicker } = DatePicker
const { Text, Paragraph } = Typography

const MAX_RECORDS_OPTIONS = [200, 500, 1000, 5000, 10000, 50000]

const LEVEL_OPTIONS = ['Critical', 'Error', 'Warning', 'Information']

const LEVEL_COLORS: Record<string, string> = {
  Critical: 'red', Error: 'volcano', Warning: 'gold', Information: 'blue',
}

function quickRange(hours: number): [Dayjs, Dayjs] {
  return [dayjs().subtract(hours, 'hour'), dayjs()]
}

export default function EventLogs() {
  const { presetKey } = useParams<{ presetKey: string }>()
  // Remount EventLogsView for each preset change so fresh state initializes from
  // the new preset without reset/refetch effect races.
  return <EventLogsView key={presetKey} presetKey={presetKey} />
}

function EventLogsView({ presetKey }: { presetKey?: string }) {
  const { t } = useTranslation(['logs', 'common'])
  const isCustom = presetKey === 'custom'
  const isAuthPreset = presetKey === 'auth'
  const preset = findPreset(presetKey)

  const [logName, setLogName] = useState(preset?.logName ?? '')
  const [logNames, setLogNames] = useState<string[]>([])
  const [range, setRange] = useState<[Dayjs, Dayjs]>(quickRange(24))
  const [maxRecords, setMaxRecords] = useState(200)
  const [levels, setLevels] = useState<string[]>([])
  const [eventIds, setEventIds] = useState(preset?.eventIds?.join(',') ?? '')
  const [keyword, setKeyword] = useState('')
  const [user, setUser] = useState('')
  const [excludeSystem, setExcludeSystem] = useState(true)
  const [hideNoise, setHideNoise] = useState(true)
  const [detailed, setDetailed] = useState(false)
  const [detail, setDetail] = useState<EventLogEntryDto | null>(null)

  useEffect(() => {
    if (isCustom) api.eventLogs.logNames().then(setLogNames).catch(() => setLogNames([]))
  }, [isCustom])

  const { data, loading, error, refresh } = useApi(() => {
    if (!logName) {
      return Promise.resolve({ entries: [], truncated: false, scannedCount: 0 })
    }
    return api.eventLogs.query({
      logName,
      start: range[0].toISOString(),
      end: range[1].toISOString(),
      maxRecords,
      eventIds: eventIds || undefined,
      levels: levels.length ? levels.join(',') : undefined,
      keyword: keyword || undefined,
      user: user || undefined,
      excludeSystemAccounts: isAuthPreset ? excludeSystem : undefined,
      // Hide background noise (network 3, service 5), except when searching for a specific user.
      excludeLogonTypes: isAuthPreset && hideNoise && !user.trim() ? '3,5' : undefined,
    })
    // immediate=false: load logs only from the button/filters, not on page open.
  }, undefined, false)

  // Data has not been requested yet (no result and no active loading).
  const notLoadedYet = data === undefined && !loading

  // Auto-query when selecting a log in custom mode. Preset changes remount the
  // component by presetKey, so this only handles a logName Select change within
  // the same mounted instance.
  const isFirstRender = useRef(true)
  useEffect(() => {
    if (isFirstRender.current) {
      isFirstRender.current = false
      return
    }
    if (isCustom && logName) refresh()
  }, [logName]) // eslint-disable-line react-hooks/exhaustive-deps

  const isFirstRenderExcludeSystem = useRef(true)
  useEffect(() => {
    if (isFirstRenderExcludeSystem.current) {
      isFirstRenderExcludeSystem.current = false
      return
    }
    if (isAuthPreset) refresh()
  }, [excludeSystem]) // eslint-disable-line react-hooks/exhaustive-deps

  const isFirstRenderHideNoise = useRef(true)
  useEffect(() => {
    if (isFirstRenderHideNoise.current) {
      isFirstRenderHideNoise.current = false
      return
    }
    if (isAuthPreset) refresh()
  }, [hideNoise]) // eslint-disable-line react-hooks/exhaustive-deps

  const tableData: AuthEventRow[] = isAuthPreset
    ? groupAuthEvents(data?.entries ?? [])
    : (data?.entries ?? [])

  const levelLabel = (value?: string, fallback?: string) =>
    value ? t(`levels.${value}`, { defaultValue: fallback ?? value }) : (fallback ?? '—')

  const groupLabel = (row: Extract<AuthEventRow, { isGroup: true }>) =>
    row.summary.key === 'events'
      ? t('group.events', { count: row.summary.count })
      : t(`group.${row.summary.key}`)

  const timeCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.time'), dataIndex: 'timeCreated', width: 180,
    render: (d: string) => formatDateTime(d),
  }
  const levelCol: ColumnsType<AuthEventRow>[number] = {
    title: isAuthPreset ? t('table.event') : t('table.level'), dataIndex: 'levelDisplayName', width: 150,
    render: (l: string | undefined, r: AuthEventRow) => {
      if (isAuthEventGroup(r)) return <Tag color={r.summary.color}>{groupLabel(r)}</Tag>
      return <Tag color={LEVEL_COLORS[r.level ?? ''] ?? 'default'}>{levelLabel(r.level, l)}</Tag>
    },
  }
  const sourceCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.source'), dataIndex: 'providerName', width: 220, ellipsis: true,
    render: (v: string | undefined, r: AuthEventRow) => {
      if (isAuthEventGroup(r)) return <Text type="secondary">—</Text>
      return v ?? <Text type="secondary">—</Text>
    },
  }
  const eventIdCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.eventId'), dataIndex: 'eventId', width: 100,
    render: (v: number | undefined, r: AuthEventRow) =>
      (isAuthEventGroup(r) ? t('table.events', { count: r.entries.length }) : v),
  }
  const userCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.user'), dataIndex: 'user', width: 160,
    render: (u?: string) => u ?? <Text type="secondary">—</Text>,
  }
  const ipCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.ip'), dataIndex: 'ipAddress', width: 150,
    render: (ip?: string) => (ip ? <Text>{ip}</Text> : <Text type="secondary">—</Text>),
  }
  const messageCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.message'), dataIndex: 'message', ellipsis: true,
    render: (m: string | undefined, r: AuthEventRow) => {
      if (isAuthEventGroup(r)) return <Text type="secondary">—</Text>
      return m ?? <Text type="secondary">—</Text>
    },
  }
  const detailsCol: ColumnsType<AuthEventRow>[number] = {
    title: t('table.details'), key: 'details', width: 80, align: 'center',
    render: (_: unknown, r: AuthEventRow) => {
      if (isAuthEventGroup(r)) return <Text type="secondary">—</Text>
      return (
        <Tooltip title={t('table.detailsTooltip')}>
          <Button
            type="text"
            size="small"
            icon={<InfoCircleOutlined />}
            onClick={(e) => { e.stopPropagation(); setDetail(r) }}
          />
        </Tooltip>
      )
    },
  }

  const columns: ColumnsType<AuthEventRow> = isAuthPreset
    ? (detailed
        ? [timeCol, levelCol, sourceCol, eventIdCol, userCol, ipCol, messageCol, detailsCol]
        : [timeCol, levelCol, userCol, ipCol, detailsCol])
    : [timeCol, levelCol, sourceCol, eventIdCol, userCol, messageCol, detailsCol]

  return (
    <>
      <PageHeader
        title={preset ? t(`presets.${preset.key}.label`) : t('common:nav.customLog')}
        subtitle={data ? t('table.entries', { count: data.entries.length }) : (preset ? t(`presets.${preset.key}.description`) : undefined)}
        onRefresh={refresh}
        loading={loading}
      />
      <Card variant="borderless" className="sp-glass" style={{ marginBottom: 16 }}>
        <Space wrap size="middle">
          {isCustom && (
            <Select
              showSearch
              placeholder={t('filters.selectLog')}
              style={{ width: 280 }}
              value={logName || undefined}
              onChange={setLogName}
              options={logNames.map((n) => ({ label: n, value: n }))}
            />
          )}
          <Space.Compact>
            <Button onClick={() => setRange(quickRange(24))}>{t('filters.quick24h')}</Button>
            <Button onClick={() => setRange(quickRange(24 * 7))}>{t('filters.quick7d')}</Button>
            <Button onClick={() => setRange(quickRange(24 * 30))}>{t('filters.quick30d')}</Button>
          </Space.Compact>
          <RangePicker showTime value={range} onChange={(v) => v && setRange(v as [Dayjs, Dayjs])} />
          <Select
            style={{ width: 130 }}
            value={maxRecords}
            onChange={setMaxRecords}
            options={MAX_RECORDS_OPTIONS.map((n) => ({ label: t('filters.records', { count: n }), value: n }))}
          />
          <Select
            mode="multiple"
            allowClear
            placeholder={t('filters.level')}
            style={{ minWidth: 200 }}
            value={levels}
            onChange={setLevels}
            options={LEVEL_OPTIONS.map((value) => ({ label: t(`levels.${value}`), value }))}
          />
          <Input
            style={{ width: 170 }}
            placeholder={t('filters.eventIdPlaceholder')}
            value={eventIds}
            onChange={(e) => setEventIds(e.target.value)}
          />
          <Input.Search
            style={{ width: 200 }}
            placeholder={t('filters.keyword')}
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            onSearch={() => refresh()}
          />
          <Input.Search
            style={{ width: 200 }}
            placeholder={t('filters.exactUser')}
            value={user}
            onChange={(e) => setUser(e.target.value)}
            onSearch={() => refresh()}
          />
          {isAuthPreset && (
            <Switch
              checked={excludeSystem}
              onChange={setExcludeSystem}
              checkedChildren={t('filters.usersOnly')}
              unCheckedChildren={t('filters.allRecords')}
            />
          )}
          {isAuthPreset && (
            <Switch
              checked={hideNoise}
              onChange={setHideNoise}
              checkedChildren={t('filters.withoutNetworkService')}
              unCheckedChildren={t('filters.allLogonTypes')}
              disabled={!!user.trim()}
            />
          )}
          {isAuthPreset && (
            <Switch
              checked={detailed}
              onChange={setDetailed}
              checkedChildren={t('filters.detailed')}
              unCheckedChildren={t('filters.brief')}
            />
          )}
          <Button type="primary" onClick={() => refresh()} loading={loading}>{t('filters.apply')}</Button>
        </Space>
      </Card>

      {error && <Alert type="error" message={error} style={{ marginBottom: 16 }} />}
      {data?.truncated && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message={t('alerts.truncated', { count: data.entries.length })}
        />
      )}

      <Card variant="borderless" className="sp-glass">
        <Table
          rowKey={(record) => (isAuthEventGroup(record) ? record.key : record.id)}
          size="small"
          columns={columns}
          dataSource={tableData}
          loading={loading}
          locale={{
            emptyText: notLoadedYet
              ? (isCustom && !logName
                  ? t('table.selectLogHint')
                  : t('table.loadHint'))
              : undefined,
          }}
          pagination={{ pageSize: 25, showSizeChanger: true }}
          onRow={(record) => ({
            onClick: () => {
              if (!isAuthEventGroup(record)) setDetail(record)
            },
          })}
          expandable={{
            expandRowByClick: true,
            rowExpandable: (record) => isAuthEventGroup(record),
            expandedRowRender: (record) => {
              if (!isAuthEventGroup(record)) return null
              return (
                <Table
                  size="small"
                  showHeader={false}
                  pagination={false}
                  rowKey="id"
                  dataSource={record.entries}
                  onRow={(entry) => ({ onClick: () => setDetail(entry) })}
                  columns={[
                    { dataIndex: 'timeCreated', width: 180, render: (d: string) => formatDateTime(d) },
                    {
                      dataIndex: 'levelDisplayName', width: 130,
                      render: (l: string | undefined, r: EventLogEntryDto) => (
                        <Tag color={LEVEL_COLORS[r.level ?? ''] ?? 'default'}>{levelLabel(r.level, l)}</Tag>
                      ),
                    },
                    { dataIndex: 'eventId', width: 100 },
                    {
                      dataIndex: 'user', width: 160,
                      render: (u?: string) => u ?? <Text type="secondary">—</Text>,
                    },
                    {
                      dataIndex: 'ipAddress', width: 150,
                      render: (ip?: string) => (ip ? <Text>{ip}</Text> : <Text type="secondary">—</Text>),
                    },
                    {
                      dataIndex: 'message', ellipsis: true,
                      render: (m?: string) => m ?? <Text type="secondary">—</Text>,
                    },
                  ]}
                />
              )
            },
          }}
        />
      </Card>

      <Modal
        open={!!detail}
        onCancel={() => setDetail(null)}
        footer={null}
        width={640}
        title={detail ? `${detail.providerName ?? ''} · ID ${detail.eventId}` : ''}
      >
        {detail && (
          <>
            <Paragraph><Text strong>{t('modal.time')}:</Text> {formatDateTime(detail.timeCreated)}</Paragraph>
            <Paragraph><Text strong>{t('modal.log')}:</Text> {detail.logName}</Paragraph>
            <Paragraph><Text strong>{t('modal.level')}:</Text> {levelLabel(detail.level, detail.levelDisplayName)}</Paragraph>
            <Paragraph><Text strong>{t('modal.user')}:</Text> {detail.user ?? '—'}</Paragraph>
            <Paragraph><Text strong>{t('modal.ip')}:</Text> {detail.ipAddress ?? '—'}</Paragraph>
            <Paragraph><Text strong>{t('modal.machine')}:</Text> {detail.machineName ?? '—'}</Paragraph>
            <Paragraph style={{ whiteSpace: 'pre-wrap' }}>{detail.message ?? '—'}</Paragraph>
          </>
        )}
      </Modal>
    </>
  )
}
