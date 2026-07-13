import { useEffect, useMemo, useState } from 'react'
import { AgGridReact } from 'ag-grid-react'
import type { ColDef } from 'ag-grid-community'
import { App, Button, Input, Popconfirm, Space } from 'antd'
import { DeleteOutlined, RollbackOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { api } from '../api/client'
import { useApi } from '../hooks/useApi'
import { useSoftwareJob } from '../hooks/useSoftwareJob'
import type { InstalledUpdate } from '../api/types'
import PageHeader from '../components/PageHeader'
import SoftwareOperationDrawer from '../components/SoftwareOperationDrawer'
import { defaultColDef, gridTheme } from '../components/grid'
import { formatDateTime } from '../utils/format'

export default function Updates() {
  const { t } = useTranslation(['pages', 'common'])
  const { data, loading, refresh } = useApi(api.software.updates)
  const { message } = App.useApp()
  const [quickFilter, setQuickFilter] = useState('')
  const { job, drawerOpen, startPolling, restoreActive, closeDrawer, minimize } = useSoftwareJob({
    onTerminal: () => {
      void refresh(true)
    },
  })

  useEffect(() => {
    void restoreActive().catch(() => undefined)
  }, [restoreActive])

  const uninstall = async (update: InstalledUpdate) => {
    try {
      const nextJob = await api.software.uninstallUpdate(update.id)
      startPolling(nextJob)
    } catch (e) {
      message.error((e as { response?: { data?: { message?: string } } })?.response?.data?.message
        ?? t('updates.uninstallFailed'))
    }
  }

  const rollback = async (update: InstalledUpdate) => {
    try {
      const nextJob = await api.software.rollbackUpdate(update.id)
      startPolling(nextJob)
    } catch (e) {
      message.error((e as { response?: { data?: { message?: string } } })?.response?.data?.message
        ?? t('updates.rollbackFailed'))
    }
  }

  const columns = useMemo<ColDef<InstalledUpdate>[]>(() => [
    { field: 'kbArticle', headerName: 'KB', flex: 0.7, filter: 'agTextColumnFilter' },
    { field: 'title', headerName: t('updates.update'), flex: 2, filter: 'agTextColumnFilter' },
    {
      field: 'installedOn',
      headerName: t('updates.installed'),
      flex: 0.9,
      valueFormatter: (p) => formatDateTime(p.value),
    },
    {
      headerName: t('updates.actions'),
      flex: 1,
      sortable: false,
      filter: false,
      cellRenderer: (p: { data: InstalledUpdate }) => {
        const update = p.data
        return (
          <Space size="small">
            <Popconfirm
              title={t('updates.uninstallConfirm', { title: update.title })}
              description={t('updates.uninstallDescription')}
              onConfirm={() => uninstall(update)}
              okText={t('updates.uninstall')}
              cancelText={t('common:actions.cancel')}
              okButtonProps={{ danger: true }}
            >
              <Button
                size="small"
                type="text"
                danger
                icon={<DeleteOutlined />}
                disabled={!update.canUninstall}
              />
            </Popconfirm>
            <Popconfirm
              title={t('updates.rollbackConfirm', { title: update.title })}
              description={t('updates.rollbackDescription')}
              onConfirm={() => rollback(update)}
              okText={t('updates.rollback')}
              cancelText={t('common:actions.cancel')}
            >
              <Button
                size="small"
                type="text"
                icon={<RollbackOutlined />}
                disabled={!update.canRollback}
              />
            </Popconfirm>
          </Space>
        )
      },
    },
  ], [t])

  const subtitle = data ? t('updates.subtitle', { count: data.length }) : undefined

  return (
    <>
      <PageHeader
        title={t('updates.title')}
        subtitle={subtitle}
        onRefresh={refresh}
        loading={loading}
        extra={(
          <Input.Search
            allowClear
            placeholder={t('updates.searchPlaceholder')}
            style={{ width: 240 }}
            onChange={(e) => setQuickFilter(e.target.value)}
          />
        )}
      />
      <div style={{ height: 'calc(100vh - 200px)' }}>
        <AgGridReact<InstalledUpdate>
          theme={gridTheme}
          rowData={data ?? []}
          columnDefs={columns}
          defaultColDef={defaultColDef}
          quickFilterText={quickFilter}
          animateRows
          loading={loading && !data}
        />
      </div>
      <SoftwareOperationDrawer
        job={job}
        open={drawerOpen}
        onClose={closeDrawer}
        onMinimize={minimize}
      />
    </>
  )
}
